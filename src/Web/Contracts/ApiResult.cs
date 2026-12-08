namespace Web.Contracts;

// Результат зміни даних через Api: успіх або повідомлення для користувача
// і (для 400) словник помилок «поле -> повідомлення» з ValidationProblem.
public sealed record ApiResult(bool Ok, string? Message = null, Dictionary<string, string[]>? Errors = null)
{
    public static readonly ApiResult Success = new(true);

    // Помилки поля незалежно від регістру ключа ("Sku" чи "sku").
    public IReadOnlyList<string> ErrorsFor(string field) =>
        Errors?.FirstOrDefault(e => string.Equals(e.Key, field, StringComparison.OrdinalIgnoreCase)).Value
        ?? [];
}

// Тіло відповіді 400 (ValidationProblem) і 404/409/500 (ProblemDetails) від Api.
public sealed record ProblemResponse(string? Title, string? Detail, Dictionary<string, string[]>? Errors);

// Відповідь GET /api/products: { items, total, page, pageSize }.
public sealed record PagedResultModel<T>(List<T> Items, int Total, int Page, int PageSize)
{
    public int PageCount => PageSize <= 0 ? 0 : (Total + PageSize - 1) / PageSize;
}
