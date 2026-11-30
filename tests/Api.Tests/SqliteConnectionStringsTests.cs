using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;

namespace Api.Tests;

// Лаба 11, DoD 4: шлях до БД з конфігурації, відносний -> абсолютний через Path.
public sealed class SqliteConnectionStringsTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"crossapp-cs-{Guid.NewGuid():N}");

    [Fact]
    public void RelativePath_BecomesAbsolute_UnderBaseDirectory_AndFolderIsCreated()
    {
        var result = new SqliteConnectionStringBuilder(
            SqliteConnectionStrings.Resolve("Data Source=data/app.db", _root));

        Assert.True(Path.IsPathRooted(result.DataSource));
        Assert.Equal(Path.Combine(_root, "data", "app.db"), result.DataSource);
        Assert.True(Directory.Exists(Path.Combine(_root, "data")));
        Assert.True(result.ForeignKeys);
    }

    [Fact]
    public void AbsolutePath_IsKept()
    {
        var absolute = Path.Combine(_root, "abs", "x.db");

        var result = new SqliteConnectionStringBuilder(
            SqliteConnectionStrings.Resolve($"Data Source={absolute}", "/ignored"));

        Assert.Equal(absolute, result.DataSource);
    }

    [Fact]
    public void Missing_UsesDefault_DataAppDb()
    {
        var result = new SqliteConnectionStringBuilder(SqliteConnectionStrings.Resolve(null, _root));

        Assert.Equal(Path.Combine(_root, "data", "app.db"), result.DataSource);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }
}
