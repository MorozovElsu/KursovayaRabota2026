using System.Globalization;
using System.Text.Json;
using LayerHeat.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace LayerHeat.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class HomeController(Archive db) : Controller
{
    private int OwnerId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!, CultureInfo.InvariantCulture);
    private IQueryable<SavedCase> MyCases => db.Cases.Where(c => c.OwnerId == OwnerId);

    private async Task<IActionResult> Show(Inputs? input, string name, Dictionary<string,string>? fields = null)
    {
        fields ??= Inputs.Fields.Zip(input!.Values).ToDictionary(pair => pair.First.Key,
            pair => pair.Second.ToString(CultureInfo.GetCultureInfo("ru-RU")));
        var saved = await MyCases.AsNoTracking().OrderByDescending(c => c.Id).ToListAsync();
        return View("Index", new Screen(fields, input == null ? null : ThermalModel.Calculate(input), saved, name));
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? id)
    {
        if (id == null) return await Show(Inputs.Baseline, "Вариант 15");
        var item = await MyCases.SingleOrDefaultAsync(c => c.Id == id);
        if (item == null) return NotFound("Вариант не найден");
        return await Show(item.Read(), item.Name);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Calculate(string? name, string? mode)
    {
        var fields = Inputs.Fields.ToDictionary(f => f.Key, f => Request.Form[f.Key].ToString().Trim());
        var values = new double[Inputs.Fields.Length];
        for (int i = 0; i < values.Length; i++)
        {
            var f = Inputs.Fields[i];
            if (!double.TryParse(fields[f.Key].Replace(',', '.'), NumberStyles.Float,
                    CultureInfo.InvariantCulture, out values[i]) || !double.IsFinite(values[i]) ||
                    values[i] < f.Min || values[i] > f.Max)
                ModelState.AddModelError(f.Key, $"Введите число от {f.Min} до {f.Max}");
        }
        name = name?.Trim() ?? "";
        if (mode == "save" && name.Length is < 1 or > 80)
            ModelState.AddModelError("name", "Укажите название от 1 до 80 символов.");
        if (!ModelState.IsValid) return await Show(null, name, fields);
        var input = Inputs.From(values);
        if (mode != "save") return await Show(input, name, fields);
        var saved = new SavedCase { OwnerId = OwnerId, Name = name, CreatedUtc = DateTime.UtcNow,
            Parameters = JsonSerializer.Serialize(input) };
        db.Cases.Add(saved);
        await db.SaveChangesAsync();
        TempData["Notice"] = "Вариант сохранён";
        return RedirectToAction(nameof(Index), new { id = saved.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (await MyCases.Where(c => c.Id == id).ExecuteDeleteAsync() == 0)
            return NotFound();
        TempData["Notice"] = "Вариант удалён";
        return RedirectToAction(nameof(Index));
    }
}
