using Cartamentis.Domain.Topics;

namespace Cartamentis.Domain.Connections;

/// <summary>
/// A directed cross-link between two topics of the same mind map, independent of the
/// parent-child tree structure. Duplicate detection is order-insensitive (see
/// <see cref="Connects"/>), so A→B and B→A are the same connection.
/// </summary>
public sealed class Connection
{
    private Connection(ConnectionId id, TopicId fromTopicId, TopicId toTopicId)
    {
        Id = id;
        FromTopicId = fromTopicId;
        ToTopicId = toTopicId;
    }

    /// <summary>
    /// Gets the unique identifier of this connection.
    /// </summary>
    public ConnectionId Id { get; }

    /// <summary>
    /// Gets the id of the source topic.
    /// </summary>
    public TopicId FromTopicId { get; }

    /// <summary>
    /// Gets the id of the target topic.
    /// </summary>
    public TopicId ToTopicId { get; }

    /// <summary>
    /// Creates a new connection with a freshly generated id.
    /// </summary>
    public static Connection Create(TopicId fromTopicId, TopicId toTopicId)
        => new(ConnectionId.New(), fromTopicId, toTopicId);

    /// <summary>
    /// Restores a connection with a persisted id (used by persistence and undo).
    /// </summary>
    public static Connection Restore(ConnectionId id, TopicId fromTopicId, TopicId toTopicId)
        => new(id, fromTopicId, toTopicId);

    /// <summary>
    /// Returns true when this connection touches the given topic (either endpoint).
    /// </summary>
    public bool Involves(TopicId topicId)
        => FromTopicId == topicId || ToTopicId == topicId;

    /// <summary>
    /// Returns true when this connection links the two given topics in either direction.
    /// </summary>
    public bool Connects(TopicId a, TopicId b)
        => (FromTopicId == a && ToTopicId == b) || (FromTopicId == b && ToTopicId == a);

    public override bool Equals(object? obj)
        => obj is Connection other && Id == other.Id;

    public override int GetHashCode() => Id.GetHashCode();

    public override string ToString() => $"{FromTopicId} -> {ToTopicId}";
}
