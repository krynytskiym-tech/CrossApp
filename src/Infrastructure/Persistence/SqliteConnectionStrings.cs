using Microsoft.Data.Sqlite;

namespace Infrastructure.Persistence;

public static class SqliteConnectionStrings
{
    public const string Default = "Data Source=data/app.db";

    // Відносний шлях у "Data Source" -> абсолютний від baseDirectory (ContentRootPath Api),
    // а не від поточного каталогу терміналу. Каталог для файлу створюється, якщо його немає;
    // зовнішні ключі вмикаються, якщо в рядку не сказано інакше.
    public static string Resolve(string? raw, string baseDirectory)
    {
        var builder = new SqliteConnectionStringBuilder(string.IsNullOrWhiteSpace(raw) ? Default : raw);

        if (builder.DataSource != ":memory:" && !Path.IsPathRooted(builder.DataSource))
            builder.DataSource = Path.GetFullPath(Path.Combine(baseDirectory, builder.DataSource));

        // Зовнішні ключі в SQLite за замовчуванням вимкнені; без них не спрацює ON DELETE CASCADE.
        builder.ForeignKeys ??= true;

        var directory = Path.GetDirectoryName(builder.DataSource);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        return builder.ToString();
    }
}
