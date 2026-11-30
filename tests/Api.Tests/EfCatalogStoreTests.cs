using Core;
using Core.Domain;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Api.Tests;

// Модульні тести EfCatalogStore на SQLite в пам'яті. EnsureCreated тут доречний:
// тимчасова БД живе лише під час тесту (у застосунку схема — тільки через міграції).
public sealed class EfCatalogStoreTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:;Foreign Keys=True");

    public EfCatalogStoreTests()
    {
        _connection.Open();   // БД :memory: живе, поки відкрите з'єднання
        using var db = NewContext();
        db.Database.EnsureCreated();
    }

    private AppDbContext NewContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    [Fact]
    public void Add_ThenGetById_RestoresProduct_InNewContext()
    {
        using (var db = NewContext())
            new EfCatalogStore(db).Add(Product.Create("p1", "sku-1", "Цемент", "мішок", 40));

        using (var db = NewContext())   // новий контекст = нічого не закешовано, читання з БД
        {
            var loaded = new EfCatalogStore(db).GetById("p1");
            Assert.NotNull(loaded);
            Assert.Equal("SKU-1", loaded.Sku);   // нормалізація Product.Create збереглась
            Assert.Equal(40, loaded.Quantity);
        }
    }

    [Fact]
    public void Add_CreatesInitialBatch_UpdateDoesNot()
    {
        using (var db = NewContext())
        {
            var store = new EfCatalogStore(db);
            store.Add(Product.Create("p1", "A-1", "Пісок", "т", 12));
            store.Update(Product.Create("p1", "A-1", "Пісок річковий", "т", 7));
        }

        using (var db = NewContext())
        {
            var batch = Assert.Single(db.Batches.AsNoTracking().ToList());
            Assert.Equal("p1", batch.ProductId);
            Assert.Equal(12, batch.Amount);
            Assert.Equal(7, db.Products.AsNoTracking().Single().Quantity);
        }
    }

    [Fact]
    public void Remove_CascadesToBatches()
    {
        using (var db = NewContext())
        {
            var store = new EfCatalogStore(db);
            store.Add(Product.Create("p1", "A-1", "Цегла", "шт", 100));
            Assert.True(store.Remove("p1"));
            Assert.False(store.Remove("p1"));
        }

        using (var db = NewContext())
        {
            Assert.Empty(db.Products.AsNoTracking());
            Assert.Empty(db.Batches.AsNoTracking());
        }
    }

    [Fact]
    public void Add_DuplicateSku_ThrowsDomainException_NotDbError()
    {
        using var db = NewContext();
        var store = new EfCatalogStore(db);
        store.Add(Product.Create("p1", "A-1", "Перший", "шт", 1));

        var ex = Assert.Throws<DomainException>(() => store.Add(Product.Create("p2", "a-1", "Дубль", "шт", 1)));
        Assert.IsType<DbUpdateException>(ex.InnerException);
        Assert.Single(store.List());
    }

    [Fact]
    public void List_IsOrderedBySku()
    {
        using var db = NewContext();
        var store = new EfCatalogStore(db);
        store.Add(Product.Create("p2", "B-2", "Друге", "шт", 1));
        store.Add(Product.Create("p1", "A-1", "Перше", "шт", 1));

        Assert.Equal(new[] { "A-1", "B-2" }, store.List().Select(p => p.Sku));
    }

    public void Dispose() => _connection.Dispose();
}
