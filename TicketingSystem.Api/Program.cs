using System.Text.Encodings.Web;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using TicketingSystem.Api.Health;
using TicketingSystem.Api.Middleware;
using TicketingSystem.Api.Validation;
using TicketingSystem.Domain.Interfaces;
using TicketingSystem.Infrastructure.Data;
using TicketingSystem.Infrastructure.Diagnostics;
using TicketingSystem.Infrastructure.Repositories;
using TicketingSystem.Services.Interfaces;
using TicketingSystem.Services.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------- Контролери, валідація, формат JSON ----------
builder.Services.AddControllers(o => o.Filters.Add<FluentValidationFilter>())
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All);
        o.JsonSerializerOptions.WriteIndented = true;
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All);
    o.SerializerOptions.WriteIndented = true;
});
builder.Services.AddValidatorsFromAssemblyContaining<CreateEventRequestValidator>();

// ---------- Swagger ----------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "Ticketing System API",
        Version = "v1",
        Description = "REST API системи дистрибуції квитків на заходи (варіант 19). Дані зберігаються в SQLite через EF Core."
    });
    foreach (var xml in new[] { "TicketingSystem.Api.xml", "TicketingSystem.Services.xml" })
    {
        var path = Path.Combine(AppContext.BaseDirectory, xml);
        if (File.Exists(path)) c.IncludeXmlComments(path);
    }
});

// ---------- CORS: клієнтська частина розміщена на іншому домені ----------
// Cors:AllowedOrigins – адреси через кому; на Render сюди потрапляє хост статичного сайту
var allowedOrigins = (builder.Configuration["Cors:AllowedOrigins"] ?? "")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    // fromService.host на Render – внутрішнє ім'я сервісу; публічна адреса – <ім'я>.onrender.com
    .Select(o => o.Contains("://") || o.Contains('.') || o.StartsWith("localhost") ? o : o + ".onrender.com")
    .Select(o => o.Contains("://") ? o : "https://" + o)
    .ToArray();
builder.Services.AddCors(o => o.AddPolicy("Frontend", p => p
    .WithOrigins(allowedOrigins)
    .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
    .WithHeaders("Content-Type", "X-Api-Key")));

// ---------- База даних (EF Core + PostgreSQL) ----------
// Рядок підключення береться з конфігурації: локально – user-secrets,
// на Render – змінна середовища ConnectionStrings__DefaultConnection
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
bool connectionMissing = string.IsNullOrWhiteSpace(connectionString);
// Без рядка підключення застосунок запускається (наприклад, для dotnet ef migrations add),
// а /health/ready повідомляє, що база недоступна
connectionString = connectionMissing ? "Host=localhost;Database=ticketing" : PostgresConnection.Normalize(connectionString!);
var database = builder.Configuration.GetSection("Database");

builder.Services.AddSingleton(sp => new SqlDiagnosticsInterceptor(
    sp.GetRequiredService<ILogger<SqlDiagnosticsInterceptor>>(),
    TimeSpan.FromMilliseconds(database.GetValue("SlowQueryThresholdMs", 200))));

// Контекст має час життя Scoped: один екземпляр на HTTP-запит
builder.Services.AddDbContext<TicketingDbContext>((sp, options) =>
{
    options.UseNpgsql(connectionString, npgsql => npgsql.EnableRetryOnFailure(3));
    options.AddInterceptors(sp.GetRequiredService<SqlDiagnosticsInterceptor>());
    // Помилку збереження з повним стеком журналює ExceptionHandlingMiddleware, тому EF записує її лише як Debug
    options.ConfigureWarnings(w => w.Log((CoreEventId.SaveChangesFailed, LogLevel.Debug)));
    // Значення параметрів SQL (e-mail покупців тощо) у журнал – лише за явного дозволу і не в Production
    if (database.GetValue("LogSensitiveData", false) && !builder.Environment.IsProduction())
        options.EnableSensitiveDataLogging();
    if (builder.Environment.IsDevelopment())
        options.EnableDetailedErrors();
});

// Репозиторії: інтерфейс -> реалізація на EF Core
builder.Services.AddScoped<IEventRepository, EfEventRepository>();
builder.Services.AddScoped<IVenueRepository, EfVenueRepository>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IEventService, EventService>();
builder.Services.AddScoped<IVenueService, VenueService>();

builder.Services.AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy("API працює."), tags: new[] { "live" })
    .AddCheck<DatabaseHealthCheck>("database", tags: new[] { "ready" });

var app = builder.Build();
var log = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("TicketingSystem.Startup");
log.LogInformation("Запуск Ticketing System API: середовище {Environment}, база PostgreSQL {Database}, CORS: {Origins}",
    app.Environment.EnvironmentName, PostgresConnection.Describe(connectionString),
    allowedOrigins.Length > 0 ? string.Join(", ", allowedOrigins) : "немає");

if (connectionMissing)
    log.LogWarning("Не налаштовано ConnectionStrings:DefaultConnection – база даних недоступна");
else
    await PrepareDatabaseAsync(app, log);

// ---------- Конвеєр обробки запитів ----------
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseCors("Frontend");   // до обробника помилок, щоб і відповіді 4xx/5xx мали заголовки CORS
app.UseMiddleware<ExceptionHandlingMiddleware>();
if (!app.Environment.IsDevelopment())
    app.UseHsts();

if (app.Configuration.GetValue("Swagger:Enabled", true))
{
    app.UseSwagger();
    app.UseSwaggerUI(o =>
    {
        o.SwaggerEndpoint("/swagger/v1/swagger.json", "Ticketing System API v1");
        o.DocumentTitle = "Swagger UI – Ticketing System";
    });
}

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = c => c.Tags.Contains("live"),
    ResponseWriter = HealthResponseWriter.WriteAsync
});
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = c => c.Tags.Contains("ready"),
    ResponseWriter = HealthResponseWriter.WriteAsync
});
app.MapHealthChecks("/health", new HealthCheckOptions { ResponseWriter = HealthResponseWriter.WriteAsync });

// Кореневий маршрут: коротка інформація про сервіс
app.MapGet("/", (IHostEnvironment env) => Results.Ok(new
{
    service = "Ticketing System API",
    environment = env.EnvironmentName,
    docs = "/swagger",
    health = "/health"
})).ExcludeFromDescription();

app.MapControllers();
app.Lifetime.ApplicationStopping.Register(() => log.LogInformation("Зупинка Ticketing System API"));
app.Run();

static async Task PrepareDatabaseAsync(WebApplication app, ILogger log)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<TicketingDbContext>();
    try
    {
        if (app.Configuration.GetValue("Database:MigrateOnStartup", false))
        {
            // Перелік до міграції не запитується: на порожній базі таблиці історії ще немає
            await db.Database.MigrateAsync();
            var applied = (await db.Database.GetAppliedMigrationsAsync()).ToList();
            log.LogInformation("Міграції EF Core застосовано під час запуску, схема актуальна. Застосовано міграцій: {Count}, остання: {Last}",
                applied.Count, applied.LastOrDefault() ?? "немає");
        }

        var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
        if (pending.Count > 0)
        {
            log.LogWarning("Не застосовано міграцій: {Count} ({Migrations}). Виконайте dotnet ef database update",
                pending.Count, string.Join(", ", pending));
            return;
        }

        if (app.Configuration.GetValue("Database:SeedDemoData", true) && await DemoData.SeedAsync(db))
            log.LogInformation("База даних була порожньою: додано стартові майданчики і заходи");
    }
    catch (Exception ex)
    {
        // Рядок підключення до журналу не записується
        log.LogError(ex, "Не вдалося підготувати базу даних під час запуску");
    }
}
