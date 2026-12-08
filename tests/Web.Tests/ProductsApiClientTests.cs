using System.Net;
using System.Text;
using Web.Contracts;
using Web.Services;

namespace Web.Tests;

// Модульні тести типізованого клієнта: Api підмінено заглушкою HttpMessageHandler,
// тож перевіряємо саме розбір відповідей 200/204/400/404/409/500 і недоступного Api.
public sealed class ProductsApiClientTests
{
    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            LastRequest = request;
            return Task.FromResult(respond(request));
        }
    }

    private static (ProductsApiClient Client, StubHandler Handler) Create(HttpStatusCode status, string? json = null)
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(status)
        {
            Content = json is null ? null : new StringContent(json, Encoding.UTF8, "application/json")
        });
        var http = new HttpClient(handler) { BaseAddress = new Uri("http://api.test/") };
        return (new ProductsApiClient(http), handler);
    }

    private static ProductModel Sample() => new() { Id = "abc", Sku = "A-100", Name = "Цемент", Unit = "мішок", Quantity = 40 };

    [Fact]
    public async Task List_ReadsPagedResult_AndSendsSearchToApi()
    {
        var (client, handler) = Create(HttpStatusCode.OK,
            """{"items":[{"id":"1","sku":"A-100","name":"Цемент","unit":"мішок","quantity":40}],"total":1,"page":1,"pageSize":10}""");

        var page = await client.ListAsync(page: 1, pageSize: 10, search: "цем ент");

        var item = Assert.Single(page.Items);
        Assert.Equal("A-100", item.Sku);
        Assert.Equal(40, item.Quantity);
        Assert.Equal(1, page.Total);
        Assert.Equal("/api/products", handler.LastRequest!.RequestUri!.AbsolutePath);
        Assert.Contains("search=%D1%86%D0%B5%D0%BC%20%D0%B5%D0%BD%D1%82", handler.LastRequest.RequestUri.Query);
    }

    [Fact]
    public async Task Find_404_ReturnsNull()
    {
        var (client, _) = Create(HttpStatusCode.NotFound);

        Assert.Null(await client.FindAsync("missing"));
    }

    [Fact]
    public async Task Create_201_IsOk()
    {
        var (client, handler) = Create(HttpStatusCode.Created, """{"id":"abc","sku":"A-100","name":"Цемент","unit":"мішок","quantity":40}""");

        var result = await client.CreateAsync(Sample());

        Assert.True(result.Ok);
        Assert.Equal(HttpMethod.Post, handler.LastRequest!.Method);
    }

    [Fact]
    public async Task Create_400_ReturnsFieldErrors()
    {
        var (client, _) = Create(HttpStatusCode.BadRequest,
            """{"title":"One or more validation errors occurred.","status":400,"errors":{"Sku":["Артикул обов'язковий."],"Unit":["Одиниця виміру обов'язкова, до 20 символів."]}}""");

        var result = await client.CreateAsync(new ProductModel());

        Assert.False(result.Ok);
        Assert.Equal("Дані не пройшли перевірку.", result.Message);
        Assert.Equal("Артикул обов'язковий.", Assert.Single(result.ErrorsFor("sku")));   // регістр ключа не важливий
        Assert.Single(result.ErrorsFor("Unit"));
        Assert.Empty(result.ErrorsFor("Name"));
    }

    [Fact]
    public async Task Update_409_ShowsDomainMessage()
    {
        var (client, handler) = Create(HttpStatusCode.Conflict,
            """{"title":"Порушено бізнес-правило.","status":409,"detail":"Товар з артикулом A-100 уже існує."}""");

        var result = await client.UpdateAsync(Sample());

        Assert.False(result.Ok);
        Assert.Equal("Товар з артикулом A-100 уже існує.", result.Message);
        Assert.Equal(HttpMethod.Put, handler.LastRequest!.Method);
        Assert.Equal("/api/products/abc", handler.LastRequest.RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task Delete_404_ReportsMissingRecord()
    {
        var (client, _) = Create(HttpStatusCode.NotFound);

        var result = await client.DeleteAsync("abc");

        Assert.False(result.Ok);
        Assert.Contains("не знайдено", result.Message);
    }

    [Fact]
    public async Task Send_500_ShowsStatusCode()
    {
        var (client, _) = Create(HttpStatusCode.InternalServerError, """{"title":"Внутрішня помилка сервера.","status":500}""");

        var result = await client.CreateAsync(Sample());

        Assert.Equal("Сервер повернув 500.", result.Message);
    }

    [Fact]
    public async Task Send_ApiUnreachable_ReturnsFriendlyMessage()
    {
        var handler = new StubHandler(_ => throw new HttpRequestException("Connection refused"));
        var client = new ProductsApiClient(new HttpClient(handler) { BaseAddress = new Uri("http://api.test/") });

        var result = await client.CreateAsync(Sample());

        Assert.False(result.Ok);
        Assert.Equal(ProductsApiClient.Unavailable, result.Message);
    }
}
