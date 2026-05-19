using Azure.Identity;
using Azure.Messaging.ServiceBus;
using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.DataContracts;
using Microsoft.Extensions.Options;
using System.Text.Json;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Workers;

/// <summary>
/// Background service that:
///   1. Receives messages from Azure Service Bus
///   2. Processes them (domain logic in DoWorkAsync)
///   3. Retries via Service Bus delivery count (abandon → re-queue)
///   4. Dead-letters after MaxDeliveryCount is exhausted (set on the queue in Azure)
///   5. Emits full telemetry to Application Insights for every step
/// </summary>
public class WorkerService : BackgroundService
{
    private readonly IWorkItemStore         _store;
    private readonly TelemetryClient        _telemetry;
    private readonly ILogger<WorkerService> _logger;
    private readonly ServiceBusOptions      _sbOptions;

    private ServiceBusClient?    _client;
    private ServiceBusProcessor? _processor;

    public WorkerService(
        IWorkItemStore store,
        TelemetryClient telemetry,
        ILogger<WorkerService> logger,
        IOptions<ServiceBusOptions> options)
    {
        _store     = store;
        _telemetry = telemetry;
        _logger    = logger;
        _sbOptions = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(_sbOptions.FullyQualifiedNamespace))
        {
            _logger.LogWarning(
                "ServiceBus:FullyQualifiedNamespace not configured — worker will not start.");
            return;
        }

        // Managed Identity — same credential as the sender
        _client = new ServiceBusClient(
            _sbOptions.FullyQualifiedNamespace,
            new DefaultAzureCredential());

        _processor = _client.CreateProcessor(_sbOptions.QueueName, new ServiceBusProcessorOptions
        {
            AutoCompleteMessages       = false, // we complete/abandon manually
            MaxConcurrentCalls         = 2,
            MaxAutoLockRenewalDuration = TimeSpan.FromMinutes(5)
        });

        _processor.ProcessMessageAsync += HandleMessageAsync;
        _processor.ProcessErrorAsync   += HandleErrorAsync;

        _logger.LogInformation(
            "Worker starting — listening on queue '{Queue}'", _sbOptions.QueueName);

        await _processor.StartProcessingAsync(stoppingToken);

        try { await Task.Delay(Timeout.Infinite, stoppingToken); }
        catch (OperationCanceledException) { /* expected on shutdown */ }

        _logger.LogInformation("Worker stopping — draining processor");
        await _processor.StopProcessingAsync();
    }

    // ─────────────────────────────────────────────────────────
    // Message handler — called once per message delivery attempt
    // ─────────────────────────────────────────────────────────
    private async Task HandleMessageAsync(ProcessMessageEventArgs args)
    {
        var messageId     = args.Message.MessageId;
        var deliveryCount = args.Message.DeliveryCount;

        // Wrap in an App Insights dependency span for full distributed tracing
        using var operation = _telemetry.StartOperation<DependencyTelemetry>(
            $"WorkItem.Process:{messageId}");
        operation.Telemetry.Type   = "ServiceBus";
        operation.Telemetry.Target = _sbOptions.QueueName;
        operation.Telemetry.Data   = messageId;

        WorkItem? item = null;

        try
        {
            var body = args.Message.Body.ToString();
            item = JsonSerializer.Deserialize<WorkItem>(body)
                   ?? throw new InvalidOperationException("Null payload after deserialisation.");

            _logger.LogInformation(
                "⚙️  Processing work item {WorkItemId} (delivery #{DeliveryCount})",
                item.Id, deliveryCount);

            item.Status = WorkItemStatus.Processing;
            _store.Update(item);

            // ── Domain logic ────────────────────────────────
            await DoWorkAsync(item, args.CancellationToken);
            // ────────────────────────────────────────────────

            item.Status      = WorkItemStatus.Completed;
            item.ProcessedAt = DateTimeOffset.UtcNow;
            _store.Update(item);

            // Complete = remove from the queue permanently
            await args.CompleteMessageAsync(args.Message);

            operation.Telemetry.Success = true;

            _telemetry.TrackEvent("WorkItem.Completed",
                new Dictionary<string, string>
                {
                    ["workItemId"]    = item.Id.ToString(),
                    ["deliveryCount"] = deliveryCount.ToString()
                });

            _logger.LogInformation(
                "✅ Work item {WorkItemId} completed successfully", item.Id);
        }
        catch (Exception ex)
        {
            operation.Telemetry.Success = false;

            // Log clearly which retry attempt this is
            _logger.LogError(ex,
                "❌ RETRY {DeliveryCount}/3 — Failed to process message {MessageId}. " +
                "Payload: '{Payload}'. Error: {Error}",
                deliveryCount,
                messageId,
                item?.Payload ?? "unknown",
                ex.Message);

            _telemetry.TrackException(ex, new Dictionary<string, string>
            {
                ["messageId"]     = messageId,
                ["deliveryCount"] = deliveryCount.ToString(),
                ["payload"]       = item?.Payload ?? "unknown"
            });

            if (item is not null)
            {
                item.Status       = WorkItemStatus.Failed;
                item.ErrorMessage = $"Attempt {deliveryCount}/3 failed: {ex.Message}";
                _store.Update(item);
            }

            // Warn when this is the final attempt before dead-lettering
            if (deliveryCount >= 3)
            {
                _logger.LogWarning(
                    "DEAD-LETTER — Work item {WorkItemId} exhausted all 3 retries. " +
                    "Moving to dead-letter queue automatically.",
                    item?.Id);

                _telemetry.TrackEvent("WorkItem.DeadLettered",
                    new Dictionary<string, string>
                    {
                        ["workItemId"] = item?.Id.ToString() ?? "unknown",
                        ["payload"]    = item?.Payload ?? "unknown",
                        ["error"]      = ex.Message
                    });
            }

            // Abandon → message returns to queue for retry.
            // Service Bus retries up to MaxDeliveryCount (3),
            // then automatically moves to the dead-letter queue.
            await args.AbandonMessageAsync(args.Message);
        }
    }

    // ─────────────────────────────────────────────────────────
    // Domain logic — replace with your real business logic
    // ─────────────────────────────────────────────────────────
    private static async Task DoWorkAsync(WorkItem item, CancellationToken ct)
    {
        // Simulates processing time
        await Task.Delay(TimeSpan.FromMilliseconds(200), ct);

        // Simulates a real failure — e.g. DB down, external API unavailable
        // Send payload "fail" to trigger retry + dead-letter behaviour comment it when no need to test the failure scenario
        if (item.Payload == "fail")
            throw new Exception($"Simulated processing failure for payload: '{item.Payload}'");
    }

    // ─────────────────────────────────────────────────────────
    // Client-level error handler (auth failures, network issues)
    // ─────────────────────────────────────────────────────────
    private Task HandleErrorAsync(ProcessErrorEventArgs args)
    {
        _logger.LogError(args.Exception,
            "Service Bus processor error. Source={Source} EntityPath={EntityPath}",
            args.ErrorSource, args.EntityPath);

        _telemetry.TrackException(args.Exception, new Dictionary<string, string>
        {
            ["errorSource"] = args.ErrorSource.ToString(),
            ["entityPath"]  = args.EntityPath
        });

        return Task.CompletedTask;
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_processor is not null) await _processor.DisposeAsync();
        if (_client    is not null) await _client.DisposeAsync();
        await base.StopAsync(cancellationToken);
    }
}