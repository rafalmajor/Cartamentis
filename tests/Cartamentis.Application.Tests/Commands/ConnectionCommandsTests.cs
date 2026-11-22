using Cartamentis.Application.Commands.Undoable;
using Cartamentis.Application.Services;
using Cartamentis.Domain.Connections;
using Cartamentis.Domain.MindMaps;
using Cartamentis.Domain.Topics;

namespace Cartamentis.Application.Tests.Commands;

/// <summary>
/// Tests for the connection commands: Execute mutates the domain, Undo/Redo restore state,
/// and removing a topic cascades its connections (restored on undo).
/// </summary>
public sealed class ConnectionCommandsTests
{
    private static MindMapService CreateService(out Topic a, out Topic b)
    {
        var mindMap = MindMap.Create("Map", "Root");
        var service = new MindMapService(mindMap, new LayoutService());
        a = service.AddChild(mindMap.Root.Id, "A");
        b = service.AddChild(mindMap.Root.Id, "B");
        return service;
    }

    [Fact]
    public void AddConnectionCommand_Execute_Adds_Undo_Removes()
    {
        var service = CreateService(out var a, out var b);
        var command = new AddConnectionCommand(service, a.Id, b.Id);

        command.Execute();

        var connection = Assert.Single(service.CurrentMindMap.Connections);
        Assert.Equal(a.Id, connection.FromTopicId);
        Assert.Equal(b.Id, connection.ToTopicId);
        Assert.Equal(connection.Id, command.CreatedConnectionId);

        command.Undo();

        Assert.Empty(service.CurrentMindMap.Connections);
    }

    [Fact]
    public void AddConnectionCommand_Duplicate_Throws()
    {
        var service = CreateService(out var a, out var b);
        service.AddConnection(a.Id, b.Id);

        Assert.Throws<InvalidOperationException>(
            () => new AddConnectionCommand(service, b.Id, a.Id).Execute());
    }

    [Fact]
    public void RemoveConnectionCommand_Execute_Removes_Undo_RestoresWithSameId()
    {
        var service = CreateService(out var a, out var b);
        var connection = service.AddConnection(a.Id, b.Id);
        var command = new RemoveConnectionCommand(service, connection.Id);

        command.Execute();

        Assert.Empty(service.CurrentMindMap.Connections);

        command.Undo();

        var restored = Assert.Single(service.CurrentMindMap.Connections);
        Assert.Equal(connection.Id, restored.Id);
        Assert.Equal(a.Id, restored.FromTopicId);
        Assert.Equal(b.Id, restored.ToTopicId);
    }

    [Fact]
    public void RemoveConnectionCommand_UnknownId_ExecuteThrows()
    {
        var service = CreateService(out _, out _);

        Assert.Throws<ArgumentException>(
            () => new RemoveConnectionCommand(service, ConnectionId.New()).Execute());
    }

    [Fact]
    public void ConnectionCommands_ViaHistory_SupportUndoAndRedo()
    {
        var service = CreateService(out var a, out var b);

        service.History.Execute(new AddConnectionCommand(service, a.Id, b.Id));
        Assert.Single(service.CurrentMindMap.Connections);

        service.History.Undo();
        Assert.Empty(service.CurrentMindMap.Connections);

        service.History.Redo();
        Assert.Single(service.CurrentMindMap.Connections);
    }

    [Fact]
    public void RemoveTopicCommand_CascadesConnections_UndoRestoresThem()
    {
        var service = CreateService(out var a, out var b);
        var grandChild = service.AddChild(a.Id, "GrandChild");
        var connInSubtree = service.AddConnection(a.Id, b.Id);
        var connDeep = service.AddConnection(grandChild.Id, b.Id);
        var connOutside = service.AddConnection(service.CurrentMindMap.Root.Id, b.Id);
        var command = new RemoveTopicCommand(service, a.Id);

        command.Execute();

        var remaining = Assert.Single(service.CurrentMindMap.Connections);
        Assert.Equal(connOutside.Id, remaining.Id);

        command.Undo();

        Assert.Equal(3, service.CurrentMindMap.Connections.Count);
        Assert.Contains(service.CurrentMindMap.Connections, c => c.Id == connInSubtree.Id);
        Assert.Contains(service.CurrentMindMap.Connections, c => c.Id == connDeep.Id);
        Assert.Contains(service.CurrentMindMap.Connections, c => c.Id == connOutside.Id);
    }

    [Fact]
    public void RemoveSubtree_CascadesConnectionsImmediately()
    {
        var service = CreateService(out var a, out var b);
        service.AddConnection(a.Id, b.Id);

        service.RemoveSubtree(a.Id);

        Assert.Empty(service.CurrentMindMap.Connections);
        Assert.Null(service.FindTopic(a.Id));
    }

    [Fact]
    public void RemoveLeaf_CascadesConnectionsOnLeaf()
    {
        var service = CreateService(out var a, out var b);
        service.AddConnection(a.Id, b.Id);

        service.RemoveLeaf(a.Id);

        Assert.Empty(service.CurrentMindMap.Connections);
    }

    [Fact]
    public void FindConnection_ReturnsConnectionOrNull()
    {
        var service = CreateService(out var a, out var b);
        var connection = service.AddConnection(a.Id, b.Id);

        Assert.Same(connection, service.FindConnection(connection.Id));
        Assert.Null(service.FindConnection(ConnectionId.New()));
    }
}
