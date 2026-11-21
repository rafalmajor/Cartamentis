using Cartamentis.Application.Persistence;
using Cartamentis.Domain.MindMaps;

namespace Cartamentis.Application.Tests.Fakes;

/// <summary>
/// In-memory <see cref="IMindMapRepository"/> fake for application-layer tests.
/// </summary>
public sealed class InMemoryMindMapRepository : IMindMapRepository
{
    public Dictionary<string, MindMap> Store { get; } = new();

    public Task SaveAsync(MindMap mindMap, string filePath, CancellationToken cancellationToken = default)
    {
        Store[filePath] = mindMap;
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
        return Task.CompletedTask;
    }
}
