using Cartamentis.Application.Persistence;
using Cartamentis.Domain.MindMaps;

namespace Cartamentis.Application.Services;

/// <summary>
/// Result of opening a mind map file, with information about autosave recovery.
/// </summary>
/// <param name="MindMap">The loaded mind map.</param>
/// <param name="FilePath">The original file path the map was opened from (added to the recent list).</param>
/// <param name="RecoveredFromAutosave">True when the map was loaded from the autosave file because it was newer than the main file.</param>
public sealed record OpenMapResult(MindMap MindMap, string FilePath, bool RecoveredFromAutosave);

/// <summary>
/// High-level operations for managing multiple mind maps: creating new maps,
/// opening existing ones (recording them in the recent files list), and deleting them.
/// Also tracks the currently open map, its dirty state (unsaved changes), autosave
/// and crash recovery. The UI only displays decisions; this class owns the logic.
/// </summary>
public sealed class MindMapManager
{
    private readonly IMindMapRepository _repository;
    private MindMapService? _currentService;

    public MindMapManager(IMindMapRepository repository, IRecentFilesService recentFiles)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        RecentFiles = recentFiles ?? throw new ArgumentNullException(nameof(recentFiles));
    }

    /// <summary>The recent files list managed together with map open/delete operations.</summary>
    public IRecentFilesService RecentFiles { get; }

    /// <summary>The currently open mind map, or null when none is open.</summary>
    public MindMap? CurrentMap { get; private set; }

    /// <summary>The file path of the currently open mind map, or null for an unsaved (new) map.</summary>
    public string? CurrentFilePath { get; private set; }

    /// <summary>True when the current map has unsaved changes (a command was executed since the last save).</summary>
    public bool IsDirty { get; private set; }

    /// <summary>Raised whenever <see cref="IsDirty"/> changes.</summary>
    public event EventHandler? DirtyChanged;

    /// <summary>Creates a new untitled mind map.</summary>
    public MindMap CreateNew() => MindMap.Create("Untitled Map", "Central Topic");

    /// <summary>
    /// Attaches the given map and its service as the current one and starts tracking
    /// its dirty state via the command history.
    /// </summary>
    /// <param name="markDirty">Force the dirty flag (e.g. when the map was recovered from an autosave file).</param>
    public void SetCurrentMap(MindMap mindMap, MindMapService service, string? filePath, bool markDirty = false)
    {
        ArgumentNullException.ThrowIfNull(mindMap);
        ArgumentNullException.ThrowIfNull(service);

        if (_currentService != null)
        {
            _currentService.History.Changed -= OnCurrentHistoryChanged;
        }

        CurrentMap = mindMap;
        CurrentFilePath = filePath;
        _currentService = service;
        service.History.Changed += OnCurrentHistoryChanged;
        SetDirty(markDirty || service.History.IsDirty);
    }

    /// <summary>Associates the current (previously unsaved) map with a file path after Save As.</summary>
    public void AssignFilePath(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("File path must not be empty.", nameof(filePath));
        }

        CurrentFilePath = filePath;
        RecentFiles.Add(filePath);
    }

    /// <summary>Marks the current map as saved: clears the history dirty flag and <see cref="IsDirty"/>.</summary>
    public void MarkSaved()
    {
        _currentService?.History.MarkSaved();
        SetDirty(false);
    }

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
    /// Opens a mind map from a file, loading the autosave file instead when it exists and is
    /// newer than the main file (crash recovery). The original path is added to the recent list.
    /// </summary>
    public async Task<OpenMapResult> OpenWithRecoveryAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var loadPath = filePath;
        var recovered = false;
        if (await HasRecoverableAutosaveAsync(filePath, cancellationToken))
        {
            loadPath = GetAutosavePathForFile(filePath);
            recovered = true;
        }

        var mindMap = await _repository.LoadAsync(loadPath, cancellationToken);
        RecentFiles.Add(filePath);
        return new OpenMapResult(mindMap, filePath, recovered);
    }

    /// <summary>
    /// Deletes a mind map file (idempotent) and removes its entry from the recent files list.
    /// </summary>
    public async Task DeleteAsync(string filePath, CancellationToken cancellationToken = default)
    {
        await _repository.DeleteAsync(filePath, cancellationToken);
        RecentFiles.Remove(filePath);
    }

    /// <summary>
    /// Saves the current map to its file path, deletes the autosave file and clears the dirty flag.
    /// </summary>
    /// <exception cref="InvalidOperationException">No map is open or the map has no file path yet (use Save As).</exception>
    public async Task SaveCurrentAsync(CancellationToken cancellationToken = default)
    {
        if (CurrentMap == null)
        {
            throw new InvalidOperationException("No mind map is currently open.");
        }
        if (CurrentFilePath == null)
        {
            throw new InvalidOperationException("The current mind map has no file path yet; use Save As.");
        }

        await _repository.SaveAsync(CurrentMap, CurrentFilePath, cancellationToken);
        await DeleteAutosaveAsync(cancellationToken);
        MarkSaved();
    }

    /// <summary>
    /// Writes the current map to its autosave file when there are unsaved changes.
    /// Does nothing when the map is clean.
    /// </summary>
    public async Task AutosaveCurrentAsync(CancellationToken cancellationToken = default)
    {
        if (!IsDirty || CurrentMap == null)
        {
            return;
        }

        await _repository.SaveAsync(CurrentMap, GetAutosavePath(CurrentFilePath, CurrentMap.Id), cancellationToken);
    }

    /// <summary>Deletes the autosave file of the current map (idempotent). Called after a successful save.</summary>
    public async Task DeleteAutosaveAsync(CancellationToken cancellationToken = default)
    {
        if (CurrentMap == null)
        {
            return;
        }

        await _repository.DeleteAsync(GetAutosavePath(CurrentFilePath, CurrentMap.Id), cancellationToken);
    }

    /// <summary>
    /// Returns true when an autosave file exists for the given path and is newer than the main
    /// file (or the main file does not exist) — i.e. there are changes worth recovering.
    /// </summary>
    public async Task<bool> HasRecoverableAutosaveAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var autosavePath = GetAutosavePathForFile(filePath);
        var autosaveTime = await _repository.GetLastWriteTimeUtcAsync(autosavePath, cancellationToken);
        if (autosaveTime == null)
        {
            return false;
        }

        var mainTime = await _repository.GetLastWriteTimeUtcAsync(filePath, cancellationToken);
        return mainTime == null || autosaveTime > mainTime;
    }

    /// <summary>Autosave path for a map saved at <paramref name="filePath"/>: the file path plus a suffix.</summary>
    public static string GetAutosavePathForFile(string filePath) => filePath + ".autosave.json";

    /// <summary>
    /// Autosave path for the given map: next to the file when it has one, otherwise in the
    /// per-user autosave directory under AppData.
    /// </summary>
    public static string GetAutosavePath(string? filePath, MindMapId mapId)
    {
        if (!string.IsNullOrWhiteSpace(filePath))
        {
            return GetAutosavePathForFile(filePath);
        }

        var directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Cartamentis",
            "autosave");
        return Path.Combine(directory, mapId.ToString() + ".json");
    }

    private void OnCurrentHistoryChanged(object? sender, EventArgs e)
    {
        if (_currentService != null)
        {
            SetDirty(_currentService.History.IsDirty);
        }
    }

    private void SetDirty(bool value)
    {
        if (IsDirty == value)
        {
            return;
        }

        IsDirty = value;
        DirtyChanged?.Invoke(this, EventArgs.Empty);
    }
}
