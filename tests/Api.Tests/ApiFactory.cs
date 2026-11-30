using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace Api.Tests;

// Фабрика API для тестів: той самий Program.cs, але БД — окремий тимчасовий файл SQLite,
// тож тести не чіпають src/Api/data/app.db. Схему створює Migrate() у Development під час старту.
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public ApiFactory() : this(NewDatabasePath()) { }

    internal ApiFactory(string databasePath) => DatabasePath = databasePath;

    public string DatabasePath { get; }

    // false — файл лишається після Dispose (тест «дані переживають перезапуск»).
    public bool DeleteDatabaseOnDispose { get; init; } = true;

    public static string NewDatabasePath() =>
        Path.Combine(Path.GetTempPath(), $"crossapp-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:AppDb", $"Data Source={DatabasePath}");

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && DeleteDatabaseOnDispose)
            DeleteDatabase(DatabasePath);
    }

    public static void DeleteDatabase(string path)
    {
        SqliteConnection.ClearAllPools();   // пул з'єднань тримає файл відкритим
        foreach (var file in new[] { path, path + "-shm", path + "-wal" })
        {
            try { File.Delete(file); } catch (IOException) { /* тимчасовий файл, не критично */ }
        }
    }
}
