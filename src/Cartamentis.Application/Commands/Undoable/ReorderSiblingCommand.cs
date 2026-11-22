using Cartamentis.Application.Services;
using Cartamentis.Domain.Topics;

namespace Cartamentis.Application.Commands.Undoable;

/// <summary>
/// Reorders a topic among its siblings. Undo restores the original index.
/// </summary>
public sealed class ReorderSiblingCommand : IUndoableCommand
{
    private readonly MindMapService _service;
    private readonly TopicId _topicId;
    private readonly int _newIndex;
    private int _oldIndex;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReorderSiblingCommand"/> class.
    /// </summary>
    /// <param name="service">The mind map service to operate on.</param>
    /// <param name="topicId">The topic to reorder.</param>
    /// <param name="newIndex">The new index among the parent's children.</param>
    public ReorderSiblingCommand(MindMapService service, TopicId topicId, int newIndex)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _topicId = topicId;
        _newIndex = newIndex;
    }

    /// <inheritdoc />
    public string Description => "Reorder topic";

    /// <inheritdoc />
    public void Execute()
    {
        var topic = _service.FindTopic(_topicId)
            ?? throw new ArgumentException("Topic not found.", nameof(_topicId));
        var parent = topic.Parent
            ?? throw new InvalidOperationException("Cannot reorder the root topic.");

        _oldIndex = parent.IndexOfChild(topic);

        _service.ReorderSibling(_topicId, _newIndex);
    }

    /// <inheritdoc />
    public void Undo() => _service.ReorderSibling(_topicId, _oldIndex);
}
