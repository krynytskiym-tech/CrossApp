using System.Net;
using System.Net.Http.Json;
using Api.Contracts;

namespace Api.Tests;

// Лаба 11, DoD 2: дані живуть між запусками. Два окремі запуски API над одним файлом БД.
public sealed class PersistenceTests : IDisposable
{
    private readonly string _databasePath = ApiFactory.NewDatabasePath();

    [Fact]
    public async Task Product_SurvivesRestart()
    {
        var sku = $"R-{Guid.NewGuid():N}"[..12].ToUpperInvariant();
        ProductDto created;

        using (var first = new ApiFactory(_databasePath) { DeleteDatabaseOnDispose = false })
        {
            var client = first.CreateClient();
            var post = await client.PostAsJsonAsync("/api/products",
                new SaveProductRequest(sku, "Цемент М400", "мішок", 40));
            Assert.Equal(HttpStatusCode.Created, post.StatusCode);
            created = (await post.Content.ReadFromJsonAsync<ProductDto>())!;
        }   // «Ctrl+C»: перший застосунок зупинено

        using (var second = new ApiFactory(_databasePath) { DeleteDatabaseOnDispose = false })
        {
            var client = second.CreateClient();

            var loaded = await client.GetFromJsonAsync<ProductDto>($"/api/products/{created.Id}");
            Assert.Equal(created, loaded);

            var page = await client.GetFromJsonAsync<PagedResult<ProductDto>>($"/api/products?search={sku}");
            Assert.Equal(1, page!.Total);
        }
    }

    public void Dispose() => ApiFactory.DeleteDatabase(_databasePath);
}
