using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace LayerHeat.Models;

public class SavedCase
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Parameters { get; set; } = "";
    public DateTime CreatedUtc { get; set; }
    public Inputs Read() => JsonSerializer.Deserialize<Inputs>(Parameters)!;
}

public class Archive(DbContextOptions<Archive> options) : DbContext(options)
{
    public DbSet<SavedCase> Cases => Set<SavedCase>();
}

public record Screen(Dictionary<string,string> Values, Result? Result, List<SavedCase> Cases, string Name);
