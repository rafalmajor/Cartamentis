using Cartamentis.Domain.Connections;
using Cartamentis.Domain.MindMaps;
using Cartamentis.Domain.Topics;
using Xunit;

namespace Cartamentis.Domain.Tests.Connections;

public sealed class MindMapConnectionTests
{
    private static (MindMap Map, Topic A, Topic B, Topic C) CreateMapWithThreeTopics()
    {
        var map = MindMap.Create("Map");
        var a = Topic.CreateChild("A", map.Id, map.Root);
        var b = Topic.CreateChild("B", map.Id, map.Root);
        var c = Topic.CreateChild("C", map.Id, a);
        return (map, a, b, c);
    }

    [Fact]
    public void AddConnection_ValidTopics_AddsConnection()
    {
        var (map, a, b, _) = CreateMapWithThreeTopics();

        var connection = map.AddConnection(a.Id, b.Id);

        Assert.Single(map.Connections);
        Assert.Equal(a.Id, connection.FromTopicId);
        Assert.Equal(b.Id, connection.ToTopicId);
        Assert.Same(connection, map.Connections[0]);
    }

    [Fact]
    public void AddConnection_SelfLoop_Throws()
    {
        var (map, a, _, _) = CreateMapWithThreeTopics();

        Assert.Throws<ArgumentException>(() => map.AddConnection(a.Id, a.Id));
    }

    [Fact]
    public void AddConnection_TopicNotInMap_Throws()
    {
        var (map, a, _, _) = CreateMapWithThreeTopics();
        var foreign = TopicId.NewUnique();

        Assert.Throws<ArgumentException>(() => map.AddConnection(a.Id, foreign));
        Assert.Throws<ArgumentException>(() => map.AddConnection(foreign, a.Id));
        Assert.Empty(map.Connections);
    }

    [Fact]
    public void AddConnection_Duplicate_Throws()
    {
        var (map, a, b, _) = CreateMapWithThreeTopics();
        map.AddConnection(a.Id, b.Id);

        Assert.Throws<InvalidOperationException>(() => map.AddConnection(a.Id, b.Id));
    }

    [Fact]
    public void AddConnection_DuplicateReversed_Throws()
    {
        var (map, a, b, _) = CreateMapWithThreeTopics();
        map.AddConnection(a.Id, b.Id);

        Assert.Throws<InvalidOperationException>(() => map.AddConnection(b.Id, a.Id));
    }

    [Fact]
    public void AddConnection_DeepDescendant_Succeeds()
    {
        var (map, a, b, c) = CreateMapWithThreeTopics();

        var connection = map.AddConnection(map.Root.Id, c.Id);

        Assert.Equal(map.Root.Id, connection.FromTopicId);
        Assert.Equal(c.Id, connection.ToTopicId);
    }

    [Fact]
    public void RemoveConnection_Existing_RemovesAndReturnsTrue()
    {
        var (map, a, b, _) = CreateMapWithThreeTopics();
        var connection = map.AddConnection(a.Id, b.Id);

        var removed = map.RemoveConnection(connection.Id);

        Assert.True(removed);
        Assert.Empty(map.Connections);
    }

    [Fact]
    public void RemoveConnection_UnknownId_ReturnsFalse()
    {
        var (map, _, _, _) = CreateMapWithThreeTopics();

        Assert.False(map.RemoveConnection(ConnectionId.New()));
    }

    [Fact]
    public void RestoreConnection_PreservesId()
    {
        var (map, a, b, _) = CreateMapWithThreeTopics();
        var id = ConnectionId.New();
        var connection = Connection.Restore(id, a.Id, b.Id);

        map.RestoreConnection(connection);

        Assert.Same(connection, map.Connections[0]);
        Assert.Equal(id, map.Connections[0].Id);
    }

    [Fact]
    public void RestoreConnection_Invalid_Throws()
    {
        var (map, a, _, _) = CreateMapWithThreeTopics();

        Assert.Throws<ArgumentException>(() => map.RestoreConnection(Connection.Restore(ConnectionId.New(), a.Id, a.Id)));
        Assert.Throws<ArgumentException>(() => map.RestoreConnection(Connection.Restore(ConnectionId.New(), a.Id, TopicId.NewUnique())));

        var dup = Connection.Restore(ConnectionId.New(), a.Id, map.Root.Id);
        map.RestoreConnection(dup);
        Assert.Throws<InvalidOperationException>(() => map.RestoreConnection(dup));
    }

    [Fact]
    public void RemoveTopicSubtree_CascadesConnectionsOfSubtree()
    {
        var (map, a, b, c) = CreateMapWithThreeTopics();
        map.AddConnection(a.Id, b.Id);   // touches subtree of a
        map.AddConnection(c.Id, map.Root.Id); // touches descendant c
        map.AddConnection(map.Root.Id, b.Id); // does not touch a's subtree

        map.RemoveTopicSubtree(a.Id);

        Assert.Single(map.Connections);
        Assert.Equal(map.Root.Id, map.Connections[0].FromTopicId);
        Assert.Equal(b.Id, map.Connections[0].ToTopicId);
    }

    [Fact]
    public void RemoveTopicSubtree_Root_Throws()
    {
        var (map, _, _, _) = CreateMapWithThreeTopics();

        Assert.Throws<InvalidOperationException>(() => map.RemoveTopicSubtree(map.Root.Id));
    }

    [Fact]
    public void RemoveTopicSubtree_UnknownTopic_Throws()
    {
        var (map, _, _, _) = CreateMapWithThreeTopics();

        Assert.Throws<ArgumentException>(() => map.RemoveTopicSubtree(TopicId.NewUnique()));
    }

    [Fact]
    public void ConnectionsInvolving_IncludesDescendants()
    {
        var (map, a, b, c) = CreateMapWithThreeTopics();
        map.AddConnection(a.Id, b.Id);
        map.AddConnection(c.Id, b.Id);
        map.AddConnection(map.Root.Id, b.Id);

        var involving = map.ConnectionsInvolving(a);

        Assert.Equal(2, involving.Count);
    }

    [Fact]
    public void Restore_WithConnections_PreservesThem()
    {
        var (map, a, b, _) = CreateMapWithThreeTopics();
        var connection = map.AddConnection(a.Id, b.Id);
        var restoredRoot = map.Root.ClonePreservingIds();

        var restored = MindMap.Restore(map.Id, map.Title, restoredRoot, new[] { connection });

        Assert.Single(restored.Connections);
        Assert.Equal(connection.Id, restored.Connections[0].Id);
    }

    [Fact]
    public void Restore_WithoutConnections_HasEmptyConnections()
    {
        var map = MindMap.Create("Map");

        var restored = MindMap.Restore(map.Id, map.Title, map.Root.ClonePreservingIds());

        Assert.Empty(restored.Connections);
    }

    [Fact]
    public void FindTopic_FindsDeepTopicAndReturnsNullForForeign()
    {
        var (map, a, _, c) = CreateMapWithThreeTopics();

        Assert.Same(c, map.FindTopic(c.Id));
        Assert.Same(a, map.FindTopic(a.Id));
        Assert.Null(map.FindTopic(TopicId.NewUnique()));
    }
}
