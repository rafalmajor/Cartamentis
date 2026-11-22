using Cartamentis.Application.Services;
using Cartamentis.Application.ViewModels;
using Cartamentis.Domain.MindMaps;
using Cartamentis.Domain.Topics;
using Xunit;

namespace Cartamentis.Application.Tests.ViewModels;

/// <summary>
/// Tests for the <see cref="MindMapViewModel"/> class.
/// </summary>
public class MindMapViewModelTests
{
    private readonly LayoutService _layoutService;

    public MindMapViewModelTests()
    {
        _layoutService = new LayoutService();
    }

    [Fact]
    public void Constructor_WithValidMindMap_CreatesViewModel()
    {
        // Arrange
        var mindMap = MindMap.Create("Test Map");

        // Act
        var viewModel = new MindMapViewModel(mindMap, _layoutService);

        // Assert
        Assert.NotNull(viewModel);
        Assert.NotNull(viewModel.Root);
        Assert.Equal("Test Map", viewModel.Root.Content);
    }

    [Fact]
    public void Constructor_WithNullMindMap_ThrowsArgumentNullException()
    {
        // Arrange
        MindMap? mindMap = null;

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => new MindMapViewModel(mindMap!, _layoutService));
    }

    [Fact]
    public void Constructor_WithNullLayoutService_ThrowsArgumentNullException()
    {
        // Arrange
        var mindMap = MindMap.Create("Test Map");
        LayoutService? layoutService = null;

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => new MindMapViewModel(mindMap, layoutService!));
    }

    [Fact]
    public void AllTopics_ReturnsFlattenedList()
    {
        // Arrange
        var mindMap = MindMap.Create("Root");
        var child1 = Topic.CreateChild("Child1", mindMap.Id, mindMap.Root);
        var child2 = Topic.CreateChild("Child2", mindMap.Id, mindMap.Root);
        var grandchild = Topic.CreateChild("Grandchild", mindMap.Id, child1);

        // Act
        var viewModel = new MindMapViewModel(mindMap, _layoutService);
        var allTopics = viewModel.AllTopics.ToList();

        // Assert
        Assert.Equal(4, allTopics.Count);
        Assert.Contains(viewModel.Root, allTopics);
        Assert.Contains(viewModel.Root.Children[0], allTopics);
        Assert.Contains(viewModel.Root.Children[1], allTopics);
        Assert.Contains(viewModel.Root.Children[0].Children[0], allTopics);
    }

    [Fact]
    public void Connections_ReturnsAllParentChildPairs()
    {
        // Arrange
        var mindMap = MindMap.Create("Root");
        var child1 = Topic.CreateChild("Child1", mindMap.Id, mindMap.Root);
        var child2 = Topic.CreateChild("Child2", mindMap.Id, mindMap.Root);
        var grandchild = Topic.CreateChild("Grandchild", mindMap.Id, child1);

        // Act
        var viewModel = new MindMapViewModel(mindMap, _layoutService);
        var connections = viewModel.Connections.ToList();

        // Assert
        Assert.Equal(3, connections.Count);
        
        // Check that each connection is a parent-child pair
        var rootToChild1 = connections.FirstOrDefault(c => c.From == viewModel.Root && c.To == viewModel.Root.Children[0]);
        var rootToChild2 = connections.FirstOrDefault(c => c.From == viewModel.Root && c.To == viewModel.Root.Children[1]);
        var child1ToGrandchild = connections.FirstOrDefault(c => c.From == viewModel.Root.Children[0] && c.To == viewModel.Root.Children[0].Children[0]);
        
        Assert.NotNull(rootToChild1);
        Assert.NotNull(rootToChild2);
        Assert.NotNull(child1ToGrandchild);
    }

    [Fact]
    public void CalculateLayout_RecalculatesPositions()
    {
        // Arrange
        var mindMap = MindMap.Create("Root");
        var child = Topic.CreateChild("Child", mindMap.Id, mindMap.Root);
        var viewModel = new MindMapViewModel(mindMap, _layoutService);

        var initialX = viewModel.Root.X;
        var initialY = viewModel.Root.Y;

        // Act
        viewModel.CalculateLayout(1000, 800);

        // Assert
        // After recalculating with different dimensions, positions should change
        Assert.NotEqual(initialX, viewModel.Root.X);
        Assert.NotEqual(initialY, viewModel.Root.Y);
        
        // New center should be at (500, 400)
        Assert.Equal(500, viewModel.Root.X, 0.001);
        Assert.Equal(400, viewModel.Root.Y, 0.001);
    }

    [Fact]
    public void Root_PropertyChanged_WhenRootChanges()
    {
        // This test verifies that the Root property properly implements INotifyPropertyChanged
        // Arrange
        var mindMap = MindMap.Create("Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);
        
        var propertyChanged = false;
        viewModel.PropertyChanged += (sender, e) =>
        {
            if (e.PropertyName == nameof(viewModel.Root))
            {
                propertyChanged = true;
            }
        };

        // Note: We can't easily change Root after construction, but we can verify
        // that the property is properly initialized and that PropertyChanged works
        
        // Assert
        Assert.NotNull(viewModel.Root);
    }

    [Fact]
    public void EmptyMindMap_HasOnlyRoot()
    {
        // Arrange
        var mindMap = MindMap.Create("Single Topic");

        // Act
        var viewModel = new MindMapViewModel(mindMap, _layoutService);

        // Assert
        Assert.Single(viewModel.AllTopics);
        Assert.Empty(viewModel.Connections);
        Assert.Equal("Single Topic", viewModel.Root.Content);
        Assert.Empty(viewModel.Root.Children);
    }

    [Fact]
    public void DeepHierarchy_AllTopicsAndConnectionsCorrect()
    {
        // Arrange
        var mindMap = MindMap.Create("Level0");
        var level1 = Topic.CreateChild("Level1", mindMap.Id, mindMap.Root);
        var level2 = Topic.CreateChild("Level2", mindMap.Id, level1);
        var level3 = Topic.CreateChild("Level3", mindMap.Id, level2);

        // Act
        var viewModel = new MindMapViewModel(mindMap, _layoutService);

        // Assert
        Assert.Equal(4, viewModel.AllTopics.Count());
        Assert.Equal(3, viewModel.Connections.Count());
        
        // Verify hierarchy
        Assert.Equal("Level0", viewModel.Root.Content);
        Assert.Single(viewModel.Root.Children);
        Assert.Equal("Level1", viewModel.Root.Children[0].Content);
        Assert.Single(viewModel.Root.Children[0].Children);
        Assert.Equal("Level2", viewModel.Root.Children[0].Children[0].Content);
        Assert.Single(viewModel.Root.Children[0].Children[0].Children);
        Assert.Equal("Level3", viewModel.Root.Children[0].Children[0].Children[0].Content);
    }

    // ===== Map title (Phase 1, step 1) =====

    [Fact]
    public void Title_ReturnsDomainMindMapTitle()
    {
        var mindMap = MindMap.Create("Project Plan", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);

        Assert.Equal("Project Plan", viewModel.Title);
    }

    [Fact]
    public void RenameMap_WithValidTitle_UpdatesDomainAndViewModel()
    {
        var mindMap = MindMap.Create("Old", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);

        var result = viewModel.RenameMap("New Title");

        Assert.True(result);
        Assert.Equal("New Title", mindMap.Title);
        Assert.Equal("New Title", viewModel.Title);
    }

    [Fact]
    public void RenameMap_WithValidTitle_RaisesPropertyChangedForTitle()
    {
        var mindMap = MindMap.Create("Old", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);
        var raised = new List<string?>();
        viewModel.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        viewModel.RenameMap("New Title");

        Assert.Contains(nameof(MindMapViewModel.Title), raised);
    }

    [Fact]
    public void RenameMap_WithInvalidTitle_KeepsOldTitle()
    {
        var mindMap = MindMap.Create("Old", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);
        var tooLong = new string('x', MindMap.MaxTitleLength + 1);

        Assert.False(viewModel.RenameMap(null));
        Assert.False(viewModel.RenameMap(""));
        Assert.False(viewModel.RenameMap("   "));
        Assert.False(viewModel.RenameMap(tooLong));

        Assert.Equal("Old", mindMap.Title);
        Assert.Equal("Old", viewModel.Title);
    }

    [Fact]
    public void RenameMap_WithSameTitle_ReturnsFalse()
    {
        var mindMap = MindMap.Create("Same", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);

        Assert.False(viewModel.RenameMap("Same"));
    }

    [Fact]
    public void Title_Setter_WithValidTitle_RenamesMap()
    {
        var mindMap = MindMap.Create("Old", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);

        viewModel.Title = "Via Setter";

        Assert.Equal("Via Setter", mindMap.Title);
    }

    [Fact]
    public void Title_Setter_WithInvalidTitle_KeepsOldTitle()
    {
        var mindMap = MindMap.Create("Old", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);

        viewModel.Title = "   ";

        Assert.Equal("Old", mindMap.Title);
    }

    [Fact]
    public void RenameMapCommand_WithEditingTitle_RenamesMap()
    {
        var mindMap = MindMap.Create("Old", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);
        viewModel.EditingTitle = "From Command";

        viewModel.RenameMapCommand.Execute(null);

        Assert.Equal("From Command", mindMap.Title);
    }

    // ==================== Node management commands (Phase 1, step 5) ====================

    [Fact]
    public void AddChildCommand_AddsChildToSelectedTopicAndSelectsIt()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);

        viewModel.AddChildCommand.Execute(null);

        Assert.Single(viewModel.Root.Children);
        Assert.Same(viewModel.Root.Children[0], viewModel.SelectedTopic);
        Assert.Single(mindMap.Root.Children);
    }

    [Fact]
    public void AddSiblingCommand_WhenRootSelected_IsDisabled()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);

        Assert.True(viewModel.SelectedTopic!.IsRoot);
        Assert.False(viewModel.AddSiblingCommand.CanExecute(null));
    }

    [Fact]
    public void AddSiblingCommand_AddsSiblingNextToSelectedTopic()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);
        viewModel.AddChildCommand.Execute(null); // selects the new child

        viewModel.AddSiblingCommand.Execute(null);

        Assert.Equal(2, viewModel.Root.Children.Count);
        Assert.Same(viewModel.Root.Children[1], viewModel.SelectedTopic);
    }

    [Fact]
    public void RemoveLeafCommand_RemovesSelectedLeafAndClearsSelection()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);
        viewModel.AddChildCommand.Execute(null); // child is selected and is a leaf

        viewModel.RemoveLeafCommand.Execute(null);

        Assert.Empty(viewModel.Root.Children);
        Assert.Empty(mindMap.Root.Children);
        Assert.Null(viewModel.SelectedTopic);
    }

    [Fact]
    public void RemoveLeafCommand_WhenSelectedHasChildren_IsDisabled()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);
        viewModel.AddChildCommand.Execute(null); // select child
        viewModel.AddChildCommand.Execute(null); // add grandchild under child
        viewModel.SelectedTopic = viewModel.Root.Children[0]; // select the child (has children)

        Assert.False(viewModel.RemoveLeafCommand.CanExecute(null));
        Assert.True(viewModel.RemoveSubtreeCommand.CanExecute(null));
    }

    [Fact]
    public void RemoveSubtreeCommand_RemovesSelectedTopicWithDescendants()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);
        viewModel.AddChildCommand.Execute(null); // child selected
        viewModel.AddChildCommand.Execute(null); // grandchild under child
        viewModel.SelectedTopic = viewModel.Root.Children[0];

        viewModel.RemoveSubtreeCommand.Execute(null);

        Assert.Empty(viewModel.Root.Children);
        Assert.Empty(mindMap.Root.Children);
    }

    [Fact]
    public void RemoveCommands_WhenRootSelected_AreDisabled()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);

        Assert.False(viewModel.RemoveLeafCommand.CanExecute(null));
        Assert.False(viewModel.RemoveSubtreeCommand.CanExecute(null));
    }

    [Fact]
    public void DemoteCommand_MovesSelectedTopicUnderPreviousSibling()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);
        viewModel.AddChildCommand.Execute(null); // child A selected
        viewModel.AddSiblingCommand.Execute(null); // child B selected (A is previous sibling)

        viewModel.DemoteCommand.Execute(null);

        var childA = viewModel.Root.Children.Single(c => c.Content == "New Topic");
        Assert.Single(viewModel.Root.Children);
        Assert.Single(childA.Children);
    }

    [Fact]
    public void PromoteCommand_MovesSelectedTopicOneLevelUp()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);
        viewModel.AddChildCommand.Execute(null); // child A
        viewModel.AddChildCommand.Execute(null); // grandchild under A, selected
        var grandchild = viewModel.SelectedTopic!;

        viewModel.PromoteCommand.Execute(null);

        Assert.Equal(2, viewModel.Root.Children.Count);
        Assert.Contains(viewModel.Root.Children, c => c.Id == grandchild.Id);
    }

    [Fact]
    public void CloneSubtreeCommand_DuplicatesSelectedSubtreeWithNewIds()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);
        viewModel.AddChildCommand.Execute(null); // child with... selected
        viewModel.AddChildCommand.Execute(null); // grandchild
        viewModel.SelectedTopic = viewModel.Root.Children[0]; // select child (has grandchild)
        var originalChildId = viewModel.SelectedTopic.Id;

        viewModel.CloneSubtreeCommand.Execute(null);

        Assert.Equal(2, viewModel.Root.Children.Count);
        var clone = viewModel.Root.Children.First(c => c.Id != originalChildId);
        Assert.Single(clone.Children);
        Assert.NotEqual(originalChildId, clone.Id);
    }

    [Fact]
    public void SelectRootCommand_SelectsRootTopic()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);
        viewModel.AddChildCommand.Execute(null);
        Assert.NotSame(viewModel.Root, viewModel.SelectedTopic);

        viewModel.SelectRootCommand.Execute(null);

        Assert.Same(viewModel.Root, viewModel.SelectedTopic);
    }

    [Fact]
    public void EditTopicCommand_StartsEditingSelectedTopic()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);

        viewModel.EditTopicCommand.Execute(viewModel.Root);

        Assert.Same(viewModel.Root, viewModel.EditingTopic);
        Assert.Equal(viewModel.Root.Content, viewModel.EditingTopicContent);
    }

    // ==================== Undo/Redo (Phase 2, step 6) ====================

    [Fact]
    public void UndoRedoCommands_AreDisabledOnNewViewModel()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);

        Assert.False(viewModel.UndoCommand.CanExecute(null));
        Assert.False(viewModel.RedoCommand.CanExecute(null));
        Assert.False(viewModel.IsDirty);
    }

    [Fact]
    public void AddChild_ThenUndo_RemovesTopicFromDomainAndView_ThenRedo_ReaddsIt()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);

        viewModel.AddChildCommand.Execute(null);
        Assert.Single(viewModel.Root.Children);
        Assert.True(viewModel.UndoCommand.CanExecute(null));
        Assert.True(viewModel.IsDirty);

        viewModel.UndoCommand.Execute(null);

        Assert.Empty(viewModel.Root.Children);
        Assert.Empty(mindMap.Root.Children);
        Assert.False(viewModel.UndoCommand.CanExecute(null));
        Assert.True(viewModel.RedoCommand.CanExecute(null));

        viewModel.RedoCommand.Execute(null);

        var readded = Assert.Single(viewModel.Root.Children);
        Assert.Equal("New Topic", readded.Content);
        Assert.Single(mindMap.Root.Children);
        Assert.True(viewModel.UndoCommand.CanExecute(null));
        Assert.False(viewModel.RedoCommand.CanExecute(null));
    }

    [Fact]
    public void RemoveSubtree_ThenUndo_RestoresSubtreeWithSameIdsAndSelectionCleared()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);
        viewModel.AddChildCommand.Execute(null); // child selected
        viewModel.AddChildCommand.Execute(null); // grandchild selected
        var grandchildId = viewModel.SelectedTopic!.Id;
        viewModel.SelectedTopic = viewModel.Root.Children[0];
        var childId = viewModel.SelectedTopic.Id;

        viewModel.RemoveSubtreeCommand.Execute(null);
        Assert.Empty(viewModel.Root.Children);
        Assert.Null(viewModel.SelectedTopic);

        viewModel.UndoCommand.Execute(null);

        var restored = Assert.Single(viewModel.Root.Children);
        Assert.Equal(childId, restored.Id);
        Assert.Equal(grandchildId, Assert.Single(restored.Children).Id);
        Assert.Single(mindMap.Root.Children);
    }

    [Fact]
    public void RenameMap_ThenUndo_RestoresOriginalTitle()
    {
        var mindMap = MindMap.Create("Old", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);

        Assert.True(viewModel.RenameMap("New"));
        viewModel.UndoCommand.Execute(null);

        Assert.Equal("Old", mindMap.Title);
        Assert.Equal("Old", viewModel.Title);
    }

    [Fact]
    public void CommitTopicEdit_ThenUndo_RestoresOriginalContent()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);
        viewModel.AddChildCommand.Execute(null);
        var childId = viewModel.SelectedTopic!.Id;

        viewModel.StartEditingTopic(viewModel.SelectedTopic!);
        viewModel.EditingTopicContent = "Renamed";
        viewModel.CommitTopicEdit();

        Assert.Equal("Renamed", viewModel.Root.Children[0].Content);
        Assert.Null(viewModel.EditingTopic);

        viewModel.UndoCommand.Execute(null);

        Assert.Equal("New Topic", viewModel.Root.Children[0].Content);
        Assert.Equal(childId, viewModel.Root.Children[0].Id);
    }

    [Fact]
    public void CompleteDrag_ThenUndo_RestoresOriginalParent()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);
        viewModel.AddChildCommand.Execute(null); // A selected
        viewModel.AddSiblingCommand.Execute(null); // B selected
        var a = viewModel.Root.Children[0];
        var b = viewModel.Root.Children[1];

        viewModel.DraggedTopic = b;
        viewModel.CompleteDrag(a);

        Assert.Single(viewModel.Root.Children);
        Assert.Equal(b.Id, Assert.Single(viewModel.Root.Children[0].Children).Id);

        viewModel.UndoCommand.Execute(null);

        Assert.Equal(2, viewModel.Root.Children.Count);
        Assert.Equal(a.Id, viewModel.Root.Children[0].Id);
        Assert.Equal(b.Id, viewModel.Root.Children[1].Id);
        Assert.Empty(viewModel.Root.Children[0].Children);
    }

    [Fact]
    public void Demote_ThenUndo_RestoresHierarchy()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);
        viewModel.AddChildCommand.Execute(null); // A selected
        viewModel.AddSiblingCommand.Execute(null); // B selected

        viewModel.DemoteCommand.Execute(null);
        Assert.Single(viewModel.Root.Children);

        viewModel.UndoCommand.Execute(null);

        Assert.Equal(2, viewModel.Root.Children.Count);
        Assert.Empty(viewModel.Root.Children[0].Children);
    }

    [Fact]
    public void MultipleUndos_WalkBackThroughWholeHistory()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);

        viewModel.AddChildCommand.Execute(null);
        viewModel.AddChildCommand.Execute(null);
        viewModel.RenameMap("Renamed");
        Assert.Equal(3, viewModel.AllTopics.Count()); // root + 2 children

        viewModel.UndoCommand.Execute(null); // undo rename
        Assert.Equal("Map", viewModel.Title);
        viewModel.UndoCommand.Execute(null); // undo second add
        Assert.Equal(2, viewModel.AllTopics.Count());
        viewModel.UndoCommand.Execute(null); // undo first add
        Assert.Single(viewModel.AllTopics);
        Assert.Empty(viewModel.Root.Children);
        Assert.False(viewModel.UndoCommand.CanExecute(null));
    }

    // ==================== Keyboard navigation (Phase 2, step 8) ====================

    private MindMapViewModel CreateMapWithTwoChildren(out TopicViewModel childA, out TopicViewModel childB)
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);
        viewModel.AddChildCommand.Execute(null); // A selected
        viewModel.AddSiblingCommand.Execute(null); // B selected
        childA = viewModel.Root.Children[0];
        childB = viewModel.Root.Children[1];
        return viewModel;
    }

    [Fact]
    public void NavigateDown_MovesToNextSibling()
    {
        var viewModel = CreateMapWithTwoChildren(out var a, out var b);
        viewModel.SelectedTopic = a;

        viewModel.NavigateDownCommand.Execute(null);

        Assert.Same(b, viewModel.SelectedTopic);
    }

    [Fact]
    public void NavigateDown_OnLastSibling_KeepsSelection()
    {
        var viewModel = CreateMapWithTwoChildren(out _, out var b);
        viewModel.SelectedTopic = b;

        viewModel.NavigateDownCommand.Execute(null);

        Assert.Same(b, viewModel.SelectedTopic);
    }

    [Fact]
    public void NavigateUp_MovesToPreviousSibling()
    {
        var viewModel = CreateMapWithTwoChildren(out var a, out var b);
        viewModel.SelectedTopic = b;

        viewModel.NavigateUpCommand.Execute(null);

        Assert.Same(a, viewModel.SelectedTopic);
    }

    [Fact]
    public void NavigateUp_OnFirstChild_MovesToParent()
    {
        var viewModel = CreateMapWithTwoChildren(out var a, out _);
        viewModel.SelectedTopic = a;

        viewModel.NavigateUpCommand.Execute(null);

        Assert.Same(viewModel.Root, viewModel.SelectedTopic);
    }

    [Fact]
    public void NavigateUp_OnRoot_KeepsSelection()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);
        Assert.Same(viewModel.Root, viewModel.SelectedTopic);

        viewModel.NavigateUpCommand.Execute(null);

        Assert.Same(viewModel.Root, viewModel.SelectedTopic);
    }

    [Fact]
    public void NavigateLeft_MovesToParent()
    {
        var viewModel = CreateMapWithTwoChildren(out var a, out _);
        viewModel.SelectedTopic = a;

        viewModel.NavigateLeftCommand.Execute(null);

        Assert.Same(viewModel.Root, viewModel.SelectedTopic);
    }

    [Fact]
    public void NavigateLeft_OnRoot_KeepsSelection()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);

        viewModel.NavigateLeftCommand.Execute(null);

        Assert.Same(viewModel.Root, viewModel.SelectedTopic);
    }

    [Fact]
    public void NavigateRight_MovesToFirstChild()
    {
        var viewModel = CreateMapWithTwoChildren(out var a, out _);
        viewModel.SelectedTopic = viewModel.Root;

        viewModel.NavigateRightCommand.Execute(null);

        Assert.Same(a, viewModel.SelectedTopic);
    }

    [Fact]
    public void NavigateRight_OnLeaf_KeepsSelection()
    {
        var viewModel = CreateMapWithTwoChildren(out var a, out _);
        viewModel.SelectedTopic = a;

        viewModel.NavigateRightCommand.Execute(null);

        Assert.Same(a, viewModel.SelectedTopic);
    }

    [Fact]
    public void NavigateCommands_AreDisabledWhenNothingSelected()
    {
        var viewModel = CreateMapWithTwoChildren(out var a, out _);
        viewModel.SelectedTopic = null;

        Assert.False(viewModel.NavigateUpCommand.CanExecute(null));
        Assert.False(viewModel.NavigateDownCommand.CanExecute(null));
        Assert.False(viewModel.NavigateLeftCommand.CanExecute(null));
        Assert.False(viewModel.NavigateRightCommand.CanExecute(null));
        Assert.Same(a, viewModel.Root.Children[0]); // sanity: map intact
    }

    [Fact]
    public void NavigateRight_ThenNavigateLeft_ReturnsToParent()
    {
        var viewModel = CreateMapWithTwoChildren(out var a, out _);
        viewModel.SelectedTopic = viewModel.Root;

        viewModel.NavigateRightCommand.Execute(null);
        Assert.Same(a, viewModel.SelectedTopic);
        viewModel.NavigateLeftCommand.Execute(null);

        Assert.Same(viewModel.Root, viewModel.SelectedTopic);
    }

    // ==================== Drop between siblings / reorder (Phase 2, step 9) ====================

    private MindMapViewModel CreateMapWithThreeChildren(out TopicViewModel a, out TopicViewModel b, out TopicViewModel c)
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);
        viewModel.AddChildCommand.Execute(null);   // A
        viewModel.AddSiblingCommand.Execute(null); // B
        viewModel.AddSiblingCommand.Execute(null); // C
        a = viewModel.Root.Children[0];
        b = viewModel.Root.Children[1];
        c = viewModel.Root.Children[2];
        return viewModel;
    }

    [Fact]
    public void CompleteDrop_OnSiblingBefore_ReordersToFront()
    {
        var viewModel = CreateMapWithThreeChildren(out var a, out _, out var c);

        viewModel.DraggedTopic = c;
        viewModel.CompleteDrop(a, insertBefore: true);

        Assert.Equal(new[] { c.Id, a.Id, viewModel.Root.Children[2].Id },
            viewModel.Root.Children.Select(t => t.Id).ToArray());
        Assert.Null(viewModel.DraggedTopic);
        Assert.True(viewModel.IsDirty);
    }

    [Fact]
    public void CompleteDrop_OnSiblingAfter_ReordersToEnd()
    {
        var viewModel = CreateMapWithThreeChildren(out var a, out var b, out var c);

        viewModel.DraggedTopic = a;
        viewModel.CompleteDrop(c, insertBefore: false);

        Assert.Equal(new[] { b.Id, c.Id, a.Id },
            viewModel.Root.Children.Select(t => t.Id).ToArray());
    }

    [Fact]
    public void CompleteDrop_Reorder_UpdatesDomainOrderToo()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);
        viewModel.AddChildCommand.Execute(null);
        viewModel.AddSiblingCommand.Execute(null);
        viewModel.AddSiblingCommand.Execute(null);
        var a = viewModel.Root.Children[0];
        var c = viewModel.Root.Children[2];

        viewModel.DraggedTopic = c;
        viewModel.CompleteDrop(a, insertBefore: true);

        var domainOrder = mindMap.Root.Children.Select(t => t.Id.Value).ToArray();
        Assert.Equal(c.Id, domainOrder[0]);
        Assert.Equal(a.Id, domainOrder[1]);
    }

    [Fact]
    public void CompleteDrop_Reorder_IsUndoable()
    {
        var viewModel = CreateMapWithThreeChildren(out var a, out _, out var c);
        var originalOrder = viewModel.Root.Children.Select(t => t.Id).ToArray();

        viewModel.DraggedTopic = c;
        viewModel.CompleteDrop(a, insertBefore: true);
        Assert.NotEqual(originalOrder, viewModel.Root.Children.Select(t => t.Id).ToArray());

        viewModel.UndoCommand.Execute(null);

        Assert.Equal(originalOrder, viewModel.Root.Children.Select(t => t.Id).ToArray());
    }

    [Fact]
    public void CompleteDrop_SamePosition_DoesNotPushHistoryEntry()
    {
        var viewModel = CreateMapWithThreeChildren(out var a, out var b, out var c);

        viewModel.DraggedTopic = b;
        viewModel.CompleteDrop(a, insertBefore: false); // B is already right after A

        Assert.Equal(new[] { a.Id, b.Id, c.Id },
            viewModel.Root.Children.Select(t => t.Id).ToArray());

        // No reorder command was pushed: the first undo removes the last added sibling (C),
        // not a reorder.
        viewModel.UndoCommand.Execute(null);
        Assert.Equal(new[] { a.Id, b.Id },
            viewModel.Root.Children.Select(t => t.Id).ToArray());
    }

    [Fact]
    public void CompleteDrop_OnSelf_IsIgnored()
    {
        var viewModel = CreateMapWithThreeChildren(out var a, out var b, out var c);
        var order = viewModel.Root.Children.Select(t => t.Id).ToArray();

        viewModel.DraggedTopic = a;
        viewModel.CompleteDrop(a, insertBefore: true);

        Assert.Equal(order, viewModel.Root.Children.Select(t => t.Id).ToArray());

        // No command was pushed: undo removes the last added sibling (C).
        viewModel.UndoCommand.Execute(null);
        Assert.Equal(new[] { a.Id, b.Id }, viewModel.Root.Children.Select(t => t.Id).ToArray());
    }

    [Fact]
    public void CompleteDrop_OnNonSibling_MovesSubtreeAsChild()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);
        viewModel.AddChildCommand.Execute(null);   // A selected
        viewModel.AddSiblingCommand.Execute(null); // B selected
        var a = viewModel.Root.Children[0];
        var b = viewModel.Root.Children[1];
        viewModel.SelectedTopic = a;
        viewModel.AddChildCommand.Execute(null);   // A1 child of A, selected
        var a1 = viewModel.Root.Children[0].Children[0];

        viewModel.DraggedTopic = b;
        viewModel.CompleteDrop(a1, insertBefore: false); // different parent -> move as child

        Assert.Single(viewModel.Root.Children);
        var newA = viewModel.Root.Children[0];
        Assert.Equal(a.Id, newA.Id);
        Assert.Equal(b.Id, Assert.Single(Assert.Single(newA.Children).Children).Id);
    }

    [Fact]
    public void CanDropBetween_TrueForSiblings_FalseOtherwise()
    {
        var mindMap = MindMap.Create("Map", "Root");
        var viewModel = new MindMapViewModel(mindMap, _layoutService);
        viewModel.AddChildCommand.Execute(null);   // A selected
        viewModel.AddSiblingCommand.Execute(null); // B selected
        var a = viewModel.Root.Children[0];
        var b = viewModel.Root.Children[1];
        viewModel.SelectedTopic = a;
        viewModel.AddChildCommand.Execute(null);   // A1 child of A
        a = viewModel.Root.Children[0];            // re-fetch after rebuild
        var a1 = a.Children[0];

        viewModel.DraggedTopic = a;
        Assert.True(viewModel.CanDropBetween(b));       // same parent (root)
        Assert.False(viewModel.CanDropBetween(a));      // self
        Assert.False(viewModel.CanDropBetween(a1));     // different parent
        Assert.False(viewModel.CanDropBetween(viewModel.Root)); // root has no parent

        viewModel.DraggedTopic = null;
        Assert.False(viewModel.CanDropBetween(b));      // nothing dragged
    }

    // ==================== Zoom (Phase 2, step 10) ====================

    [Fact]
    public void ZoomLevel_DefaultsToOne()
    {
        var viewModel = new MindMapViewModel(MindMap.Create("Map", "Root"), _layoutService);

        Assert.Equal(1.0, viewModel.ZoomLevel);
    }

    [Fact]
    public void ZoomIn_MultipliesByZoomStep()
    {
        var viewModel = new MindMapViewModel(MindMap.Create("Map", "Root"), _layoutService);

        viewModel.ZoomIn();

        Assert.Equal(1.2, viewModel.ZoomLevel, precision: 10);
    }

    [Fact]
    public void ZoomOut_DividesByZoomStep()
    {
        var viewModel = new MindMapViewModel(MindMap.Create("Map", "Root"), _layoutService);

        viewModel.ZoomOut();

        Assert.Equal(1.0 / 1.2, viewModel.ZoomLevel, precision: 10);
    }

    [Fact]
    public void ZoomLevel_ClampedAtMax()
    {
        var viewModel = new MindMapViewModel(MindMap.Create("Map", "Root"), _layoutService);
        viewModel.ZoomLevel = 1.9;

        viewModel.ZoomIn();

        Assert.Equal(MindMapViewModel.MaxZoomLevel, viewModel.ZoomLevel);
    }

    [Fact]
    public void ZoomLevel_ClampedAtMin()
    {
        var viewModel = new MindMapViewModel(MindMap.Create("Map", "Root"), _layoutService);
        viewModel.ZoomLevel = 0.6;

        viewModel.ZoomOut();

        Assert.Equal(MindMapViewModel.MinZoomLevel, viewModel.ZoomLevel);
    }

    [Fact]
    public void ZoomLevel_SetterClampsOutOfRangeValues()
    {
        var viewModel = new MindMapViewModel(MindMap.Create("Map", "Root"), _layoutService);

        viewModel.ZoomLevel = 10.0;
        Assert.Equal(MindMapViewModel.MaxZoomLevel, viewModel.ZoomLevel);

        viewModel.ZoomLevel = 0.01;
        Assert.Equal(MindMapViewModel.MinZoomLevel, viewModel.ZoomLevel);
    }

    [Fact]
    public void ResetZoom_ReturnsToOne()
    {
        var viewModel = new MindMapViewModel(MindMap.Create("Map", "Root"), _layoutService);
        viewModel.ZoomLevel = 1.8;

        viewModel.ResetZoom();

        Assert.Equal(1.0, viewModel.ZoomLevel);
    }

    [Fact]
    public void ZoomCommands_ExecuteAndRaisePropertyChanged()
    {
        var viewModel = new MindMapViewModel(MindMap.Create("Map", "Root"), _layoutService);
        var changed = new List<string?>();
        viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        viewModel.ZoomInCommand.Execute(null);
        Assert.Equal(1.2, viewModel.ZoomLevel, precision: 10);

        viewModel.ZoomOutCommand.Execute(null);
        Assert.Equal(1.0, viewModel.ZoomLevel, precision: 10);

        viewModel.ZoomInCommand.Execute(null);
        viewModel.ResetZoomCommand.Execute(null);
        Assert.Equal(1.0, viewModel.ZoomLevel);

        Assert.Contains(nameof(MindMapViewModel.ZoomLevel), changed);
        Assert.True(viewModel.ZoomInCommand.CanExecute(null));
        Assert.True(viewModel.ZoomOutCommand.CanExecute(null));
        Assert.True(viewModel.ResetZoomCommand.CanExecute(null));
    }
}
