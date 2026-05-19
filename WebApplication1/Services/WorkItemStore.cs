using System.Collections.Concurrent;
using WebApplication1.Models;

namespace WebApplication1.Services;

/// <summary>
/// Contract for the work item store.
/// Swap this implementation with EF Core / Cosmos DB for production.
/// </summary>
public interface IWorkItemStore
{
    void Add(WorkItem item);
    WorkItem? Get(Guid id);
    IReadOnlyList<WorkItem> GetAll();
    void Update(WorkItem item);
    bool IsHealthy { get; }
}

/// <summary>
/// Thread-safe in-memory store using ConcurrentDictionary.
/// No locking needed — all operations are atomic.
/// </summary>
public class InMemoryWorkItemStore : IWorkItemStore
{
    private readonly ConcurrentDictionary<Guid, WorkItem> _store = new();

    public bool IsHealthy => true;

    public void Add(WorkItem item) =>
        _store[item.Id] = item;

    public WorkItem? Get(Guid id) =>
        _store.TryGetValue(id, out var item) ? item : null;

    public IReadOnlyList<WorkItem> GetAll() =>
        _store.Values.OrderByDescending(i => i.CreatedAt).ToList();

    public void Update(WorkItem item) =>
        _store[item.Id] = item;
}
