using Cartamentis.Application.Commands;
using Cartamentis.Application.Services;

namespace Cartamentis.Application.Tests.Services;

/// <summary>
/// Tests for <see cref="CommandHistory"/>: undo/redo stacks, dirty flag and capacity.
/// </summary>
public sealed class CommandHistoryTests
{
    private sealed class FakeCommand : IUndoableCommand
    {
        public string Description { get; init; } = "Fake";
        public int ExecuteCount { get; private set; }
        public int UndoCount { get; private set; }

        public void Execute() => ExecuteCount++;
        public void Undo() => UndoCount++;
    }

    [Fact]
    public void NewHistory_CannotUndoOrRedo_AndIsNotDirty()
    {
        var history = new CommandHistory();

        Assert.False(history.CanUndo);
        Assert.False(history.CanRedo);
        Assert.False(history.IsDirty);
        Assert.Null(history.LastUndoDescription);
        Assert.Null(history.LastRedoDescription);
    }

    [Fact]
    public void Execute_ExecutesCommand_SetsDirty_RaisesChanged()
    {
        var history = new CommandHistory();
        var command = new FakeCommand { Description = "Add topic" };
        var changedCount = 0;
        history.Changed += (_, _) => changedCount++;

        history.Execute(command);

        Assert.Equal(1, command.ExecuteCount);
        Assert.True(history.CanUndo);
        Assert.False(history.CanRedo);
        Assert.True(history.IsDirty);
        Assert.Equal("Add topic", history.LastUndoDescription);
        Assert.Equal(1, changedCount);
    }

    [Fact]
    public void Execute_ClearsRedoStack()
    {
        var history = new CommandHistory();
        history.Execute(new FakeCommand());
        history.Undo();
        Assert.True(history.CanRedo);

        history.Execute(new FakeCommand());

        Assert.False(history.CanRedo);
    }

    [Fact]
    public void Undo_CallsCommandUndo_MovesToRedoStack_RaisesChanged()
    {
        var history = new CommandHistory();
        var command = new FakeCommand();
        history.Execute(command);
        var changedCount = 0;
        history.Changed += (_, _) => changedCount++;

        history.Undo();

        Assert.Equal(1, command.UndoCount);
        Assert.False(history.CanUndo);
        Assert.True(history.CanRedo);
        Assert.True(history.IsDirty);
        Assert.Equal(1, changedCount);
    }

    [Fact]
    public void Undo_WhenEmpty_DoesNothing()
    {
        var history = new CommandHistory();
        var changedCount = 0;
        history.Changed += (_, _) => changedCount++;

        history.Undo();

        Assert.False(history.CanUndo);
        Assert.False(history.CanRedo);
        Assert.Equal(0, changedCount);
    }

    [Fact]
    public void Redo_ReexecutesCommand_MovesBackToUndoStack()
    {
        var history = new CommandHistory();
        var command = new FakeCommand();
        history.Execute(command);
        history.Undo();

        history.Redo();

        Assert.Equal(2, command.ExecuteCount);
        Assert.Equal(1, command.UndoCount);
        Assert.True(history.CanUndo);
        Assert.False(history.CanRedo);
        Assert.True(history.IsDirty);
    }

    [Fact]
    public void Redo_WhenEmpty_DoesNothing()
    {
        var history = new CommandHistory();

        history.Redo();

        Assert.False(history.CanUndo);
        Assert.False(history.CanRedo);
    }

    [Fact]
    public void MarkSaved_ClearsDirty_AndRaisesChanged()
    {
        var history = new CommandHistory();
        history.Execute(new FakeCommand());
        var changedCount = 0;
        history.Changed += (_, _) => changedCount++;

        history.MarkSaved();

        Assert.False(history.IsDirty);
        Assert.Equal(1, changedCount);
    }

    [Fact]
    public void Undo_DoesNotClearDirty()
    {
        var history = new CommandHistory();
        history.Execute(new FakeCommand());
        history.MarkSaved();

        history.Undo();

        Assert.True(history.IsDirty);
    }

    [Fact]
    public void Clear_EmptiesBothStacks_AndClearsDirty()
    {
        var history = new CommandHistory();
        history.Execute(new FakeCommand());
        history.Undo();

        history.Clear();

        Assert.False(history.CanUndo);
        Assert.False(history.CanRedo);
        Assert.False(history.IsDirty);
    }

    [Fact]
    public void Execute_WhenAtCapacity_TrimsOldestCommand()
    {
        var history = new CommandHistory(maxCapacity: 3);
        var commands = Enumerable.Range(1, 5).Select(i => new FakeCommand { Description = $"Cmd {i}" }).ToList();

        foreach (var command in commands)
        {
            history.Execute(command);
        }

        Assert.Equal("Cmd 5", history.LastUndoDescription);
        history.Undo();
        history.Undo();
        Assert.Equal("Cmd 3", history.LastUndoDescription);
        history.Undo();
        Assert.False(history.CanUndo);
    }

    [Fact]
    public void Constructor_WithNonPositiveCapacity_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CommandHistory(0));
    }
}
