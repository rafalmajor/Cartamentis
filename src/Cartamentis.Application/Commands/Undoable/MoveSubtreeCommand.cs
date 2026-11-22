using Cartamentis.Application.Services;
using Cartamentis.Domain.Topics;

namespace Cartamentis.Application.Commands.Undoable;

/// <summary>
/// Moves a subtree to a new parent. Undo moves it back to the original parent
/// at the original index.
/// </summary>
public sealed class MoveSubtreeCommand : IUndoableCommand
{
    private readonly MindMapService _service;
    private readonly TopicId _topicId;
    private readonly TopicId _newParentId;
    private TopicId _oldParentId;
    private int _oldIndex;

    /// <summary>
    /// Initializes a new instance of the <see cref="MoveSubtreeCommand"/> class.
    /// </summary>
    /// <param name="service">The mind map service to operate on.</param>
    /// <param name="topicId">The topic to move.</param>
    /// <param name="newParentId">The new parent topic.</param>
    public MoveSubtreeCommand(MindMapService service, TopicId topicId, TopicId newParentId)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _topicId = topicId;
        _newParentId = newParentId;
    }

    /// <inheritdoc />
    public string Description => "Move topic";

    /// <inheritdoc />
    public void Execute()
    {
        var topic = _service.FindTopic(_topicId)
            ?? throw new ArgumentException("Topic not found.", nameof(_topicId));
        var oldParent = topic.Parent
            ?? throw new InvalidOperationException("Cannot move the root topic.");

        _oldParentId = oldParent.Id;
        _oldIndex = oldParent.IndexOfChild(topic);

        _service.MoveSubtree(_topicId, _newParentId);
    }

    /// <inheritdoc />
    public void Undo()
    {
        _service.MoveSubtree(_topicId, _oldParentId);
        _service.ReorderSibling(_topicId, _oldIndex);
    }
}
