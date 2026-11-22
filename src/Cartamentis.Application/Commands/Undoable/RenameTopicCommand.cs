using Cartamentis.Application.Services;
using Cartamentis.Domain.Topics;

namespace Cartamentis.Application.Commands.Undoable;

/// <summary>
/// Renames a topic. Undo restores the previous content.
/// </summary>
public sealed class RenameTopicCommand : IUndoableCommand
{
    private readonly MindMapService _service;
    private readonly TopicId _topicId;
    private readonly string _newContent;
    private string _oldContent = string.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="RenameTopicCommand"/> class.
    /// </summary>
    /// <param name="service">The mind map service to operate on.</param>
    /// <param name="topicId">The topic to rename.</param>
    /// <param name="newContent">The new content.</param>
    public RenameTopicCommand(MindMapService service, TopicId topicId, string newContent)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _topicId = topicId;
        _newContent = newContent ?? throw new ArgumentNullException(nameof(newContent));
    }

    /// <inheritdoc />
    public string Description => "Rename topic";

    /// <inheritdoc />
    public void Execute()
    {
        var topic = _service.FindTopic(_topicId)
            ?? throw new ArgumentException("Topic not found.", nameof(_topicId));
        _oldContent = topic.Content;
        topic.Rename(_newContent);
    }

    /// <inheritdoc />
    public void Undo()
    {
        var topic = _service.FindTopic(_topicId)
            ?? throw new InvalidOperationException("The topic no longer exists.");
        topic.Rename(_oldContent);
    }
}
