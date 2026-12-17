using LayerHeat.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
using System.Globalization;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("ru-RU");
var builder = WebApplication.CreateBuilder(args);
var folder = Directory.CreateDirectory(Path.Combine(builder.Environment.ContentRootPath, "App_Data"));
builder.Services.AddDataProtection().PersistKeysToFileSystem(folder.CreateSubdirectory("Keys"));
builder.Services.AddDbContext<Archive>(options => options.UseSqlite(
    new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder
    {
        DataSource = Path.Combine(folder.FullName, "variants.db")
    }.ToString()));
builder.Services.AddControllersWithViews();
var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<Archive>().Database.EnsureCreated();
}
app.UseStaticFiles();
app.MapDefaultControllerRoute();
app.Run();
