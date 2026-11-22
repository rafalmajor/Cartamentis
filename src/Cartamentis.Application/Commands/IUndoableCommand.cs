namespace Cartamentis.Application.Commands;

/// <summary>
/// Represents a command that can be executed and undone.
/// </summary>
public interface IUndoableCommand : IApplicationCommand
{
    /// <summary>
    /// Gets a short human-readable description of the command (used for undo/redo tooltips).
    /// </summary>
    string Description { get; }

    /// <summary>
    /// Executes the command, mutating the domain.
    /// </summary>
    void Execute();

    /// <summary>
    /// Reverts the effect of <see cref="Execute"/>, restoring the previous domain state.
    /// </summary>
    void Undo();
}
