namespace Cartamentis.Infrastructure.Persistence;

/// <summary>
/// Serializable representation of a mind map file. Serialized with camelCase property names:
/// <c>{ "version": 1, "id": "...", "title": "...", "root": { ... } }</c>.
/// </summary>
public sealed class MindMapDto
{
    public int Version { get; set; }
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public TopicDto? Root { get; set; }
}
