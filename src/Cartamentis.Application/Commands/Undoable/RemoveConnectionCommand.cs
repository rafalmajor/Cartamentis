using Cartamentis.Application.Services;
using Cartamentis.Domain.Connections;

namespace Cartamentis.Application.Commands.Undoable;

/// <summary>
/// Removes a cross-connection. Undo restores the snapshotted connection with its original id.
/// </summary>
public sealed class RemoveConnectionCommand : IUndoableCommand
{
    private readonly MindMapService _service;
    private readonly ConnectionId _connectionId;
    private Connection? _snapshot;

    /// <summary>
    /// Initializes a new instance of the <see cref="RemoveConnectionCommand"/> class.
    /// </summary>
    /// <param name="service">The mind map service to operate on.</param>
    /// <param name="connectionId">The connection to remove.</param>
    public RemoveConnectionCommand(MindMapService service, ConnectionId connectionId)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _connectionId = connectionId;
    }

    /// <inheritdoc />
    public string Description => "Remove connection";

    /// <inheritdoc />
    public void Execute()
    {
        _snapshot = _service.FindConnection(_connectionId)
            ?? throw new ArgumentException("Connection not found.", nameof(_connectionId));
        _service.RemoveConnection(_connectionId);
    }

    /// <inheritdoc />
    public void Undo()
    {
        if (_snapshot == null)
            throw new InvalidOperationException("Execute must be called before Undo.");
        _service.RestoreConnection(_snapshot);
    }
}
