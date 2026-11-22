using Cartamentis.Application.Persistence;
using Cartamentis.Domain.MindMaps;

namespace Cartamentis.Application.Tests.Fakes;

/// <summary>
/// In-memory <see cref="IMindMapRepository"/> fake for application-layer tests.
/// </summary>
public sealed class InMemoryMindMapRepository : IMindMapRepository
{
    public Dictionary<string, MindMap> Store { get; } = new();

    public Dictionary<string, DateTime> LastWriteTimesUtc { get; } = new();

    public Task SaveAsync(MindMap mindMap, string filePath, CancellationToken cancellationToken = default)
    {
        Store[filePath] = mindMap;
        LastWriteTimesUtc[filePath] = DateTime.UtcNow;
        return Task.CompletedTask;
    }

    public Task<MindMap> LoadAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (!Store.TryGetValue(filePath, out var mindMap))
        {
            throw new MindMapPersistenceException($"File not found: {filePath}");
        }
        return Task.FromResult(mindMap);
    }

    public Task DeleteAsync(string filePath, CancellationToken cancellationToken = default)
    {
        Store.Remove(filePath);
        LastWriteTimesUtc.Remove(filePath);
        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(string filePath, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Store.ContainsKey(filePath));
    }

    public Task<DateTime?> GetLastWriteTimeUtcAsync(string filePath, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(LastWriteTimesUtc.TryGetValue(filePath, out var time) ? time : (DateTime?)null);
    }

    /// <summary>Test helper: sets the stored last write time for a path.</summary>
    public void SetLastWriteTimeUtc(string filePath, DateTime timeUtc)
    {
        LastWriteTimesUtc[filePath] = timeUtc;
    }
}
