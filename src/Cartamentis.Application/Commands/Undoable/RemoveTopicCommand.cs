using Cartamentis.Application.Services;
using Cartamentis.Domain.Connections;
using Cartamentis.Domain.Topics;

namespace Cartamentis.Application.Commands.Undoable;

/// <summary>
/// Removes a topic and its whole subtree. Undo re-inserts a snapshot of the subtree
/// (same ids) at the original index and restores the connections that were cascaded away.
/// </summary>
public sealed class RemoveTopicCommand : IUndoableCommand
{
    private readonly MindMapService _service;
    private readonly TopicId _topicId;
    private TopicId _parentId;
    private int _index;
    private Topic? _snapshot;
    private List<Connection> _cascadedConnections = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="RemoveTopicCommand"/> class.
    /// </summary>
    /// <param name="service">The mind map service to operate on.</param>
    /// <param name="topicId">The topic to remove.</param>
    public RemoveTopicCommand(MindMapService service, TopicId topicId)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _topicId = topicId;
    }

    /// <inheritdoc />
    public string Description => "Remove topic";

    /// <inheritdoc />
    public void Execute()
    {
        var topic = _service.FindTopic(_topicId)
            ?? throw new ArgumentException("Topic not found.", nameof(_topicId));
        var parent = topic.Parent
            ?? throw new InvalidOperationException("Cannot remove the root topic.");

        _parentId = parent.Id;
        _index = parent.IndexOfChild(topic);
        _snapshot = topic.ClonePreservingIds();
        _cascadedConnections = _service.CurrentMindMap.ConnectionsInvolving(topic).ToList();

        _service.RemoveSubtree(_topicId);
    }

    /// <inheritdoc />
    public void Undo()
    {
        var parent = _service.FindTopic(_parentId)
            ?? throw new InvalidOperationException("The original parent topic no longer exists.");
        parent.InsertChild(_index, _snapshot!);
        // Restore the connections that were cascaded away with the subtree,
        // now that all endpoint topics exist again.
        foreach (var connection in _cascadedConnections)
        {
            _service.RestoreConnection(connection);
        }
    }
}
