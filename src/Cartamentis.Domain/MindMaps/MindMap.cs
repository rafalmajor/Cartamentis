using Cartamentis.Domain.Connections;
using Cartamentis.Domain.Topics;

namespace Cartamentis.Domain.MindMaps;

public sealed class MindMap
{
    public const int MaxTitleLength = 200;

    private readonly List<Connection> _connections = new();

    public MindMapId Id { get; }
    public string Title { get; private set; }
    public Topic Root { get; private set; }

    /// <summary>
    /// Gets the cross-links between arbitrary topics of this map (in addition to the tree edges).
    /// </summary>
    public IReadOnlyList<Connection> Connections => _connections.AsReadOnly();

    private MindMap(MindMapId id, string title, Topic? root)
    {
        Id = id;
        Title = title;
        if (root != null)
        {
            Root = root;
            root.AttachToMindMap(this); // Set the mind map reference on the whole tree
        }
    }

    public static MindMap Create(string title, string rootContent)
    {
        ValidateTitle(title);
        var mindMapId = MindMapId.New();
        var mindMap = new MindMap(mindMapId, title, null);
        var root = new Topic(TopicId.NewUnique(), rootContent, mindMap);
        mindMap.Root = root;
        return mindMap;
    }

    public static MindMap Create(string rootContent)
    {
        return Create(rootContent, rootContent);
    }

    public static MindMap CreateFromRoot(Topic root, string? title = null)
    {
        // For extracting a subtree, the root topic already has a mind map ID
        // We create a new mind map ID for the extracted map
        var mindMapId = MindMapId.New();
        var effectiveTitle = title ?? root.Content;
        ValidateTitle(effectiveTitle);
        return new MindMap(mindMapId, effectiveTitle, root);
    }

    /// <summary>
    /// Restores a mind map from persisted data, preserving the original identifiers.
    /// </summary>
    /// <param name="id">The original mind map identifier.</param>
    /// <param name="title">The persisted title.</param>
    /// <param name="root">The persisted root topic (already rebuilt with its original IDs).</param>
    public static MindMap Restore(MindMapId id, string title, Topic root)
        => Restore(id, title, root, null);

    /// <summary>
    /// Restores a mind map from persisted data, preserving the original identifiers,
    /// including the persisted cross-connections.
    /// </summary>
    public static MindMap Restore(MindMapId id, string title, Topic root, IEnumerable<Connection>? connections)
    {
        ArgumentNullException.ThrowIfNull(root);
        ValidateTitle(title);
        var mindMap = new MindMap(id, title, root);
        if (connections != null)
        {
            foreach (var connection in connections)
            {
                mindMap.RestoreConnection(connection);
            }
        }
        return mindMap;
    }

    /// <summary>
    /// Renames the mind map. The title must be non-empty and at most <see cref="MaxTitleLength"/> characters.
    /// </summary>
    public void Rename(string newTitle)
    {
        ValidateTitle(newTitle);
        Title = newTitle;
    }

    /// <summary>
    /// Finds a topic anywhere in the tree by its id, or null when not part of this map.
    /// </summary>
    public Topic? FindTopic(TopicId topicId)
    {
        if (Root.Id == topicId)
        {
            return Root;
        }
        return FindTopic(Root, topicId);
    }

    private static Topic? FindTopic(Topic topic, TopicId topicId)
    {
        foreach (var child in topic.Children)
        {
            if (child.Id == topicId)
            {
                return child;
            }
            var found = FindTopic(child, topicId);
            if (found != null)
            {
                return found;
            }
        }
        return null;
    }

    /// <summary>
    /// Adds a cross-connection between two topics of this map.
    /// Both endpoints must be part of the map, a topic cannot connect to itself,
    /// and a connection between the same pair already existing (in either direction) is rejected.
    /// </summary>
    public Connection AddConnection(TopicId fromTopicId, TopicId toTopicId)
    {
        ValidateConnectionEndpoints(fromTopicId, toTopicId);
        var connection = Connection.Create(fromTopicId, toTopicId);
        _connections.Add(connection);
        return connection;
    }

    /// <summary>
    /// Restores a connection with its original id (persistence / undo). Same validation as
    /// <see cref="AddConnection"/> except the id is preserved.
    /// </summary>
    public void RestoreConnection(Connection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ValidateConnectionEndpoints(connection.FromTopicId, connection.ToTopicId);
        if (_connections.Any(c => c.Id == connection.Id))
        {
            throw new InvalidOperationException($"A connection with id '{connection.Id}' already exists.");
        }
        _connections.Add(connection);
    }

    private void ValidateConnectionEndpoints(TopicId fromTopicId, TopicId toTopicId)
    {
        if (FindTopic(fromTopicId) == null)
        {
            throw new ArgumentException("The source topic is not part of this mind map.", nameof(fromTopicId));
        }
        if (FindTopic(toTopicId) == null)
        {
            throw new ArgumentException("The target topic is not part of this mind map.", nameof(toTopicId));
        }
        if (fromTopicId == toTopicId)
        {
            throw new ArgumentException("A topic cannot be connected to itself (self-loop).", nameof(toTopicId));
        }
        if (_connections.Any(c => c.Connects(fromTopicId, toTopicId)))
        {
            throw new InvalidOperationException("A connection between these two topics already exists.");
        }
    }

    /// <summary>
    /// Removes the connection with the given id. Returns false when no such connection exists.
    /// </summary>
    public bool RemoveConnection(ConnectionId connectionId)
    {
        var connection = _connections.FirstOrDefault(c => c.Id == connectionId);
        if (connection == null)
        {
            return false;
        }
        _connections.Remove(connection);
        return true;
    }

    /// <summary>
    /// Gets all connections touching the given topic or any of its descendants.
    /// </summary>
    public IReadOnlyList<Connection> ConnectionsInvolving(Topic topic)
    {
        var ids = new HashSet<TopicId> { topic.Id };
        foreach (var descendant in topic.GetDescendants())
        {
            ids.Add(descendant.Id);
        }
        return _connections.Where(c => ids.Any(c.Involves)).ToList().AsReadOnly();
    }

    /// <summary>
    /// Removes a topic with its whole subtree from the map, cascading away all connections
    /// that touch the topic or any of its descendants. The root cannot be removed.
    /// </summary>
    public void RemoveTopicSubtree(TopicId topicId)
    {
        var topic = FindTopic(topicId)
            ?? throw new ArgumentException("The topic is not part of this mind map.", nameof(topicId));
        if (topic == Root)
        {
            throw new InvalidOperationException("The root topic cannot be removed.");
        }
        foreach (var connection in ConnectionsInvolving(topic))
        {
            _connections.Remove(connection);
        }
        topic.Parent!.RemoveChild(topic);
    }

    private static void ValidateTitle(string? title)
    {
        ArgumentNullException.ThrowIfNull(title);
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Mind map title must not be empty or whitespace.", nameof(title));
        }
        if (title.Length > MaxTitleLength)
        {
            throw new ArgumentException($"Mind map title must not exceed {MaxTitleLength} characters.", nameof(title));
        }
    }
}
