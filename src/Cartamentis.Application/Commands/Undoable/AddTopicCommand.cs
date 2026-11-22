using Cartamentis.Application.Services;
using Cartamentis.Domain.Topics;

namespace Cartamentis.Application.Commands.Undoable;

/// <summary>
/// Adds a new topic as a child of (or sibling next to) an anchor topic. Undo removes it.
/// </summary>
public sealed class AddTopicCommand : IUndoableCommand
{
    private readonly MindMapService _service;
    private readonly TopicId _anchorId;
    private readonly string _content;
    private readonly bool _asSibling;
    private TopicId _createdId;

    /// <summary>
    /// Initializes a new instance of the <see cref="AddTopicCommand"/> class.
    /// </summary>
    /// <param name="service">The mind map service to operate on.</param>
    /// <param name="anchorId">The parent topic (child) or sibling topic (sibling).</param>
    /// <param name="content">The content of the new topic.</param>
    /// <param name="asSibling">True to add as a sibling of the anchor; false to add as its child.</param>
    public AddTopicCommand(MindMapService service, TopicId anchorId, string content, bool asSibling)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _anchorId = anchorId;
        _content = content ?? throw new ArgumentNullException(nameof(content));
        _asSibling = asSibling;
    }

    /// <inheritdoc />
    public string Description => _asSibling ? "Add sibling topic" : "Add child topic";

    /// <summary>
    /// Gets the id of the topic created by <see cref="Execute"/>, or null if not executed yet.
    /// </summary>
    public TopicId? CreatedTopicId => _createdId == default ? null : _createdId;

    /// <inheritdoc />
    public void Execute()
    {
        var created = _asSibling
            ? _service.AddSibling(_anchorId, _content)
            : _service.AddChild(_anchorId, _content);
        _createdId = created.Id;
    }

    /// <inheritdoc />
    public void Undo() => _service.RemoveSubtree(_createdId);
}
