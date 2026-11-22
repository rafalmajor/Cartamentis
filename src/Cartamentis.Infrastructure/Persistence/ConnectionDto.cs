namespace Cartamentis.Infrastructure.Persistence;

/// <summary>
/// Serializable representation of a cross-connection between two topics:
/// <c>{ "id": "...", "fromTopicId": "...", "toTopicId": "..." }</c>.
/// </summary>
public sealed class ConnectionDto
{
    public string Id { get; set; } = string.Empty;
    public string FromTopicId { get; set; } = string.Empty;
    public string ToTopicId { get; set; } = string.Empty;
}
