using Azure.Identity;
using Microsoft.Extensions.Configuration.AzureAppConfiguration;
using WebApplication1.HealthChecks;
using WebApplication1.Services;
using WebApplication1.Workers;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using HealthChecks.UI.Client;

var builder = WebApplication.CreateBuilder(args);

// ─────────────────────────────────────────────────────────────
// 1. Azure App Configuration
// ─────────────────────────────────────────────────────────────
var appConfigEndpoint = builder.Configuration["AppConfiguration:Endpoint"];

if (!string.IsNullOrWhiteSpace(appConfigEndpoint))
{
    builder.Configuration.AddAzureAppConfiguration(options =>
    {
        options
            .Connect(new Uri(appConfigEndpoint), new DefaultAzureCredential())
            .Select(KeyFilter.Any, LabelFilter.Null)
            .Select(KeyFilter.Any, builder.Environment.EnvironmentName)
            .ConfigureKeyVault(kv => kv.SetCredential(new DefaultAzureCredential()))
            .ConfigureRefresh(refresh =>
            {
                refresh
                    .Register("WebApplication1:Sentinel", refreshAll: true)
                    .SetRefreshInterval(TimeSpan.FromSeconds(30));
            });
    });

    builder.Services.AddAzureAppConfiguration();
}
else
{
    Console.WriteLine("WARNING: AppConfiguration:Endpoint is not set in appsettings.json. " +
                      "Running without Azure App Configuration.");
}

// ─────────────────────────────────────────────────────────────
// Debug — verify all 5 App Config keys are loaded
// Only shows first 30 chars for secrets — never logs full values
// ─────────────────────────────────────────────────────────────
static string Mask(string? value, int show = 30) =>
    string.IsNullOrWhiteSpace(value)
        ? "❌ NOT LOADED"
        : (value.Length <= show ? $"{value} ✅" : $"{value[..show]}... ✅");

var sbNs     = builder.Configuration["ServiceBus:FullyQualifiedNamespace"];
var sbQ      = builder.Configuration["ServiceBus:QueueName"];
var sbCs     = builder.Configuration["ServiceBus:ConnectionString"];
var aiCs     = builder.Configuration["ApplicationInsights:ConnectionString"];
var sentinel = builder.Configuration["WebApplication1:Sentinel"];

Console.WriteLine("─────────────────────────────────────────────");
Console.WriteLine("  App Configuration keys loaded:");
Console.WriteLine($"  ServiceBus:FullyQualifiedNamespace  = {Mask(sbNs)}");
Console.WriteLine($"  ServiceBus:QueueName                = {Mask(sbQ)}");
Console.WriteLine($"  ServiceBus:ConnectionString         = {Mask(sbCs)}");
Console.WriteLine($"  ApplicationInsights:ConnectionString = {Mask(aiCs)}");
Console.WriteLine($"  WebApplication1:Sentinel            = {Mask(sentinel)}");
Console.WriteLine("─────────────────────────────────────────────");

// ─────────────────────────────────────────────────────────────
// 2. Application Insights
//    Always registered so TelemetryClient can be injected.
//    Locally no-ops if connection string is empty.
// ─────────────────────────────────────────────────────────────
var aiConnectionString = aiCs;

builder.Services.AddApplicationInsightsTelemetry(options =>
{
    options.ConnectionString       = aiConnectionString ?? string.Empty;
    options.EnableAdaptiveSampling = false;
});

// ─────────────────────────────────────────────────────────────
// 3. Logging → Console always, App Insights only when configured
// ─────────────────────────────────────────────────────────────
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

if (!string.IsNullOrWhiteSpace(aiConnectionString))
{
    builder.Logging.AddApplicationInsights(
        configureTelemetryConfiguration: cfg =>
            cfg.ConnectionString = aiConnectionString,
        configureApplicationInsightsLoggerOptions: _ => { });
}

// ─────────────────────────────────────────────────────────────
// 4. Strongly-typed options bound from App Configuration
// ─────────────────────────────────────────────────────────────
builder.Services.Configure<ServiceBusOptions>(
    builder.Configuration.GetSection("ServiceBus"));

// ─────────────────────────────────────────────────────────────
// 5. Core services
// ─────────────────────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

builder.Services.AddSingleton<IWorkItemStore, InMemoryWorkItemStore>();
builder.Services.AddSingleton<IServiceBusSender, ServiceBusSenderService>();

// ─────────────────────────────────────────────────────────────
// 6. Background worker
// ─────────────────────────────────────────────────────────────
 builder.Services.AddHostedService<WorkerService>();

// ─────────────────────────────────────────────────────────────
// 7. Health checks
//    /health/live  → liveness  (process is up)
//    /health/ready → readiness (Service Bus + store reachable)
// ─────────────────────────────────────────────────────────────
var sbConnectionString = sbCs;
var sbQueueName        = sbQ ?? "work-queue";

builder.Services
    .AddHealthChecks()
    .AddCheck("self",
        () => HealthCheckResult.Healthy("Process is alive"),
        tags: ["live"])
    .AddAzureServiceBusQueue(
        connectionString: sbConnectionString ?? string.Empty,
        queueName: sbQueueName,
        name: "servicebus",
        failureStatus: HealthStatus.Unhealthy,
        tags: ["ready"])
    .AddCheck<WorkItemStoreHealthCheck>(
        name: "work-item-store",
        failureStatus: HealthStatus.Degraded,
        tags: ["ready"]);

// ─────────────────────────────────────────────────────────────
// Build
// ─────────────────────────────────────────────────────────────
var app = builder.Build();

if (!string.IsNullOrWhiteSpace(appConfigEndpoint))
{
    app.UseAzureAppConfiguration();
}

if (app.Environment.IsDevelopment())
{
    // API docs at: http://localhost:5000/openapi/v1.json
    app.MapOpenApi();
}

//app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Suppress favicon 404 from polluting App Insights failures
app.Map("/favicon.ico", () => Results.NoContent());

// ─────────────────────────────────────────────────────────────
// Health endpoints
// ─────────────────────────────────────────────────────────────
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate      = check => check.Tags.Contains("live"),
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate      = check => check.Tags.Contains("ready"),
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

app.Run();