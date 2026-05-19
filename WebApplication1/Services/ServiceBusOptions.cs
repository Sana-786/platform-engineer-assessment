namespace WebApplication1.Services;

/// <summary>
/// Bound from the "ServiceBus" section in Azure App Configuration.
///
/// Keys stored in App Config (labelled per environment):
///   ServiceBus:FullyQualifiedNamespace  → e.g. myns.servicebus.windows.net
///   ServiceBus:QueueName                → e.g. work-queue
///   ServiceBus:ConnectionString         → only needed for the health check
/// </summary>
public class ServiceBusOptions
{
    public string  FullyQualifiedNamespace { get; set; } = string.Empty;
    public string  QueueName               { get; set; } = "work-queue";
    public string? ConnectionString        { get; set; }
}
