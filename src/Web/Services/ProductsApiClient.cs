using System.Net;
using System.Net.Http.Json;
using Web.Contracts;

namespace Web.Services;

// Типізований клієнт Api. HttpClient з базовою адресою з конфігурації (Api:BaseUrl)
// приходить з IHttpClientFactory (AddHttpClient<ProductsApiClient> у Program.cs).
// Web не знає ні бази даних, ні Infrastructure — лише маршрути й JSON.
public sealed class ProductsApiClient(HttpClient http)
{
    public const string Unavailable = "Api недоступний. Перевірте, чи запущено src/Api.";

    // GET api/products?page=&pageSize=&search= — пошук і пагінація виконуються на боці Api.
    public async Task<PagedResultModel<ProductModel>> ListAsync(
        int page = 1, int pageSize = 10, string? search = null, CancellationToken ct = default)
    {
        var url = $"api/products?page={page}&pageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(search))
            url += "&search=" + Uri.EscapeDataString(search.Trim());

        return await http.GetFromJsonAsync<PagedResultModel<ProductModel>>(url, ct)
               ?? new PagedResultModel<ProductModel>([], 0, page, pageSize);
    }

    // GET api/products/{id}: 404 -> null («такого немає»), а не виняток.
    public async Task<ProductModel?> FindAsync(string id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"api/products/{Uri.EscapeDataString(id)}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ProductModel>(ct);
    }

    public Task<ApiResult> CreateAsync(ProductModel model, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "api/products", model, ct);

    public Task<ApiResult> UpdateAsync(ProductModel model, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/products/{Uri.EscapeDataString(model.Id)}", model, ct);

    public Task<ApiResult> DeleteAsync(string id, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Delete, $"api/products/{Uri.EscapeDataString(id)}", body: null, ct);

    private async Task<ApiResult> SendAsync(HttpMethod method, string url, ProductModel? body, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url);
            if (body is not null)
                request.Content = JsonContent.Create(body);

            using var response = await http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
                return ApiResult.Success;

            var problem = await ReadProblemAsync(response, ct);
            return response.StatusCode switch
            {
                HttpStatusCode.BadRequest when problem?.Errors is { Count: > 0 } =>
                    new ApiResult(false, "Дані не пройшли перевірку.", problem.Errors),
                HttpStatusCode.BadRequest =>
                    new ApiResult(false, problem?.Title ?? "Сервер відхилив запит."),
                HttpStatusCode.NotFound =>
                    new ApiResult(false, "Запис не знайдено — можливо, його вже видалили."),
                HttpStatusCode.Conflict =>
                    new ApiResult(false, problem?.Detail ?? problem?.Title ?? "Конфлікт з поточним станом даних."),
                _ =>
                    new ApiResult(false, $"Сервер повернув {(int)response.StatusCode}.")
            };
        }
        catch (HttpRequestException)            // Api не запущений або недоступний по мережі
        {
            return new ApiResult(false, Unavailable);
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)   // тайм-аут HttpClient
        {
            return new ApiResult(false, Unavailable);
        }
    }

    // Тіло помилки може бути порожнім або не-JSON — тоді просто null.
    private static async Task<ProblemResponse?> ReadProblemAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<ProblemResponse>(ct);
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or NotSupportedException)
        {
            return null;
        }
    }
}
