namespace Cartamentis.Infrastructure.Persistence;

/// <summary>
/// Serializable representation of a topic node: <c>{ "id": "...", "content": "...", "children": [ ... ] }</c>.
/// </summary>
public sealed class TopicDto
{
    public string Id { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public List<TopicDto> Children { get; set; } = new();
}
