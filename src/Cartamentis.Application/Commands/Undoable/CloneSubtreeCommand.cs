using Cartamentis.Application.Services;
using Cartamentis.Domain.Topics;

namespace Cartamentis.Application.Commands.Undoable;

/// <summary>
/// Clones a subtree under a parent. Undo removes the clone.
/// </summary>
public sealed class CloneSubtreeCommand : IUndoableCommand
{
    private readonly MindMapService _service;
    private readonly TopicId _topicId;
    private readonly TopicId _newParentId;
    private TopicId _cloneId;

    /// <summary>
    /// Initializes a new instance of the <see cref="CloneSubtreeCommand"/> class.
    /// </summary>
    /// <param name="service">The mind map service to operate on.</param>
    /// <param name="topicId">The topic whose subtree is cloned.</param>
    /// <param name="newParentId">The parent for the cloned subtree.</param>
    public CloneSubtreeCommand(MindMapService service, TopicId topicId, TopicId newParentId)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _topicId = topicId;
        _newParentId = newParentId;
    }

    /// <inheritdoc />
    public string Description => "Clone topic";

    /// <summary>
    /// Gets the id of the clone created by <see cref="Execute"/>, or null if not executed yet.
    /// </summary>
    public TopicId? CloneTopicId => _cloneId == default ? null : _cloneId;

    /// <inheritdoc />
    public void Execute() => _cloneId = _service.CloneSubtree(_topicId, _newParentId).Id;

    /// <inheritdoc />
    public void Undo() => _service.RemoveSubtree(_cloneId);
}
