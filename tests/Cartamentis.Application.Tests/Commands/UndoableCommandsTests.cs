using Cartamentis.Application.Commands;
using Cartamentis.Application.Commands.Undoable;
using Cartamentis.Application.Services;
using Cartamentis.Domain.MindMaps;
using Cartamentis.Domain.Topics;

namespace Cartamentis.Application.Tests.Commands;

/// <summary>
/// Tests for the undoable commands: Execute mutates the domain, Undo restores the previous state.
/// </summary>
public sealed class UndoableCommandsTests
{
    private static MindMapService CreateService()
    {
        var mindMap = MindMap.Create("Map", "Root");
        return new MindMapService(mindMap, new LayoutService());
    }

    private static Topic AddChild(MindMapService service, TopicId parentId, string content)
        => service.AddChild(parentId, content);

    [Fact]
    public void AddTopicCommand_Execute_AddsChild_Undo_RemovesIt()
    {
        var service = CreateService();
        var root = service.CurrentMindMap.Root;
        var command = new AddTopicCommand(service, root.Id, "Child", asSibling: false);

        command.Execute();
        var added = Assert.Single(root.Children);
        Assert.Equal("Child", added.Content);

        command.Undo();
        Assert.Empty(root.Children);
    }

    [Fact]
    public void AddTopicCommand_AsSibling_AddsNextToSibling_Undo_RemovesIt()
    {
        var service = CreateService();
        var root = service.CurrentMindMap.Root;
        var first = AddChild(service, root.Id, "First");
        var command = new AddTopicCommand(service, first.Id, "Second", asSibling: true);

        command.Execute();

        Assert.Equal(2, root.Children.Count());
        Assert.Equal("Second", root.Children.Last().Content);

        command.Undo();
        var remaining = Assert.Single(root.Children);
        Assert.Equal("First", remaining.Content);
    }

    [Fact]
    public void RemoveTopicCommand_Undo_RestoresSubtreeWithSameIdsAtSameIndex()
    {
        var service = CreateService();
        var root = service.CurrentMindMap.Root;
        var before = AddChild(service, root.Id, "Before");
        var victim = AddChild(service, root.Id, "Victim");
        var grandChild = AddChild(service, victim.Id, "GrandChild");
        var after = AddChild(service, root.Id, "After");
        var command = new RemoveTopicCommand(service, victim.Id);

        command.Execute();

        Assert.Equal(2, root.Children.Count());

        command.Undo();

        var children = root.Children.ToList();
        Assert.Equal(3, children.Count);
        Assert.Equal(before.Id, children[0].Id);
        Assert.Equal(victim.Id, children[1].Id);
        Assert.Equal(after.Id, children[2].Id);
        var restoredGrandChild = Assert.Single(children[1].Children);
        Assert.Equal(grandChild.Id, restoredGrandChild.Id);
        Assert.Equal("GrandChild", restoredGrandChild.Content);
    }

    [Fact]
    public void RenameTopicCommand_Undo_RestoresOriginalContent()
    {
        var service = CreateService();
        var root = service.CurrentMindMap.Root;
        var topic = AddChild(service, root.Id, "Old");
        var command = new RenameTopicCommand(service, topic.Id, "New");

        command.Execute();
        Assert.Equal("New", topic.Content);

        command.Undo();
        Assert.Equal("Old", topic.Content);
    }

    [Fact]
    public void RenameMindMapCommand_Undo_RestoresOriginalTitle()
    {
        var service = CreateService();
        var command = new RenameMindMapCommand(service, "New Title");

        command.Execute();
        Assert.Equal("New Title", service.CurrentMindMap.Title);

        command.Undo();
        Assert.Equal("Map", service.CurrentMindMap.Title);
    }

