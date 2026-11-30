using Core;
using Core.Abstractions;
using Core.Domain;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

// Реалізація незміненого ICatalogStore (тиждень 5) поверх SQLite.
// Синхронні виклики БД — свідоме спрощення для сумісності з контрактом тижня 5.
public sealed class EfCatalogStore(AppDbContext db) : ICatalogStore
{
    private const int SqliteConstraint = 19;   // SQLITE_CONSTRAINT: UNIQUE, NOT NULL, FOREIGN KEY

    // Row -> Product лише через фабрику: інваріанти домену перевіряються і для даних з БД.
    private static Product ToDomain(ProductRow row) =>
        Product.Create(row.Id, row.Sku, row.Name, row.Unit, row.Quantity);

    private static ProductRow ToRow(Product product) => new()
    {
        Id = product.Id,
        Sku = product.Sku,
        Name = product.Name,
        Unit = product.Unit,
        Quantity = product.Quantity
    };

    // OrderBy виконується в SQL; після AsEnumerable мапінг іде вже в пам'яті.
    public IReadOnlyList<Product> List() =>
        db.Products.AsNoTracking()
            .OrderBy(r => r.Sku)
            .AsEnumerable()
            .Select(ToDomain)
            .ToList();

    public Product? GetById(string id) =>
        db.Products.AsNoTracking().SingleOrDefault(r => r.Id == id) is { } row
            ? ToDomain(row)
            : null;

    // Новий товар із ненульовим залишком отримує першу партію — початкове надходження.
    public void Add(Product item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var row = ToRow(item);
        if (item.Quantity > 0)
            row.Batches.Add(new BatchRow { Amount = item.Quantity, ReceivedAt = DateTimeOffset.UtcNow });

        db.Products.Add(row);
        Save();
    }

    // Update замінює поля товару; партії не створює (журнал надходжень не переписується).
    public void Update(Product item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var row = db.Products.SingleOrDefault(r => r.Id == item.Id)
            ?? throw new DomainException($"Немає запису з id={item.Id}.");

        row.Sku = item.Sku;
        row.Name = item.Name;
        row.Unit = item.Unit;
        row.Quantity = item.Quantity;
        Save();
    }

    // Партії товару видаляє сама БД: ON DELETE CASCADE з міграції.
    public bool Remove(string id)
    {
        var row = db.Products.SingleOrDefault(r => r.Id == id);
        if (row is null) return false;

        db.Products.Remove(row);
        Save();
        return true;
    }

    // Порушення обмеження БД (повторний артикул чи id) -> DomainException -> 409 в Api, а не 500.
    private void Save()
    {
        try
        {
            db.SaveChanges();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteErrorCode: SqliteConstraint })
        {
            db.ChangeTracker.Clear();
            throw new DomainException("Запис порушує обмеження бази даних: товар з таким артикулом або id уже існує.", ex);
        }
    }
}
