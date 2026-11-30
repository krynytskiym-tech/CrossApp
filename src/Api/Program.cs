using Api;
using Api.Contracts;
using Api.Endpoints;
using Api.Validation;
using Core.Abstractions;
using FluentValidation;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();                    // формат помилок RFC 9457
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddSingleton<IValidator<SaveProductRequest>, SaveProductRequestValidator>();

// Лаба 11: сховище в SQLite. Рядок підключення — ConnectionStrings:AppDb;
// відносний шлях рахується від ContentRootPath (каталог Api), а не від cwd.
// Лямбда (sp, options) читає конфігурацію під час створення контексту, тож тести
// можуть підставити власний файл БД через ConnectionStrings:AppDb.
builder.Services.AddDbContext<AppDbContext>((sp, options) =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var env = sp.GetRequiredService<IHostEnvironment>();
    options.UseSqlite(SqliteConnectionStrings.Resolve(config.GetConnectionString("AppDb"), env.ContentRootPath));
});
// AddDbContext реєструє AppDbContext як Scoped; сховище, що його використовує, теж Scoped.
builder.Services.AddScoped<ICatalogStore, EfCatalogStore>();

var app = builder.Build();

// У Development схема доводиться до останньої міграції під час старту.
// У Production — лише явно: dotnet ef database update (або SQL-скрипт міграцій).
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();               // /openapi/v1.json
    app.MapScalarApiReference();    // /scalar/v1
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapProducts();

app.Run();

// Потрібно для WebApplicationFactory<Program> в інтеграційних тестах.
public partial class Program { }
