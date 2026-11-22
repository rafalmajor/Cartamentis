using Cartamentis.Application.Commands.Undoable;
using Cartamentis.Application.Persistence;
using Cartamentis.Application.Services;
using Cartamentis.Application.Tests.Fakes;
using Cartamentis.Domain.MindMaps;

namespace Cartamentis.Application.Tests.Services;

/// <summary>
/// Tests for <see cref="MindMapManager"/> using an in-memory repository and a temp-file recent list.
/// </summary>
public sealed class MindMapManagerTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _recentFile;
    private readonly InMemoryMindMapRepository _repository = new();
    private readonly RecentFilesService _recentFiles;
    private readonly MindMapManager _manager;

    public MindMapManagerTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "CartamentisTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _recentFile = Path.Combine(_tempDir, "recent.json");
        _recentFiles = new RecentFilesService(_recentFile);
        _manager = new MindMapManager(_repository, _recentFiles);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [Fact]
    public void Constructor_WithNullRepository_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new MindMapManager(null!, _recentFiles));
    }

    [Fact]
    public void Constructor_WithNullRecentFiles_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new MindMapManager(_repository, null!));
    }

    [Fact]
    public void CreateNew_ReturnsUntitledMapWithRootTopic()
    {
        var mindMap = _manager.CreateNew();

        Assert.False(string.IsNullOrWhiteSpace(mindMap.Title));
        Assert.NotNull(mindMap.Root);
        Assert.Empty(mindMap.Root.Children);
    }

    [Fact]
    public async Task OpenAsync_LoadsMapAndAddsPathToRecentFiles()
    {
        var mindMap = MindMap.Create("Project", "Root");
        await _repository.SaveAsync(mindMap, "map.json");

        var loaded = await _manager.OpenAsync("map.json");

        Assert.Same(mindMap, loaded);
        Assert.Equal(new[] { "map.json" }, _recentFiles.GetAll());
    }

    [Fact]
    public async Task OpenAsync_WhenLoadFails_ThrowsAndDoesNotTouchRecentFiles()
    {
        await Assert.ThrowsAsync<MindMapPersistenceException>(() => _manager.OpenAsync("missing.json"));

        Assert.Empty(_recentFiles.GetAll());
    }

    [Fact]
    public async Task DeleteAsync_RemovesMapFromRepositoryAndRecentFiles()
    {
        var mindMap = MindMap.Create("ToDelete", "Root");
        await _repository.SaveAsync(mindMap, "map.json");
        _recentFiles.Add("map.json");

        await _manager.DeleteAsync("map.json");

        Assert.False(_repository.Store.ContainsKey("map.json"));
        Assert.Empty(_recentFiles.GetAll());
    }

    [Fact]
    public async Task DeleteAsync_WhenFileMissing_StillRemovesRecentEntry()
    {
        _recentFiles.Add("ghost.json");

        await _manager.DeleteAsync("ghost.json");

        Assert.Empty(_recentFiles.GetAll());
    }

    // ==================== Dirty tracking, autosave, recovery (Phase 2, step 7) ====================

    private MindMapService CreateServiceWithMap(out MindMap map)
    {
        map = MindMap.Create("Map", "Root");
        return new MindMapService(map, new LayoutService());
    }

    [Fact]
    public void SetCurrentMap_TracksDirtyStateFromCommandHistory()
    {
        var service = CreateServiceWithMap(out var map);
        var dirtyEvents = 0;
        _manager.DirtyChanged += (_, _) => dirtyEvents++;

        _manager.SetCurrentMap(map, service, filePath: null);

        Assert.False(_manager.IsDirty);
        Assert.Same(map, _manager.CurrentMap);
        Assert.Null(_manager.CurrentFilePath);

        service.History.Execute(new AddTopicCommand(service, map.Root.Id, "Child", asSibling: false));

        Assert.True(_manager.IsDirty);
        Assert.Equal(1, dirtyEvents);

        _manager.MarkSaved();

        Assert.False(_manager.IsDirty);
        Assert.Equal(2, dirtyEvents);
    }

    [Fact]
    public void SetCurrentMap_WithMarkDirty_SetsIsDirtyImmediately()
    {
        var service = CreateServiceWithMap(out var map);

        _manager.SetCurrentMap(map, service, "map.json", markDirty: true);

        Assert.True(_manager.IsDirty);
    }

    [Fact]
    public async Task AutosaveCurrentAsync_WhenDirty_WritesAutosaveFileNextToMap()
    {
        var service = CreateServiceWithMap(out var map);
        _manager.SetCurrentMap(map, service, "map.json");
        service.History.Execute(new AddTopicCommand(service, map.Root.Id, "Child", asSibling: false));

        await _manager.AutosaveCurrentAsync();

        var autosavePath = MindMapManager.GetAutosavePathForFile("map.json");
        Assert.True(_repository.Store.ContainsKey(autosavePath));
    }

    [Fact]
    public async Task AutosaveCurrentAsync_WhenClean_DoesNothing()
    {
        var service = CreateServiceWithMap(out var map);
        _manager.SetCurrentMap(map, service, "map.json");

        await _manager.AutosaveCurrentAsync();

        Assert.Empty(_repository.Store);
    }

    [Fact]
    public async Task AutosaveCurrentAsync_ForUnsavedMap_UsesAppDataAutosaveDirectory()
    {
        var service = CreateServiceWithMap(out var map);
        _manager.SetCurrentMap(map, service, filePath: null);
        service.History.Execute(new AddTopicCommand(service, map.Root.Id, "Child", asSibling: false));

        await _manager.AutosaveCurrentAsync();

        var expected = MindMapManager.GetAutosavePath(null, map.Id);
        Assert.True(_repository.Store.ContainsKey(expected));
        Assert.Contains("autosave", expected);
    }

    [Fact]
    public async Task SaveCurrentAsync_SavesToFilePath_DeletesAutosave_AndClearsDirty()
    {
        var service = CreateServiceWithMap(out var map);
        _manager.SetCurrentMap(map, service, "map.json");
        service.History.Execute(new AddTopicCommand(service, map.Root.Id, "Child", asSibling: false));
        await _manager.AutosaveCurrentAsync();

        await _manager.SaveCurrentAsync();

        Assert.True(_repository.Store.ContainsKey("map.json"));
        Assert.False(_repository.Store.ContainsKey(MindMapManager.GetAutosavePathForFile("map.json")));
        Assert.False(_manager.IsDirty);
        Assert.False(service.History.IsDirty);
    }

    [Fact]
    public async Task SaveCurrentAsync_WithoutFilePath_Throws()
    {
        var service = CreateServiceWithMap(out var map);
        _manager.SetCurrentMap(map, service, filePath: null);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _manager.SaveCurrentAsync());
    }

    [Fact]
    public async Task HasRecoverableAutosaveAsync_ReturnsTrueOnlyWhenAutosaveIsNewer()
    {
        var map = MindMap.Create("Map", "Root");
        await _repository.SaveAsync(map, "map.json");
        var autosavePath = MindMapManager.GetAutosavePathForFile("map.json");

        Assert.False(await _manager.HasRecoverableAutosaveAsync("map.json"));

        await _repository.SaveAsync(map, autosavePath);
        var mainTime = await _repository.GetLastWriteTimeUtcAsync("map.json");
        _repository.SetLastWriteTimeUtc(autosavePath, mainTime!.Value.AddMinutes(1));
        Assert.True(await _manager.HasRecoverableAutosaveAsync("map.json"));

        var autosaveTime = await _repository.GetLastWriteTimeUtcAsync(autosavePath);
        _repository.SetLastWriteTimeUtc("map.json", autosaveTime!.Value.AddMinutes(1));
        Assert.False(await _manager.HasRecoverableAutosaveAsync("map.json"));
    }

    [Fact]
    public async Task HasRecoverableAutosaveAsync_WhenMainFileMissing_ReturnsTrue()
    {
        var map = MindMap.Create("Map", "Root");
        await _repository.SaveAsync(map, MindMapManager.GetAutosavePathForFile("ghost.json"));

        Assert.True(await _manager.HasRecoverableAutosaveAsync("ghost.json"));
    }

    [Fact]
    public async Task OpenWithRecoveryAsync_WhenAutosaveNewer_LoadsAutosaveAndReportsRecovery()
    {
        var original = MindMap.Create("Original", "Root");
        await _repository.SaveAsync(original, "map.json");
        var recovered = MindMap.Create("Recovered", "Root");
        var autosavePath = MindMapManager.GetAutosavePathForFile("map.json");
        await _repository.SaveAsync(recovered, autosavePath);
        _repository.SetLastWriteTimeUtc(autosavePath, DateTime.UtcNow.AddMinutes(5));

        var result = await _manager.OpenWithRecoveryAsync("map.json");

        Assert.Same(recovered, result.MindMap);
        Assert.Equal("map.json", result.FilePath);
        Assert.True(result.RecoveredFromAutosave);
        Assert.Equal(new[] { "map.json" }, _recentFiles.GetAll());
    }

    [Fact]
    public async Task OpenWithRecoveryAsync_WithoutAutosave_LoadsMainFile()
    {
        var map = MindMap.Create("Map", "Root");
        await _repository.SaveAsync(map, "map.json");

        var result = await _manager.OpenWithRecoveryAsync("map.json");

        Assert.Same(map, result.MindMap);
        Assert.False(result.RecoveredFromAutosave);
    }

    [Fact]
    public void GetAutosavePathForFile_AppendsSuffix()
    {
        Assert.Equal("map.json.autosave.json", MindMapManager.GetAutosavePathForFile("map.json"));
    }

    [Fact]
    public void AssignFilePath_SetsCurrentFilePathAndAddsToRecent()
    {
        var service = CreateServiceWithMap(out var map);
        _manager.SetCurrentMap(map, service, filePath: null);

        _manager.AssignFilePath("saved.json");

        Assert.Equal("saved.json", _manager.CurrentFilePath);
        Assert.Equal(new[] { "saved.json" }, _recentFiles.GetAll());
    }
}
