using System.Text.Json;
using Cartamentis.Application.Persistence;
using Cartamentis.Domain.Connections;
using Cartamentis.Domain.MindMaps;
using Cartamentis.Domain.Topics;

namespace Cartamentis.Infrastructure.Persistence;

/// <summary>
/// Saves and loads mind maps as versioned JSON files using <see cref="System.Text.Json"/>.
/// The domain model is mapped to/from DTOs so the domain stays free of serialization concerns.
/// </summary>
public sealed class JsonMindMapRepository : IMindMapRepository
{
    /// <summary>Current file format version written by <see cref="SaveAsync"/>.</summary>
    public const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <inheritdoc />
    public async Task SaveAsync(MindMap mindMap, string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mindMap);

        var dto = ToDto(mindMap);
        var json = JsonSerializer.Serialize(dto, SerializerOptions);

        try
        {
            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }
            await File.WriteAllTextAsync(filePath, json, cancellationToken);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            throw new MindMapPersistenceException($"Cannot save mind map to '{filePath}': {ex.Message}", ex);
        }
    }

    /// <inheritdoc />
    public async Task<MindMap> LoadAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
        {
            throw new MindMapPersistenceException($"File not found: '{filePath}'.");
        }

        string json;
        try
        {
            json = await File.ReadAllTextAsync(filePath, cancellationToken);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            throw new MindMapPersistenceException($"Cannot read file '{filePath}': {ex.Message}", ex);
        }

        if (string.IsNullOrWhiteSpace(json))
        {
            throw new MindMapPersistenceException($"File '{filePath}' is empty.");
        }

        MindMapDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<MindMapDto>(json, SerializerOptions);
        }
        catch (JsonException ex)
        {
            throw new MindMapPersistenceException($"File '{filePath}' is not a valid mind map file (invalid JSON).", ex);
        }

        if (dto == null)
        {
            throw new MindMapPersistenceException($"File '{filePath}' is not a valid mind map file.");
        }
        if (dto.Version != CurrentVersion)
        {
            throw new MindMapPersistenceException($"File '{filePath}' uses unsupported format version {dto.Version} (supported version: {CurrentVersion}).");
        }
        if (dto.Root == null)
        {
            throw new MindMapPersistenceException($"File '{filePath}' has no root topic.");
        }
        if (!Guid.TryParse(dto.Id, out var mapId))
        {
            throw new MindMapPersistenceException($"File '{filePath}' has an invalid mind map id '{dto.Id}'.");
        }

        try
        {
            // A shell map hosts the topics while the tree is rebuilt; Restore reassigns
            // the whole tree to the final map instance with the original mind map id.
            var shell = MindMap.Create("restore", "restore");
            var usedIds = new HashSet<Guid>();
            var root = BuildTopic(dto.Root, shell, usedIds);
            var connections = BuildConnections(dto.Connections, filePath);
            return MindMap.Restore(new MindMapId(mapId), dto.Title, root, connections);
        }
        catch (MindMapPersistenceException)
        {
            throw;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            throw new MindMapPersistenceException($"File '{filePath}' has an invalid mind map structure: {ex.Message}", ex);
        }
    }

    /// <inheritdoc />
    public Task DeleteAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
        {
            return Task.CompletedTask;
        }

        try
        {
            File.Delete(filePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            throw new MindMapPersistenceException($"Cannot delete file '{filePath}': {ex.Message}", ex);
        }
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<bool> ExistsAsync(string filePath, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(File.Exists(filePath));
    }

    /// <inheritdoc />
    public Task<DateTime?> GetLastWriteTimeUtcAsync(string filePath, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(File.Exists(filePath) ? File.GetLastWriteTimeUtc(filePath) : (DateTime?)null);
    }

    private static Topic BuildTopic(TopicDto dto, MindMap host, HashSet<Guid> usedIds)
    {
        if (!Guid.TryParse(dto.Id, out var id))
        {
            throw new MindMapPersistenceException($"Invalid topic id '{dto.Id}'.");
        }
        if (!usedIds.Add(id))
        {
            throw new MindMapPersistenceException($"Duplicate topic id '{dto.Id}' in file.");
        }
        if (string.IsNullOrWhiteSpace(dto.Content))
        {
            throw new MindMapPersistenceException($"Topic '{dto.Id}' has empty content.");
        }

        var topic = new Topic(new TopicId(id), dto.Content, host);
        foreach (var childDto in dto.Children)
        {
            topic.AddChild(BuildTopic(childDto, host, usedIds));
        }
        return topic;
    }

    private static IReadOnlyList<Connection> BuildConnections(List<ConnectionDto> dtos, string filePath)
    {
        var connections = new List<Connection>(dtos.Count);
        var usedConnectionIds = new HashSet<Guid>();
        foreach (var dto in dtos)
        {
            if (!Guid.TryParse(dto.Id, out var id))
            {
                throw new MindMapPersistenceException($"File '{filePath}' has a connection with an invalid id '{dto.Id}'.");
            }
            if (!usedConnectionIds.Add(id))
            {
                throw new MindMapPersistenceException($"File '{filePath}' has a duplicate connection id '{dto.Id}'.");
            }
            if (!Guid.TryParse(dto.FromTopicId, out var fromId))
            {
                throw new MindMapPersistenceException($"File '{filePath}' has a connection '{dto.Id}' with an invalid fromTopicId '{dto.FromTopicId}'.");
            }
            if (!Guid.TryParse(dto.ToTopicId, out var toId))
            {
                throw new MindMapPersistenceException($"File '{filePath}' has a connection '{dto.Id}' with an invalid toTopicId '{dto.ToTopicId}'.");
            }
            // Endpoint validation (topics exist, no self-loop, no duplicates) happens in MindMap.Restore.
            connections.Add(Connection.Restore(new ConnectionId(id), new TopicId(fromId), new TopicId(toId)));
        }
        return connections;
    }

    private static MindMapDto ToDto(MindMap mindMap) => new()
    {
        Version = CurrentVersion,
        Id = mindMap.Id.ToString(),
        Title = mindMap.Title,
        Root = ToDto(mindMap.Root),
        Connections = mindMap.Connections.Select(ToDto).ToList()
    };

    private static ConnectionDto ToDto(Connection connection) => new()
    {
        Id = connection.Id.ToString(),
        FromTopicId = connection.FromTopicId.ToString(),
        ToTopicId = connection.ToTopicId.ToString()
    };

    private static TopicDto ToDto(Topic topic) => new()
    {
        Id = topic.Id.ToString(),
        Content = topic.Content,
        Children = topic.Children.Select(ToDto).ToList()
    };
}
