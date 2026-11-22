using System.Text.Json;
using Cartamentis.Application.Persistence;
using Cartamentis.Domain.MindMaps;
using Cartamentis.Domain.Topics;
using Cartamentis.Infrastructure.Persistence;

namespace Cartamentis.Infrastructure.Tests.Persistence;

/// <summary>
/// Round-trip and file-format tests for <see cref="JsonMindMapRepository"/>.
/// Each test uses an isolated temp directory that is cleaned up afterwards (quality gate G5).
/// </summary>
public sealed class JsonMindMapRepositoryTests : IDisposable
{
    private readonly string _tempDir;
    private readonly JsonMindMapRepository _repository = new();

    public JsonMindMapRepositoryTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "CartamentisTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    private string TempFile(string name) => Path.Combine(_tempDir, name);

    private static MindMap CreateSampleMap()
    {
        var mindMap = MindMap.Create("Project Plan", "Central Topic");
        var childA = Topic.CreateChild("Design", mindMap.Id, mindMap.Root);
        var childB = Topic.CreateChild("Implementation", mindMap.Id, mindMap.Root);
        Topic.CreateChild("Wireframes", mindMap.Id, childA);
        Topic.CreateChild("Architecture", mindMap.Id, childA);
        Topic.CreateChild("Backend", mindMap.Id, childB);
        return mindMap;
    }

    private static void AssertTopicEqual(Topic expected, Topic actual)
    {
        Assert.Equal(expected.Id, actual.Id);
        Assert.Equal(expected.Content, actual.Content);
        Assert.Equal(expected.Children.Count(), actual.Children.Count());
        foreach (var (e, a) in expected.Children.Zip(actual.Children))
        {
            AssertTopicEqual(e, a);
        }
    }

    [Fact]
    public async Task SaveAsync_ThenLoadAsync_RoundTripPreservesIdTitleAndTree()
    {
        var original = CreateSampleMap();
        var file = TempFile("map.json");

        await _repository.SaveAsync(original, file);
        var loaded = await _repository.LoadAsync(file);

        Assert.Equal(original.Id, loaded.Id);
        Assert.Equal(original.Title, loaded.Title);
        AssertTopicEqual(original.Root, loaded.Root);
        Assert.Same(loaded, loaded.Root.MindMap);
        Assert.All(loaded.Root.Children, c => Assert.Same(loaded, c.MindMap));
    }

    [Fact]
    public async Task SaveAsync_CreatesJsonFileWithVersionAndCamelCaseProperties()
    {
        var mindMap = CreateSampleMap();
        var file = TempFile("map.json");

        await _repository.SaveAsync(mindMap, file);

        Assert.True(File.Exists(file));
        var json = await File.ReadAllTextAsync(file);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        Assert.Equal(JsonMindMapRepository.CurrentVersion, root.GetProperty("version").GetInt32());
        Assert.Equal(mindMap.Id.ToString(), root.GetProperty("id").GetString());
        Assert.Equal("Project Plan", root.GetProperty("title").GetString());
        Assert.Equal(mindMap.Root.Id.ToString(), root.GetProperty("root").GetProperty("id").GetString());
        Assert.Equal("Central Topic", root.GetProperty("root").GetProperty("content").GetString());
        Assert.Equal(2, root.GetProperty("root").GetProperty("children").GetArrayLength());
    }

    [Fact]
    public async Task SaveAsync_OverwritesExistingFile()
    {
        var file = TempFile("map.json");
        await File.WriteAllTextAsync(file, "old content");
        var mindMap = MindMap.Create("New Map", "Root");

        await _repository.SaveAsync(mindMap, file);
        var loaded = await _repository.LoadAsync(file);

        Assert.Equal("New Map", loaded.Title);
    }

    [Fact]
    public async Task SaveAsync_ThenLoadAsync_PreservesTopicIdsOfDeepTree()
    {
        var original = CreateSampleMap();
        var file = TempFile("map.json");

        await _repository.SaveAsync(original, file);
        var loaded = await _repository.LoadAsync(file);

        var originalIds = Flatten(original.Root).Select(t => t.Id.ToString()).OrderBy(id => id, StringComparer.Ordinal).ToList();
        var loadedIds = Flatten(loaded.Root).Select(t => t.Id.ToString()).OrderBy(id => id, StringComparer.Ordinal).ToList();
        Assert.Equal(originalIds, loadedIds);
    }

