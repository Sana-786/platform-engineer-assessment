namespace WebApplication1.Models;

/// <summary>
/// Represents a unit of work submitted via POST /api/work
/// and processed by the background worker.
/// </summary>
public class WorkItem
{
    public Guid   Id           { get; init; } = Guid.NewGuid();
    public string Payload      { get; init; } = string.Empty;
    public WorkItemStatus Status { get; set; } = WorkItemStatus.Queued;
    public DateTimeOffset  CreatedAt   { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ProcessedAt { get; set; }
    public string? ErrorMessage { get; set; }
}

public enum WorkItemStatus
{
    Queued,
    Processing,
    Completed,
    Failed
}

/// <summary>Request body for POST /api/work</summary>
public record WorkRequest(string Payload);

/// <summary>Response returned after enqueuing</summary>
public record WorkEnqueueResponse(Guid WorkItemId, string Message);
