using Cartamentis.Application.Services;
using Cartamentis.Domain.Topics;

namespace Cartamentis.Application.Commands.Undoable;

/// <summary>
/// Promotes a topic one level toward the root. Undo moves it back to the original
/// parent at the original index.
/// </summary>
public sealed class PromoteTopicCommand : IUndoableCommand
{
    private readonly MindMapService _service;
    private readonly TopicId _topicId;
    private TopicId _oldParentId;
    private int _oldIndex;

    /// <summary>
    /// Initializes a new instance of the <see cref="PromoteTopicCommand"/> class.
    /// </summary>
    /// <param name="service">The mind map service to operate on.</param>
    /// <param name="topicId">The topic to promote.</param>
    public PromoteTopicCommand(MindMapService service, TopicId topicId)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _topicId = topicId;
    }

    /// <inheritdoc />
    public string Description => "Promote topic";

    /// <inheritdoc />
    public void Execute()
    {
        var topic = _service.FindTopic(_topicId)
            ?? throw new ArgumentException("Topic not found.", nameof(_topicId));
        var oldParent = topic.Parent
            ?? throw new InvalidOperationException("Cannot promote the root topic.");

        _oldParentId = oldParent.Id;
        _oldIndex = oldParent.IndexOfChild(topic);

        _service.Promote(_topicId);
    }

    /// <inheritdoc />
    public void Undo()
    {
        _service.MoveSubtree(_topicId, _oldParentId);
        _service.ReorderSibling(_topicId, _oldIndex);
    }
}
