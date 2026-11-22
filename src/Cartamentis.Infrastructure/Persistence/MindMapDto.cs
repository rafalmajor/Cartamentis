namespace Cartamentis.Infrastructure.Persistence;

/// <summary>
/// Serializable representation of a mind map file. Serialized with camelCase property names:
/// <c>{ "version": 1, "id": "...", "title": "...", "root": { ... }, "connections": [ ... ] }</c>.
/// The <c>connections</c> field is optional for backward compatibility: files saved before
/// connections existed have no such field and load as maps with zero connections.
/// </summary>
public sealed class MindMapDto
{
    public int Version { get; set; }
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public TopicDto? Root { get; set; }
    public List<ConnectionDto> Connections { get; set; } = new();
}
