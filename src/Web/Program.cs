using Web.Components;
using Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Blazor Web App, режим Interactive Server: компоненти виконуються на сервері Web,
// браузер отримує оновлення інтерфейсу через SignalR.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Лаба 12: базова адреса Api — лише з конфігурації (Api:BaseUrl), жодного localhost у коді.
var apiBaseUrl = builder.Configuration["Api:BaseUrl"]
    ?? throw new InvalidOperationException("Не задано Api:BaseUrl в appsettings.json Web.");

// Типізований HttpClient: фабрика керує з'єднаннями, адреса й тайм-аут налаштовані в одному місці.
builder.Services.AddHttpClient<ProductsApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl.EndsWith('/') ? apiBaseUrl : apiBaseUrl + "/");
    client.Timeout = TimeSpan.FromSeconds(10);
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
