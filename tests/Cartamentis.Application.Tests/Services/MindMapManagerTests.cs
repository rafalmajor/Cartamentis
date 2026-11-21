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
}
