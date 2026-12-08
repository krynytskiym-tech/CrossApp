using System.Net;

namespace Api.Tests;

// Лаба 12: політика CORS "web" дозволяє лише origin Web з конфігурації (Cors:WebOrigin).
public sealed class CorsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string WebOrigin = "http://localhost:5090";

    [Fact]
    public async Task Get_FromWebOrigin_HasAllowOriginHeader()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Add("Origin", WebOrigin);

        var response = await factory.CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.TryGetValues("Access-Control-Allow-Origin", out var values));
        Assert.Equal(WebOrigin, Assert.Single(values));
    }

    [Fact]
    public async Task Get_FromForeignOrigin_HasNoAllowOriginHeader()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Add("Origin", "http://evil.example");

        var response = await factory.CreateClient().SendAsync(request);

        // Сервер відповідає (CORS — не захист Api), але без дозволу браузер не віддасть відповідь скрипту.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Preflight_ForPost_FromWebOrigin_IsAllowed()
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/products");
        request.Headers.Add("Origin", WebOrigin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type");

        var response = await factory.CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(WebOrigin, Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Contains("POST", string.Join(",", response.Headers.GetValues("Access-Control-Allow-Methods")));
    }
}
