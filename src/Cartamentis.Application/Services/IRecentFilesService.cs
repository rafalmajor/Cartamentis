namespace Cartamentis.Application.Services;

/// <summary>
/// Tracks the most recently used mind map files (MRU list).
/// </summary>
public interface IRecentFilesService
{
    /// <summary>Returns the recent file paths, most recent first.</summary>
    IReadOnlyList<string> GetAll();

    /// <summary>Adds a file path to the front of the list (deduplicated, capped at the maximum).</summary>
    void Add(string filePath);

    /// <summary>Removes a file path from the list if present.</summary>
    void Remove(string filePath);
}