    [Fact]
    public void MoveSubtreeCommand_Undo_RestoresOriginalParentAndIndex()
    {
        var service = CreateService();
        var root = service.CurrentMindMap.Root;
        var target = AddChild(service, root.Id, "Target");
        var sourceChild = AddChild(service, target.Id, "SourceChild");
        var newParent = AddChild(service, root.Id, "NewParent");
        var other = AddChild(service, newParent.Id, "Other");
        var command = new MoveSubtreeCommand(service, target.Id, newParent.Id);

        command.Execute();

        Assert.Equal(newParent.Id, target.Parent!.Id);
        Assert.Equal(2, newParent.Children.Count());

        command.Undo();

        Assert.Equal(root.Id, target.Parent!.Id);
        var rootChildren = root.Children.ToList();
        Assert.Equal(target.Id, rootChildren[0].Id);
        Assert.Equal(newParent.Id, rootChildren[1].Id);
        Assert.Equal(sourceChild.Id, Assert.Single(target.Children).Id);
        Assert.Equal(other.Id, Assert.Single(newParent.Children).Id);
    }

    [Fact]
    public void PromoteTopicCommand_Undo_RestoresOriginalParentAndIndex()
    {
        var service = CreateService();
        var root = service.CurrentMindMap.Root;
        var middle = AddChild(service, root.Id, "Middle");
        var leaf = AddChild(service, middle.Id, "Leaf");
        var command = new PromoteTopicCommand(service, leaf.Id);

        command.Execute();

        Assert.Equal(root.Id, leaf.Parent!.Id);

        command.Undo();

        Assert.Equal(middle.Id, leaf.Parent!.Id);
        Assert.Equal(leaf.Id, Assert.Single(middle.Children).Id);
    }

    [Fact]
    public void DemoteTopicCommand_Undo_RestoresOriginalParentAndIndex()
    {
        var service = CreateService();
        var root = service.CurrentMindMap.Root;
        var first = AddChild(service, root.Id, "First");
        var second = AddChild(service, root.Id, "Second");
        var command = new DemoteTopicCommand(service, second.Id);

        command.Execute();

        Assert.Equal(first.Id, second.Parent!.Id);

        command.Undo();

        Assert.Equal(root.Id, second.Parent!.Id);
        var children = root.Children.ToList();
        Assert.Equal(first.Id, children[0].Id);
        Assert.Equal(second.Id, children[1].Id);
        Assert.Empty(first.Children);
    }

    [Fact]
    public void CloneSubtreeCommand_Undo_RemovesClone_OriginalUntouched()
    {
        var service = CreateService();
        var root = service.CurrentMindMap.Root;
        var source = AddChild(service, root.Id, "Source");
        AddChild(service, source.Id, "SourceChild");
        var command = new CloneSubtreeCommand(service, source.Id, root.Id);

        command.Execute();

        Assert.Equal(2, root.Children.Count());
        var clone = root.Children.Last();
        Assert.NotEqual(source.Id, clone.Id);
        Assert.Single(clone.Children);

        command.Undo();

        var remaining = Assert.Single(root.Children);
        Assert.Equal(source.Id, remaining.Id);
        Assert.Single(remaining.Children);
    }

    [Fact]
    public void ReorderSiblingCommand_Undo_RestoresOriginalOrder()
    {
        var service = CreateService();
        var root = service.CurrentMindMap.Root;
        var a = AddChild(service, root.Id, "A");
        var b = AddChild(service, root.Id, "B");
        var c = AddChild(service, root.Id, "C");
        var command = new ReorderSiblingCommand(service, c.Id, 0);

        command.Execute();

        Assert.Equal(c.Id, root.Children.First().Id);

        command.Undo();

        var ids = root.Children.Select(t => t.Id).ToList();
        Assert.Equal(new[] { a.Id, b.Id, c.Id }, ids);
    }

    [Fact]
    public void Commands_ExposeNonEmptyDescription()
    {
        var service = CreateService();
        var root = service.CurrentMindMap.Root;
        var topic = AddChild(service, root.Id, "T");

        IUndoableCommand[] commands =
        {
            new AddTopicCommand(service, root.Id, "X", asSibling: false),
            new RemoveTopicCommand(service, topic.Id),
            new RenameTopicCommand(service, topic.Id, "Y"),
            new RenameMindMapCommand(service, "Z"),
            new CloneSubtreeCommand(service, topic.Id, root.Id),
            new ReorderSiblingCommand(service, topic.Id, 0),
        };

        foreach (var command in commands)
        {
            Assert.False(string.IsNullOrWhiteSpace(command.Description));
        }
    }
}
