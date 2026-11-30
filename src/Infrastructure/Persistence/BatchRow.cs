namespace Infrastructure.Persistence;

// Партія надходження (рядок таблиці Batches): незмінний аудит «скільки і коли прийшло».
// Залишок зберігається в ProductRow.Quantity; партії його не перераховують.
public sealed class BatchRow
{
    public int Id { get; set; }                        // автоінкремент
    public string ProductId { get; set; } = "";        // зовнішній ключ -> Products.Id
    public int Amount { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }

    public ProductRow Product { get; set; } = null!;   // навігація N -> 1
}
