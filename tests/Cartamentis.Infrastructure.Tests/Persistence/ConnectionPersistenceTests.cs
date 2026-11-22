using System.Text.Json;
using Cartamentis.Application.Persistence;
using Cartamentis.Domain.MindMaps;
using Cartamentis.Domain.Topics;
using Cartamentis.Infrastructure.Persistence;

namespace Cartamentis.Infrastructure.Tests.Persistence;

/// <summary>
/// Connection persistence tests for <see cref="JsonMindMapRepository"/>:
/// round-trip, backward compatibility with files that have no "connections" field,
/// and validation of malformed connection data.
/// </summary>
public sealed class ConnectionPersistenceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly JsonMindMapRepository _repository = new();

    public ConnectionPersistenceTests()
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

    private static MindMap CreateMapWithConnection(out Topic a, out Topic b)
    {
        var mindMap = MindMap.Create("Map", "Root");
        a = Topic.CreateChild("A", mindMap.Id, mindMap.Root);
        b = Topic.CreateChild("B", mindMap.Id, mindMap.Root);
        mindMap.AddConnection(a.Id, b.Id);
        return mindMap;
    }

    [Fact]
    public async Task SaveLoad_RoundTrip_PreservesConnectionsAndIds()
    {
        var original = CreateMapWithConnection(out var a, out var b);
        var connection = original.Connections[0];
        var file = TempFile("map.json");

        await _repository.SaveAsync(original, file);
        var loaded = await _repository.LoadAsync(file);

        var loadedConnection = Assert.Single(loaded.Connections);
        Assert.Equal(connection.Id, loadedConnection.Id);
        Assert.Equal(a.Id, loadedConnection.FromTopicId);
        Assert.Equal(b.Id, loadedConnection.ToTopicId);
    }

    [Fact]
    public async Task Save_WritesConnectionsFieldInCamelCase()
    {
        var original = CreateMapWithConnection(out var a, out var b);
        var file = TempFile("map.json");

        await _repository.SaveAsync(original, file);
        var json = await File.ReadAllTextAsync(file);

        using var doc = JsonDocument.Parse(json);
        var connections = doc.RootElement.GetProperty("connections");
        var connection = Assert.Single(connections.EnumerateArray());
        Assert.Equal(connection.GetProperty("id").GetString(), original.Connections[0].Id.ToString());
        Assert.Equal(a.Id.ToString(), connection.GetProperty("fromTopicId").GetString());
        Assert.Equal(b.Id.ToString(), connection.GetProperty("toTopicId").GetString());
    }

    [Fact]
    public async Task Load_FileWithoutConnectionsField_LoadsWithZeroConnections()
    {
        // Simulates a file saved by an older version (no "connections" field).
        var legacyJson = """
        {
          "version": 1,
          "id": "11111111-1111-1111-1111-111111111111",
          "title": "Legacy Map",
          "root": {
            "id": "22222222-2222-2222-2222-222222222222",
            "content": "Root",
            "children": [
              { "id": "33333333-3333-3333-3333-333333333333", "content": "Child", "children": [] }
            ]
          }
        }
        """;
        var file = TempFile("legacy.json");
        await File.WriteAllTextAsync(file, legacyJson);

        var loaded = await _repository.LoadAsync(file);

        Assert.Equal("Legacy Map", loaded.Title);
        Assert.Empty(loaded.Connections);
        Assert.Single(loaded.Root.Children);
    }

    [Fact]
    public async Task Load_ConnectionReferencingUnknownTopic_ThrowsPersistenceException()
    {
        var json = """
        {
          "version": 1,
          "id": "11111111-1111-1111-1111-111111111111",
          "title": "Broken",
          "root": { "id": "22222222-2222-2222-2222-222222222222", "content": "Root", "children": [] },
          "connections": [
            { "id": "44444444-4444-4444-4444-444444444444", "fromTopicId": "22222222-2222-2222-2222-222222222222", "toTopicId": "99999999-9999-9999-9999-999999999999" }
          ]
        }
        """;
        var file = TempFile("broken.json");
        await File.WriteAllTextAsync(file, json);

        var ex = await Assert.ThrowsAsync<MindMapPersistenceException>(() => _repository.LoadAsync(file));
        Assert.Contains("invalid mind map structure", ex.Message);
    }

    [Fact]
    public async Task Load_DuplicateConnectionId_ThrowsPersistenceException()
    {
        var json = """
        {
          "version": 1,
          "id": "11111111-1111-1111-1111-111111111111",
          "title": "Dup",
          "root": {
            "id": "22222222-2222-2222-2222-222222222222",
            "content": "Root",
            "children": [
              { "id": "33333333-3333-3333-3333-333333333333", "content": "A", "children": [] },
              { "id": "55555555-5555-5555-5555-555555555555", "content": "B", "children": [] }
            ]
          },
          "connections": [
            { "id": "44444444-4444-4444-4444-444444444444", "fromTopicId": "33333333-3333-3333-3333-333333333333", "toTopicId": "55555555-5555-5555-5555-555555555555" },
            { "id": "44444444-4444-4444-4444-444444444444", "fromTopicId": "33333333-3333-3333-3333-333333333333", "toTopicId": "22222222-2222-2222-2222-222222222222" }
          ]
        }
        """;
        var file = TempFile("dup.json");
        await File.WriteAllTextAsync(file, json);

        await Assert.ThrowsAsync<MindMapPersistenceException>(() => _repository.LoadAsync(file));
    }

    [Fact]
    public async Task Load_SelfLoopConnection_ThrowsPersistenceException()
    {
        var json = """
        {
          "version": 1,
          "id": "11111111-1111-1111-1111-111111111111",
          "title": "SelfLoop",
          "root": { "id": "22222222-2222-2222-2222-222222222222", "content": "Root", "children": [] },
          "connections": [
            { "id": "44444444-4444-4444-4444-444444444444", "fromTopicId": "22222222-2222-2222-2222-222222222222", "toTopicId": "22222222-2222-2222-2222-222222222222" }
          ]
        }
        """;
        var file = TempFile("selfloop.json");
        await File.WriteAllTextAsync(file, json);

        await Assert.ThrowsAsync<MindMapPersistenceException>(() => _repository.LoadAsync(file));
    }

    [Fact]
    public async Task Load_DuplicateConnectionBetweenSameTopics_ThrowsPersistenceException()
    {
        var json = """
        {
          "version": 1,
          "id": "11111111-1111-1111-1111-111111111111",
          "title": "DupPair",
          "root": {
            "id": "22222222-2222-2222-2222-222222222222",
            "content": "Root",
            "children": [
              { "id": "33333333-3333-3333-3333-333333333333", "content": "A", "children": [] },
              { "id": "55555555-5555-5555-5555-555555555555", "content": "B", "children": [] }
            ]
          },
          "connections": [
            { "id": "44444444-4444-4444-4444-444444444444", "fromTopicId": "33333333-3333-3333-3333-333333333333", "toTopicId": "55555555-5555-5555-5555-555555555555" },
            { "id": "66666666-6666-6666-6666-666666666666", "fromTopicId": "55555555-5555-5555-5555-555555555555", "toTopicId": "33333333-3333-3333-3333-333333333333" }
          ]
        }
        """;
        var file = TempFile("duppair.json");
        await File.WriteAllTextAsync(file, json);

        await Assert.ThrowsAsync<MindMapPersistenceException>(() => _repository.LoadAsync(file));
    }
}
