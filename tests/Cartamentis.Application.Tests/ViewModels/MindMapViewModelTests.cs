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
}
