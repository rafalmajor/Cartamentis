using Cartamentis.Application.Services;
using Cartamentis.Domain.Connections;
using Cartamentis.Domain.Topics;

namespace Cartamentis.Application.Commands.Undoable;

/// <summary>
/// Adds a cross-connection between two topics. Undo removes it again.
/// </summary>
public sealed class AddConnectionCommand : IUndoableCommand
{
    private readonly MindMapService _service;
    private readonly TopicId _fromTopicId;
    private readonly TopicId _toTopicId;
    private ConnectionId _createdId;

    /// <summary>
    /// Initializes a new instance of the <see cref="AddConnectionCommand"/> class.
    /// </summary>
    /// <param name="service">The mind map service to operate on.</param>
    /// <param name="fromTopicId">The source topic.</param>
    /// <param name="toTopicId">The target topic.</param>
    public AddConnectionCommand(MindMapService service, TopicId fromTopicId, TopicId toTopicId)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _fromTopicId = fromTopicId;
        _toTopicId = toTopicId;
    }

    /// <inheritdoc />
    public string Description => "Add connection";

    /// <summary>
    /// Gets the id of the connection created by <see cref="Execute"/>, or null if not executed yet.
    /// </summary>
    public ConnectionId? CreatedConnectionId => _createdId == default ? null : _createdId;

    /// <inheritdoc />
    public void Execute()
    {
        _createdId = _service.AddConnection(_fromTopicId, _toTopicId).Id;
    }

    /// <inheritdoc />
    public void Undo() => _service.RemoveConnection(_createdId);
}
