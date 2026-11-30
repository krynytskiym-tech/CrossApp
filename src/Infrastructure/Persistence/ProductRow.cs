namespace Infrastructure.Persistence;

// Модель зберігання (рядок таблиці Products), НЕ доменна сутність.
// Публічні сетери і навігація потрібні EF; правила домену живуть у Core.Domain.Product.
public sealed class ProductRow
{
    public string Id { get; set; } = "";
    public string Sku { get; set; } = "";
    public string Name { get; set; } = "";
    public string Unit { get; set; } = "";
    public int Quantity { get; set; }                 // поточний залишок

    public List<BatchRow> Batches { get; set; } = []; // 1:N — журнал надходжень
}
