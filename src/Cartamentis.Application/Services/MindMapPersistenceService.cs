using Cartamentis.Application.Persistence;
using Cartamentis.Domain.MindMaps;

namespace Cartamentis.Application.Services;

/// <summary>
/// Application-level entry point for mind map persistence. Delegates to an
/// <see cref="IMindMapRepository"/> so the storage technology can be replaced
/// without touching the application or UI layers.
/// </summary>
public sealed class MindMapPersistenceService
{
    private readonly IMindMapRepository _repository;

    public MindMapPersistenceService(IMindMapRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    /// <summary>
    /// Saves the mind map to the specified file path.
    /// </summary>
    public Task SaveAsync(MindMap mindMap, string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mindMap);
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("File path must not be empty.", nameof(filePath));
        }

        return _repository.SaveAsync(mindMap, filePath, cancellationToken);
    }

    /// <summary>
    /// Loads a mind map from the specified file path.
    /// </summary>
    /// <exception cref="MindMapPersistenceException">Thrown when the file cannot be loaded.</exception>
    public Task<MindMap> LoadAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("File path must not be empty.", nameof(filePath));
        }

        return _repository.LoadAsync(filePath, cancellationToken);
    }
}
