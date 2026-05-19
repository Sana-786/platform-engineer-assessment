using Azure.Identity;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using System.Text.Json;
using WebApplication1.Models;

namespace WebApplication1.Services;

public interface IServiceBusSender
{
    Task SendAsync(WorkItem item, CancellationToken ct = default);
}

/// <summary>
/// Sends messages to Azure Service Bus using Managed Identity.
/// Gracefully skips sending when Service Bus is not configured (local dev).
/// </summary>
public class ServiceBusSenderService : IServiceBusSender, IAsyncDisposable
{
    private readonly ServiceBusClient? _client;
    private readonly ServiceBusSender? _sender;
    private readonly ILogger<ServiceBusSenderService> _logger;
    private readonly bool _isConfigured;

    public ServiceBusSenderService(
        IOptions<ServiceBusOptions> options,
        ILogger<ServiceBusSenderService> logger)
    {
        _logger = logger;

        var opts = options.Value;

        if (string.IsNullOrWhiteSpace(opts.FullyQualifiedNamespace))
        {
            _logger.LogWarning(
                "ServiceBus:FullyQualifiedNamespace is not configured. " +
                "Messages will not be sent to Service Bus.");
            _isConfigured = false;
            return;
        }

        // Managed Identity — no SAS key, no password
        _client       = new ServiceBusClient(opts.FullyQualifiedNamespace, new DefaultAzureCredential());
        _sender       = _client.CreateSender(opts.QueueName);
        _isConfigured = true;
    }

    public async Task SendAsync(WorkItem item, CancellationToken ct = default)
    {
        if (!_isConfigured)
        {
            _logger.LogWarning(
                "Service Bus not configured — skipping send for work item {WorkItemId}. " +
                "Item is saved in memory only.", item.Id);
            return;
        }

        var body    = JsonSerializer.Serialize(item);
        var message = new ServiceBusMessage(body)
        {
            MessageId     = item.Id.ToString(),
            ContentType   = "application/json",
            Subject       = "WorkItem",
            CorrelationId = Activity.Current?.TraceId.ToString()
        };

        _logger.LogInformation("Sending work item {WorkItemId} to Service Bus", item.Id);
        await _sender!.SendMessageAsync(message, ct);
    }

    public async ValueTask DisposeAsync()
    {
        if (_sender is not null) await _sender.DisposeAsync();
        if (_client is not null) await _client.DisposeAsync();
    }
}