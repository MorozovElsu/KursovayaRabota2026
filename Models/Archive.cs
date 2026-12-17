using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace LayerHeat.Models;

[Index(nameof(LoginKey), IsUnique = true)]
public class Account
{
    public int Id { get; set; }
    public required string Login { get; set; }
    public required string LoginKey { get; set; }
    public string PasswordHash { get; set; } = "";
}

public class SavedCase
{
    public int? OwnerId { get; set; }
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Parameters { get; set; } = "";
    public DateTime CreatedUtc { get; set; }
    public Inputs Read() => JsonSerializer.Deserialize<Inputs>(Parameters)!;
}

public class Archive(DbContextOptions<Archive> options) : DbContext(options)
{
    public DbSet<SavedCase> Cases => Set<SavedCase>();
    public DbSet<Account> Accounts => Set<Account>();

    public void Initialize()
    {
        if (Database.EnsureCreated()) return;

        // The original schema has only Cases. Keep its unowned rows intact.
        using var transaction = Database.BeginTransaction();
        var columns = Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM pragma_table_info('Cases') WHERE name = 'OwnerId'");
        if (columns.Single() > 0) return;

        Database.ExecuteSqlRaw("""
            CREATE TABLE Accounts (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Login TEXT NOT NULL,
                LoginKey TEXT NOT NULL UNIQUE,
                PasswordHash TEXT NOT NULL
            );
            ALTER TABLE Cases ADD COLUMN OwnerId INTEGER;
            """);
        transaction.Commit();
    }
}

public record Screen(Dictionary<string,string> Values, Result? Result, List<SavedCase> Cases, string Name);
