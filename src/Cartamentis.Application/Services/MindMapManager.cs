using Cartamentis.Application.Persistence;
using Cartamentis.Domain.MindMaps;

namespace Cartamentis.Application.Services;

/// <summary>
/// High-level operations for managing multiple mind maps: creating new maps,
/// opening existing ones (recording them in the recent files list), and deleting them.
/// </summary>
public sealed class MindMapManager
{
    private readonly IMindMapRepository _repository;

    public MindMapManager(IMindMapRepository repository, IRecentFilesService recentFiles)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        RecentFiles = recentFiles ?? throw new ArgumentNullException(nameof(recentFiles));
    }

    /// <summary>The recent files list managed together with map open/delete operations.</summary>
    public IRecentFilesService RecentFiles { get; }

    /// <summary>Creates a new untitled mind map.</summary>
    public MindMap CreateNew() => MindMap.Create("Untitled Map", "Central Topic");

    /// <summary>
    /// Opens a mind map from a file and adds the path to the recent files list.
    /// The recent list is only updated when the load succeeds.
    /// </summary>
    /// <exception cref="MindMapPersistenceException">Thrown when the file cannot be loaded.</exception>
    public async Task<MindMap> OpenAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var mindMap = await _repository.LoadAsync(filePath, cancellationToken);
        RecentFiles.Add(filePath);
        return mindMap;
    }

    /// <summary>
    /// Deletes a mind map file (idempotent) and removes its entry from the recent files list.
    /// </summary>
    public async Task DeleteAsync(string filePath, CancellationToken cancellationToken = default)
    {
        await _repository.DeleteAsync(filePath, cancellationToken);
        RecentFiles.Remove(filePath);
    }
}
