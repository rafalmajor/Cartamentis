using Cartamentis.Application.Commands;

namespace Cartamentis.Application.Services;

/// <summary>
/// Maintains undo/redo stacks of <see cref="IUndoableCommand"/> and tracks the dirty state
/// of the edited mind map (dirty = there are unsaved changes).
/// </summary>
public sealed class CommandHistory
{
    /// <summary>
    /// The default maximum number of commands kept on the undo stack.
    /// </summary>
    public const int DefaultMaxCapacity = 100;

    private readonly List<IUndoableCommand> _undoStack = new();
    private readonly List<IUndoableCommand> _redoStack = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="CommandHistory"/> class.
    /// </summary>
    /// <param name="maxCapacity">The maximum number of commands kept on the undo stack.</param>
    public CommandHistory(int maxCapacity = DefaultMaxCapacity)
    {
        if (maxCapacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxCapacity), "Capacity must be positive.");
        }

        MaxCapacity = maxCapacity;
    }

    /// <summary>
    /// Gets the maximum number of commands kept on the undo stack.
    /// </summary>
    public int MaxCapacity { get; }

    /// <summary>
    /// Gets a value indicating whether there is a command that can be undone.
    /// </summary>
    public bool CanUndo => _undoStack.Count > 0;

    /// <summary>
    /// Gets a value indicating whether there is a command that can be redone.
    /// </summary>
    public bool CanRedo => _redoStack.Count > 0;

    /// <summary>
    /// Gets a value indicating whether the mind map has unsaved changes.
    /// Set by Execute/Undo/Redo, cleared by <see cref="MarkSaved"/> and <see cref="Clear"/>.
    /// </summary>
    public bool IsDirty { get; private set; }

    /// <summary>
    /// Gets the description of the command that would be undone next, or null.
    /// </summary>
    public string? LastUndoDescription => _undoStack.Count > 0 ? _undoStack[^1].Description : null;

    /// <summary>
    /// Gets the description of the command that would be redone next, or null.
    /// </summary>
    public string? LastRedoDescription => _redoStack.Count > 0 ? _redoStack[^1].Description : null;

    /// <summary>
    /// Raised whenever the history changes (execute/undo/redo/save/clear).
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>
    /// Executes the command, pushes it onto the undo stack and clears the redo stack.
    /// </summary>
    /// <param name="command">The command to execute.</param>
    public void Execute(IUndoableCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        command.Execute();
        _undoStack.Add(command);
        if (_undoStack.Count > MaxCapacity)
        {
            _undoStack.RemoveAt(0);
        }

        _redoStack.Clear();
        IsDirty = true;
        OnChanged();
    }

    /// <summary>
    /// Undoes the most recent command and moves it to the redo stack. No-op when nothing to undo.
    /// </summary>
    public void Undo()
    {
        if (!CanUndo)
        {
            return;
        }

        var command = _undoStack[^1];
        _undoStack.RemoveAt(_undoStack.Count - 1);
        command.Undo();
        _redoStack.Add(command);
        IsDirty = true;
        OnChanged();
    }

    /// <summary>
    /// Redoes the most recently undone command. No-op when nothing to redo.
    /// </summary>
    public void Redo()
    {
        if (!CanRedo)
        {
            return;
        }

        var command = _redoStack[^1];
        _redoStack.RemoveAt(_redoStack.Count - 1);
        command.Execute();
        _undoStack.Add(command);
        IsDirty = true;
        OnChanged();
    }

    /// <summary>
    /// Marks the current state as saved (clears the dirty flag).
    /// </summary>
    public void MarkSaved()
    {
        IsDirty = false;
        OnChanged();
    }

    /// <summary>
    /// Clears both stacks and the dirty flag (e.g. when a different map is loaded).
    /// </summary>
    public void Clear()
    {
        _undoStack.Clear();
        _redoStack.Clear();
        IsDirty = false;
        OnChanged();
    }

    private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
