using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

// Одиниця роботи: відстежує зміни рядків і формує SQL під час SaveChanges.
// Не потокобезпечний, тому в Api реєструється як Scoped (один на HTTP-запит).
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public const int IdMaxLength = 32;
    public const int SkuMaxLength = 32;
    public const int NameMaxLength = 200;
    public const int UnitMaxLength = 20;

    public DbSet<ProductRow> Products => Set<ProductRow>();
    public DbSet<BatchRow> Batches => Set<BatchRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var product = modelBuilder.Entity<ProductRow>();
        product.HasKey(p => p.Id);                                   // string-ключ
        product.Property(p => p.Id).HasMaxLength(IdMaxLength);
        product.Property(p => p.Sku).IsRequired().HasMaxLength(SkuMaxLength);
        product.Property(p => p.Name).IsRequired().HasMaxLength(NameMaxLength);
        product.Property(p => p.Unit).IsRequired().HasMaxLength(UnitMaxLength);
        product.Property(p => p.Quantity).IsRequired();
        product.HasIndex(p => p.Sku).IsUnique();                     // унікальний артикул

        // 1:N: один товар — багато партій; видалення товару видаляє його партії.
        product.HasMany(p => p.Batches)
            .WithOne(b => b.Product)
            .HasForeignKey(b => b.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<BatchRow>(batch =>
        {
            batch.HasKey(b => b.Id);
            batch.Property(b => b.ProductId).IsRequired().HasMaxLength(IdMaxLength);
            batch.Property(b => b.Amount).IsRequired();
            batch.Property(b => b.ReceivedAt).IsRequired();
        });
    }
}
