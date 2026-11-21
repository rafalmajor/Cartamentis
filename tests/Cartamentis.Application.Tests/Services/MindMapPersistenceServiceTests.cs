using Cartamentis.Application.Persistence;
using Cartamentis.Application.Services;
using Cartamentis.Application.Tests.Fakes;
using Cartamentis.Domain.MindMaps;
using Cartamentis.Domain.Topics;

namespace Cartamentis.Application.Tests.Services;

/// <summary>
/// Tests for <see cref="MindMapPersistenceService"/> using an in-memory fake repository.
/// </summary>
public class MindMapPersistenceServiceTests
{
    private readonly InMemoryMindMapRepository _repository = new();
    private readonly MindMapPersistenceService _service;

    public MindMapPersistenceServiceTests()
    {
        _service = new MindMapPersistenceService(_repository);
    }

    [Fact]
    public void Constructor_WithNullRepository_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new MindMapPersistenceService(null!));
    }

    [Fact]
    public async Task SaveAsync_DelegatesToRepository()
    {
        var mindMap = MindMap.Create("Saved Map", "Root");
        Topic.CreateChild("Child", mindMap.Id, mindMap.Root);

        await _service.SaveAsync(mindMap, "map.json");

        Assert.True(_repository.Store.ContainsKey("map.json"));
        Assert.Same(mindMap, _repository.Store["map.json"]);
    }

    [Fact]
    public async Task LoadAsync_ReturnsMapFromRepository()
    {
        var mindMap = MindMap.Create("Loaded Map", "Root");
        _repository.Store["map.json"] = mindMap;

        var loaded = await _service.LoadAsync("map.json");

        Assert.Same(mindMap, loaded);
    }

    [Fact]
    public async Task LoadAsync_WhenRepositoryThrows_PersistenceExceptionPropagates()
    {
        await Assert.ThrowsAsync<MindMapPersistenceException>(() => _service.LoadAsync("missing.json"));
    }

    [Fact]
    public async Task SaveAsync_WithNullMindMap_ThrowsArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => _service.SaveAsync(null!, "map.json"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SaveAsync_WithEmptyPath_ThrowsArgumentException(string path)
    {
        var mindMap = MindMap.Create("Map", "Root");

        await Assert.ThrowsAsync<ArgumentException>(() => _service.SaveAsync(mindMap, path));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task LoadAsync_WithEmptyPath_ThrowsArgumentException(string path)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _service.LoadAsync(path));
    }
}
