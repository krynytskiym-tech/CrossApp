using System.ComponentModel.DataAnnotations;

namespace Web.Contracts;

// Клієнтська модель товару. Поля й типи збігаються з ProductDto/SaveProductRequest Api,
// тож System.Net.Http.Json (camelCase, без урахування регістру) мапить їх без атрибутів.
// DataAnnotations — лише зручність для користувача: остаточні правила перевіряє Api.
public sealed class ProductModel
{
    public string Id { get; set; } = "";

    [Required(ErrorMessage = "Артикул обов'язковий.")]
    [StringLength(32, ErrorMessage = "Артикул — до 32 символів.")]
    public string Sku { get; set; } = "";

    [Required(ErrorMessage = "Назва обов'язкова.")]
    [StringLength(200, ErrorMessage = "Назва — до 200 символів.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Одиниця виміру обов'язкова.")]
    [StringLength(20, ErrorMessage = "Одиниця виміру — до 20 символів.")]
    public string Unit { get; set; } = "";

    [Range(0, int.MaxValue, ErrorMessage = "Кількість не може бути від'ємною.")]
    public int Quantity { get; set; }
}
