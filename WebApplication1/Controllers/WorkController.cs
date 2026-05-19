using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.DataContracts;
using Microsoft.AspNetCore.Mvc;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class WorkController : ControllerBase
{
    private readonly IWorkItemStore          _store;
    private readonly IServiceBusSender       _sender;
    private readonly TelemetryClient         _telemetry;
    private readonly ILogger<WorkController> _logger;

    public WorkController(
        IWorkItemStore store,
        IServiceBusSender sender,
        TelemetryClient telemetry,
        ILogger<WorkController> logger)
    {
        _store     = store;
        _sender    = sender;
        _telemetry = telemetry;
        _logger    = logger;
    }

    // ──────────────────────────────────────────────────────────
    // GET /api/work
    // Returns all work items (queued, processing, completed, failed)
    // ──────────────────────────────────────────────────────────
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<WorkItem>), StatusCodes.Status200OK)]
    public IActionResult GetAll()
    {
        var items = _store.GetAll();

        _logger.LogInformation("GET /api/work returned {Count} items", items.Count);

        // Custom metric — visible in Application Insights Metrics Explorer
        _telemetry.TrackMetric("WorkItems.TotalCount", items.Count);

        return Ok(items);
    }

    // ──────────────────────────────────────────────────────────
    // POST /api/work
    // Validates the request, saves to store, enqueues to Service Bus
    // Returns 202 Accepted immediately (async processing)
    // ──────────────────────────────────────────────────────────
    [HttpPost]
    [ProducesResponseType(typeof(WorkEnqueueResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Enqueue(
        [FromBody] WorkRequest request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Payload))
            return BadRequest(new { error = "Payload must not be empty." });

        var item = new WorkItem
        {
            Payload = request.Payload,
            Status  = WorkItemStatus.Queued
        };

        // Save immediately so GET /api/work shows it as "Queued" right away
        _store.Add(item);

        try
        {
            await _sender.SendAsync(item, ct);

            _logger.LogInformation("Work item {WorkItemId} enqueued with payload '{Payload}'",
                item.Id, item.Payload);

            // Custom event — includes payload so it is visible in App Insights Logs
            _telemetry.TrackEvent("WorkItem.Enqueued",
                new Dictionary<string, string>
                {
                    ["workItemId"]    = item.Id.ToString(),
                    ["payload"]       = item.Payload,
                    ["deliveryCount"] = "0"
                });

            return AcceptedAtAction(nameof(GetAll),
                new WorkEnqueueResponse(item.Id, "Work item enqueued successfully."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to enqueue work item {WorkItemId}", item.Id);

            item.Status       = WorkItemStatus.Failed;
            item.ErrorMessage = ex.Message;
            _store.Update(item);

            _telemetry.TrackException(ex,
                new Dictionary<string, string>
                {
                    ["workItemId"] = item.Id.ToString(),
                    ["payload"]    = item.Payload
                });

            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { error = "Failed to enqueue work item. Please retry." });
        }
    }
}