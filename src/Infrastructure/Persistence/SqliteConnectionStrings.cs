using Microsoft.Data.Sqlite;

namespace Infrastructure.Persistence;

public static class SqliteConnectionStrings
{
    public const string Default = "Data Source=data/app.db";

  
    public static string Resolve(string? raw, string baseDirectory)
    {
        var builder = new SqliteConnectionStringBuilder(string.IsNullOrWhiteSpace(raw) ? Default : raw);

        if (builder.DataSource != ":memory:" && !Path.IsPathRooted(builder.DataSource))
            builder.DataSource = Path.GetFullPath(Path.Combine(baseDirectory, builder.DataSource)); //


        builder.ForeignKeys ??= true;

        var directory = Path.GetDirectoryName(builder.DataSource);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        return builder.ToString();
    }
}
