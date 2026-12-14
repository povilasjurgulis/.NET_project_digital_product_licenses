using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace LicenseManager.Tests;

internal sealed class PurchaseDatabase : IAsyncDisposable
{
    private readonly string path = Path.Combine(Path.GetTempPath(), $"license-purchase-{Guid.NewGuid():N}.db");
    public string StoragePath => path + "-files";
    public string MediaPath => path+"-media";
    public string ConnectionString => new SqliteConnectionStringBuilder
    {
        DataSource = path, Pooling = false, DefaultTimeout = 2
    }.ToString();

    public AppDbContext Open(params IInterceptor[] interceptors) => new(
        new DbContextOptionsBuilder<AppDbContext>().UseSqlite(ConnectionString)
            .AddInterceptors(interceptors).Options);

    public static async Task<PurchaseDatabase> CreateAsync(string? migration = null)
    {
        var database = new PurchaseDatabase();
        await using var context = database.Open();
        await context.GetService<IMigrator>().MigrateAsync(migration);
        foreach (string id in new[] { "client-a", "client-b" })
        {
            string email = $"{id}@example.test";
            context.Users.Add(new IdentityUser(email)
            {
                Id = id, Email = email, NormalizedEmail = email.ToUpperInvariant(),
                NormalizedUserName = email.ToUpperInvariant(), SecurityStamp = Guid.NewGuid().ToString()
            });
        }
        await context.SaveChangesAsync();
        return database;
    }

    public ValueTask DisposeAsync()
    {
        // Tik šio testo sugeneruoti laikini failai; vietinė projekto DB niekada neatidaroma.
        foreach (string suffix in new[] { "", "-wal", "-shm" }) File.Delete(path + suffix);
        if (Directory.Exists(StoragePath))
        {
            foreach (string file in Directory.GetFiles(StoragePath)) File.Delete(file);
            Directory.Delete(StoragePath);
        }
        if(Directory.Exists(MediaPath)){foreach(string file in Directory.GetFiles(MediaPath))File.Delete(file);Directory.Delete(MediaPath);}
        return ValueTask.CompletedTask;
    }
}
