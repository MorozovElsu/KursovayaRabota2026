using System.Security.Claims;
using LayerHeat.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LayerHeat.Controllers;

[AutoValidateAntiforgeryToken]
public class AccountController(Archive db, IPasswordHasher<Account> hasher) : Controller
{
    [HttpGet]
    public IActionResult Login() => View("Access", false);

    [HttpGet]
    public IActionResult Register() => View("Access", true);

    [HttpPost]
    public async Task<IActionResult> Register(string? login, string? password, string? confirm)
    {
        login = login?.Trim() ?? "";
        ViewBag.Login = login;
        if (login.Length is < 3 or > 32 || login.Any(c => !char.IsLetterOrDigit(c) && c is not ('_' or '-' or '.')))
            ModelState.AddModelError("login", "От 3 до 32 символов. Разрешены буквы, цифры, точка, дефис и подчёркивание.");
        if (string.IsNullOrWhiteSpace(password) || password.Length is < 8 or > 128)
            ModelState.AddModelError("password", "Введите пароль длиной от 8 до 128 символов.");
        if (password != confirm)
            ModelState.AddModelError("confirm", "Пароли не совпадают.");
        if (!ModelState.IsValid) return View("Access", true);

        var account = new Account { Login = login, LoginKey = login.ToUpperInvariant() };
        account.PasswordHash = hasher.HashPassword(account, password!);
        db.Accounts.Add(account);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (e.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            ModelState.AddModelError("login", "Этот логин уже занят.");
            return View("Access", true);
        }
        return await Enter(account);
    }

    [HttpPost]
    public async Task<IActionResult> Login(string? login, string? password, string? returnUrl)
    {
        var key = login?.Trim().ToUpperInvariant();
        var account = await db.Accounts.SingleOrDefaultAsync(a => a.LoginKey == key);
        if (account == null || password is not { Length: >= 8 and <= 128 } ||
            hasher.VerifyHashedPassword(account, account.PasswordHash, password) == PasswordVerificationResult.Failed)
        {
            ViewBag.Login = login;
            ModelState.AddModelError("password", "Неверный логин или пароль.");
            return View("Access", false);
        }
        return await Enter(account, returnUrl);
    }

    private async Task<IActionResult> Enter(Account account, string? returnUrl = null)
    {
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()),
            new Claim(ClaimTypes.Name, account.Login)
        }, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identity));
        if (Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
        return RedirectToAction("Index", "Home");
    }

    [Authorize, HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }
}

