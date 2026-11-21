using System.Text.Json;

namespace Cartamentis.Application.Services;

/// <summary>
/// <see cref="IRecentFilesService"/> persisted as a JSON list in
/// <c>%AppData%/Cartamentis/recent.json</c> (path can be overridden, e.g. for tests).
/// The list is deduplicated, most-recent-first, and capped at <see cref="MaxEntries"/>.
/// A missing or corrupt storage file results in an empty list.
/// </summary>
public sealed class RecentFilesService : IRecentFilesService
{
    /// <summary>Maximum number of entries kept in the recent files list.</summary>
    public const int MaxEntries = 10;

    private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = true };

    private readonly string _storageFilePath;
    private readonly List<string> _entries;

    public RecentFilesService(string? storageFilePath = null)
    {
        _storageFilePath = storageFilePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Cartamentis",
            "recent.json");
        _entries = Load();
    }

    /// <inheritdoc />
    public IReadOnlyList<string> GetAll() => _entries.AsReadOnly();

    /// <inheritdoc />
    public void Add(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("File path must not be empty.", nameof(filePath));
        }

        _entries.RemoveAll(e => string.Equals(e, filePath, StringComparison.OrdinalIgnoreCase));
        _entries.Insert(0, filePath);
        if (_entries.Count > MaxEntries)
        {
            _entries.RemoveRange(MaxEntries, _entries.Count - MaxEntries);
        }
        Save();
    }

    /// <inheritdoc />
    public void Remove(string filePath)
    {
        if (_entries.RemoveAll(e => string.Equals(e, filePath, StringComparison.OrdinalIgnoreCase)) > 0)
        {
            Save();
        }
    }

    private List<string> Load()
    {
        try
        {
            if (!File.Exists(_storageFilePath))
            {
                return new List<string>();
            }
            var json = File.ReadAllText(_storageFilePath);
            return JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return new List<string>();
        }
    }

    private void Save()
    {
        var directory = Path.GetDirectoryName(_storageFilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }
        File.WriteAllText(_storageFilePath, JsonSerializer.Serialize(_entries, SerializerOptions));
    }
}
