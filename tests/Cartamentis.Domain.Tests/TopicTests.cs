using Cartamentis.Domain.MindMaps;
using Cartamentis.Domain.Topics;

namespace Cartamentis.Domain.Tests;

public class TopicTests
{
    [Fact]
    public void ClonePreservingIds_ClonesStructureWithSameIds()
    {
        var mindMap = MindMap.Create("Root");
        var child = Topic.CreateChild("Child", mindMap.Id, mindMap.Root);
        var grandChild = Topic.CreateChild("GrandChild", mindMap.Id, child);

        var clone = mindMap.Root.ClonePreservingIds();

        Assert.Equal(mindMap.Root.Id, clone.Id);
        Assert.Equal("Root", clone.Content);
        var clonedChild = Assert.Single(clone.Children);
        Assert.Equal(child.Id, clonedChild.Id);
        Assert.Equal("Child", clonedChild.Content);
        var clonedGrandChild = Assert.Single(clonedChild.Children);
        Assert.Equal(grandChild.Id, clonedGrandChild.Id);
    }

    [Fact]
    public void ClonePreservingIds_CloneIsIndependentInstance()
    {
        var mindMap = MindMap.Create("Root");
        var child = Topic.CreateChild("Child", mindMap.Id, mindMap.Root);

        var clone = mindMap.Root.ClonePreservingIds();

        Assert.NotSame(mindMap.Root, clone);
        Assert.NotSame(child, clone.Children.First());
        clone.Rename("Changed");
        Assert.Equal("Root", mindMap.Root.Content);
    }

    [Fact]
    public void ClonePreservingIds_ClonedSubtreeCanBeReinsertedWithSameIds()
    {
        var mindMap = MindMap.Create("Root");
        var child = Topic.CreateChild("Child", mindMap.Id, mindMap.Root);
        Topic.CreateChild("GrandChild", mindMap.Id, child);
        var other = Topic.CreateChild("Other", mindMap.Id, mindMap.Root);

        var snapshot = child.ClonePreservingIds();
        mindMap.Root.RemoveChild(child);

        mindMap.Root.InsertChild(1, snapshot);

        var children = mindMap.Root.Children.ToList();
        Assert.Equal(2, children.Count);
        Assert.Equal(other.Id, children[0].Id);
        Assert.Equal(child.Id, children[1].Id);
        Assert.Single(children[1].Children);
    }
}