    private static IEnumerable<Topic> Flatten(Topic topic)
    {
        yield return topic;
        foreach (var child in topic.Children)
        {
            foreach (var descendant in Flatten(child))
            {
                yield return descendant;
            }
        }
    }

    [Fact]
    public async Task LoadAsync_MissingFile_ThrowsMindMapPersistenceException()
    {
        var ex = await Assert.ThrowsAsync<MindMapPersistenceException>(
            () => _repository.LoadAsync(TempFile("does-not-exist.json")));

        Assert.Contains("not found", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task LoadAsync_EmptyFile_ThrowsMindMapPersistenceException()
    {
        var file = TempFile("empty.json");
        await File.WriteAllTextAsync(file, "   ");

        var ex = await Assert.ThrowsAsync<MindMapPersistenceException>(() => _repository.LoadAsync(file));

        Assert.Contains("empty", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task LoadAsync_InvalidJson_ThrowsMindMapPersistenceException()
    {
        var file = TempFile("broken.json");
        await File.WriteAllTextAsync(file, "{ this is not json !!!");

        var ex = await Assert.ThrowsAsync<MindMapPersistenceException>(() => _repository.LoadAsync(file));

        Assert.Contains("invalid JSON", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task LoadAsync_UnsupportedVersion_ThrowsMindMapPersistenceException()
    {
        var file = TempFile("old-version.json");
        await File.WriteAllTextAsync(file,
            """{"version": 999, "id": "11111111-1111-1111-1111-111111111111", "title": "Old", "root": {"id": "22222222-2222-2222-2222-222222222222", "content": "R", "children": []}}""");

        var ex = await Assert.ThrowsAsync<MindMapPersistenceException>(() => _repository.LoadAsync(file));

        Assert.Contains("version", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task LoadAsync_NoRootTopic_ThrowsMindMapPersistenceException()
    {
        var file = TempFile("no-root.json");
        await File.WriteAllTextAsync(file,
            """{"version": 1, "id": "11111111-1111-1111-1111-111111111111", "title": "NoRoot", "root": null}""");

        var ex = await Assert.ThrowsAsync<MindMapPersistenceException>(() => _repository.LoadAsync(file));

        Assert.Contains("root", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task LoadAsync_InvalidMapId_ThrowsMindMapPersistenceException()
    {
        var file = TempFile("bad-id.json");
        await File.WriteAllTextAsync(file,
            """{"version": 1, "id": "not-a-guid", "title": "T", "root": {"id": "22222222-2222-2222-2222-222222222222", "content": "R", "children": []}}""");

        var ex = await Assert.ThrowsAsync<MindMapPersistenceException>(() => _repository.LoadAsync(file));

        Assert.Contains("mind map id", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task LoadAsync_DuplicateTopicIds_ThrowsMindMapPersistenceException()
    {
        var file = TempFile("dup.json");
        const string topicId = "22222222-2222-2222-2222-222222222222";
        await File.WriteAllTextAsync(file,
            ("{\"version\": 1, \"id\": \"11111111-1111-1111-1111-111111111111\", \"title\": \"Dup\", \"root\": {\"id\": \"" + topicId + "\", \"content\": \"R\", \"children\": [{\"id\": \"" + topicId + "\", \"content\": \"C\", \"children\": []}]}}"));

        var ex = await Assert.ThrowsAsync<MindMapPersistenceException>(() => _repository.LoadAsync(file));

        Assert.Contains("Duplicate topic id", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task LoadAsync_EmptyTopicContent_ThrowsMindMapPersistenceException()
    {
        var file = TempFile("empty-topic.json");
        await File.WriteAllTextAsync(file,
            """{"version": 1, "id": "11111111-1111-1111-1111-111111111111", "title": "T", "root": {"id": "22222222-2222-2222-2222-222222222222", "content": "  ", "children": []}}""");

        var ex = await Assert.ThrowsAsync<MindMapPersistenceException>(() => _repository.LoadAsync(file));

        Assert.Contains("empty content", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SaveAsync_MissingDirectory_CreatesItAndSaves()
    {
        // Needed for autosave files under AppData, where the directory may not exist yet.
        var mindMap = MindMap.Create("T", "Root");
        var path = Path.Combine(_tempDir, "missing-dir", "map.json");

        await _repository.SaveAsync(mindMap, path);

        Assert.True(File.Exists(path));
        var loaded = await _repository.LoadAsync(path);
        Assert.Equal("T", loaded.Title);
    }
}
