using Cartamentis.Domain.MindMaps;

namespace Cartamentis.Application.Persistence;

/// <summary>
/// Abstraction for saving and loading mind maps. Implementations live in the Infrastructure layer
/// (e.g. JSON files); the application and UI layers depend only on this interface.
/// </summary>
public interface IMindMapRepository
{
    /// <summary>
    /// Saves the mind map to the specified file path, overwriting any existing file.
    /// </summary>
    Task SaveAsync(MindMap mindMap, string filePath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads a mind map from the specified file path.
    /// </summary>
    /// <exception cref="MindMapPersistenceException">Thrown when the file is missing, malformed, or has an unsupported format version.</exception>
    Task<MindMap> LoadAsync(string filePath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the mind map file. A missing file is not an error (idempotent delete).
    /// </summary>
    /// <exception cref="MindMapPersistenceException">Thrown when the file exists but cannot be deleted.</exception>
    Task DeleteAsync(string filePath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns whether a file exists at the specified path.
    /// </summary>
    Task<bool> ExistsAsync(string filePath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the last write time (UTC) of the file, or <c>null</c> when the file does not exist.
    /// Used to compare an autosave file against the main file (crash recovery).
    /// </summary>
    Task<DateTime?> GetLastWriteTimeUtcAsync(string filePath, CancellationToken cancellationToken = default);
}
