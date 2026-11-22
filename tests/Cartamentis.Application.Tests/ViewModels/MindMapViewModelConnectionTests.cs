using Cartamentis.Application.Commands.Undoable;
using Cartamentis.Application.Services;
using Cartamentis.Application.ViewModels;
using Cartamentis.Domain.MindMaps;
using Cartamentis.Domain.Topics;
using Xunit;

namespace Cartamentis.Application.Tests.ViewModels;

/// <summary>
/// Tests for the cross-connection support in <see cref="MindMapViewModel"/>:
/// ExtraConnections mirroring the domain, AddConnection, RemoveConnectionCommand, undo.
/// </summary>
public sealed class MindMapViewModelConnectionTests
{
    private static (MindMapViewModel Vm, Topic A, Topic B) CreateViewModelWithTwoTopics()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var layout = new LayoutService();
        var vm = new MindMapViewModel(mindMap, layout);
        var service = vm.MindMapService;
        // Add through the history so the view model tree is rebuilt (as the UI does).
        service.History.Execute(new AddTopicCommand(service, mindMap.Root.Id, "A", asSibling: false));
        service.History.Execute(new AddTopicCommand(service, mindMap.Root.Id, "B", asSibling: false));
        var a = service.CurrentMindMap.Root.Children.ElementAt(0);
        var b = service.CurrentMindMap.Root.Children.ElementAt(1);
        return (vm, a, b);
    }

    private static TopicViewModel FindVm(MindMapViewModel vm, Topic topic)
        => vm.AllTopics.Single(t => t.Id == topic.Id.Value);

    [Fact]
    public void ExtraConnections_InitiallyEmpty()
    {
        var (vm, _, _) = CreateViewModelWithTwoTopics();

        Assert.Empty(vm.ExtraConnections);
    }

    [Fact]
    public void AddConnection_UpdatesExtraConnections()
    {
        var (vm, a, b) = CreateViewModelWithTwoTopics();

        vm.AddConnection(FindVm(vm, a), FindVm(vm, b));

        var extra = Assert.Single(vm.ExtraConnections);
        Assert.Equal(a.Id.Value, extra.From.Id);
        Assert.Equal(b.Id.Value, extra.To.Id);
        Assert.Single(vm.MindMapService.CurrentMindMap.Connections);
    }

    [Fact]
    public void AddConnection_SameTopic_IsIgnored()
    {
        var (vm, a, _) = CreateViewModelWithTwoTopics();
        var vmA = FindVm(vm, a);

        vm.AddConnection(vmA, vmA);

        Assert.Empty(vm.ExtraConnections);
        Assert.Empty(vm.MindMapService.CurrentMindMap.Connections);
    }

    [Fact]
    public void AddConnection_Duplicate_IsIgnored()
    {
        var (vm, a, b) = CreateViewModelWithTwoTopics();
        vm.AddConnection(FindVm(vm, a), FindVm(vm, b));

        vm.AddConnection(FindVm(vm, b), FindVm(vm, a)); // reversed duplicate

        Assert.Single(vm.ExtraConnections);
    }

    [Fact]
    public void CanConnect_ReflectsDomainState()
    {
        var (vm, a, b) = CreateViewModelWithTwoTopics();
        var vmA = FindVm(vm, a);
        var vmB = FindVm(vm, b);
        vm.DraggedTopic = vmA;

        Assert.True(vm.CanConnect(vmB));
        Assert.False(vm.CanConnect(vmA));

        vm.AddConnection(vmA, vmB);
        vm.DraggedTopic = vmA;

        Assert.False(vm.CanConnect(vmB));
    }

    [Fact]
    public void RemoveConnectionCommand_RemovesConnection_AndUndoRestoresIt()
    {
        var (vm, a, b) = CreateViewModelWithTwoTopics();
        vm.AddConnection(FindVm(vm, a), FindVm(vm, b));
        var extra = vm.ExtraConnections[0];

        vm.RemoveConnectionCommand.Execute(extra);

        Assert.Empty(vm.ExtraConnections);
        Assert.Empty(vm.MindMapService.CurrentMindMap.Connections);

        vm.UndoCommand.Execute(null);

        var restored = Assert.Single(vm.ExtraConnections);
        Assert.Equal(extra.Id, restored.Id);
    }

    [Fact]
    public void ExtraConnections_RestoredFromPersistedDomain()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var service = new MindMapService(mindMap, new LayoutService());
        var a = service.AddChild(mindMap.Root.Id, "A");
        var b = service.AddChild(mindMap.Root.Id, "B");
        var connection = mindMap.AddConnection(a.Id, b.Id);

        var vm = new MindMapViewModel(mindMap, new LayoutService());

        var extra = Assert.Single(vm.ExtraConnections);
        Assert.Equal(connection.Id.Value, extra.Id);
    }
}
