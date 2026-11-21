using System.Collections.ObjectModel;
using System.Windows;
using Cartamentis.Application.Commands;
using Cartamentis.Application.Services;
using Cartamentis.Domain.MindMaps;
using Cartamentis.Domain.Topics;

namespace Cartamentis.Application.ViewModels;

/// <summary>
/// ViewModel representing the entire mind map for visualization.
/// </summary>
public class MindMapViewModel : ObservableObject
{
    private readonly LayoutService _layoutService;
    private readonly MindMapService _mindMapService;
    private TopicViewModel _root = null!;
    private TopicViewModel? _selectedTopic;
    private TopicViewModel? _draggedTopic;
    private TopicViewModel? _editingTopic;
    private string? _editingTopicContent;

    /// <summary>
    /// Starts dragging a topic.
    /// </summary>
    public TopicViewModel? DraggedTopic
    {
        get => _draggedTopic;
        set => SetField(ref _draggedTopic, value);
    }
    private double _canvasWidth = 800;
    private double _canvasHeight = 600;

    /// <summary>
    /// Gets the root topic of the mind map.
    /// </summary>
    public TopicViewModel Root
    {
        get => _root;
        private set => SetField(ref _root, value);
    }

    /// <summary>
    /// Gets or sets the currently selected topic.
    /// </summary>
    public TopicViewModel? SelectedTopic
    {
        get => _selectedTopic;
        set
        {
            // Clear selection on previous topic
            if (_selectedTopic != null)
            {
                _selectedTopic.IsSelected = false;
            }

            // Set new selection
            if (value != null)
            {
                value.IsSelected = true;
            }

            SetField(ref _selectedTopic, value);

            // Refresh command states
            RefreshCommands();
        }
    }


    /// <summary>
    /// Gets all topics in the mind map (flattened list).
    /// </summary>
    public IEnumerable<TopicViewModel> AllTopics => Flatten(Root);

    /// <summary>
    /// Gets all connections between topics as pairs of (parent, child).
    /// </summary>
    public IEnumerable<(TopicViewModel From, TopicViewModel To)> Connections => GetAllConnections(Root);

    /// <summary>
    /// Gets the canvas width.
    /// </summary>
    public double CanvasWidth
    {
        get => _canvasWidth;
        set => SetField(ref _canvasWidth, value);
    }

    /// <summary>
    /// Gets the canvas height.
    /// </summary>
    public double CanvasHeight
    {
        get => _canvasHeight;
        set => SetField(ref _canvasHeight, value);
    }

    /// <summary>
    /// Gets the underlying MindMapService for operations.
    /// </summary>
    public MindMapService MindMapService => _mindMapService;

    private string? _editingTitle;

    /// <summary>
    /// Gets or sets the title of the mind map. Setting an invalid title (empty, whitespace,
    /// or longer than <see cref="MindMap.MaxTitleLength"/>) is ignored and the old title is kept.
    /// </summary>
    public string Title
    {
        get => _mindMapService.CurrentMindMap.Title;
        set => RenameMap(value);
    }

    /// <summary>
    /// Gets or sets the title being edited in the UI before it is committed.
    /// </summary>
    public string? EditingTitle
    {
        get => _editingTitle;
        set => SetField(ref _editingTitle, value);
    }

    // ==================== Commands ====================

    /// <summary>
    /// Commands without parameters (use SelectedTopic)
    /// </summary>
    public RelayCommand AddChildCommand { get; private set; } = null!;
    public RelayCommand AddSiblingCommand { get; private set; } = null!;
    public RelayCommand RemoveLeafCommand { get; private set; } = null!;
    public RelayCommand RemoveSubtreeCommand { get; private set; } = null!;
    public RelayCommand PromoteCommand { get; private set; } = null!;
    public RelayCommand DemoteCommand { get; private set; } = null!;
    public RelayCommand CloneSubtreeCommand { get; private set; } = null!;
    public RelayCommand NewMindMapCommand { get; private set; } = null!;
    public RelayCommand SelectRootCommand { get; private set; } = null!;
    public RelayCommand RenameMapCommand { get; private set; } = null!;

    /// <summary>
    /// Commands with parameters
    /// </summary>
    public RelayCommand<TopicViewModel> SelectTopicCommand { get; private set; } = null!;
    public RelayCommand<TopicViewModel> StartDragCommand { get; private set; } = null!;
    public RelayCommand<TopicViewModel> EditTopicCommand { get; private set; } = null!;
    public RelayCommand<TopicViewModel> ExtractSubtreeCommand { get; private set; } = null!;

    /// <summary>
    /// Initializes a new instance of the <see cref="MindMapViewModel"/> class.
    /// </summary>
    /// <param name="mindMap">The domain mind map to visualize.</param>
    /// <param name="layoutService">The layout service to use for positioning topics.</param>
    public MindMapViewModel(MindMap mindMap, LayoutService layoutService)
    {
        _layoutService = layoutService ?? throw new ArgumentNullException(nameof(layoutService));
        _mindMapService = new MindMapService(mindMap, layoutService);

        if (mindMap == null)
        {
            throw new ArgumentNullException(nameof(mindMap));
        }

        // Map the domain model to view models
        Root = MapTopic(mindMap.Root);

        // Select the root by default
        SelectedTopic = Root;

        // Calculate initial layout with default canvas size
        CalculateLayout(_canvasWidth, _canvasHeight);

        // Initialize commands
        InitializeCommands();
    }

    /// <summary>
    /// Initializes the commands for the view model.
    /// </summary>
    private void InitializeCommands()
    {
        // Commands without parameters
        AddChildCommand = new RelayCommand(
            execute: () => AddChild("New Topic"),
            canExecute: () => SelectedTopic != null
        );

        AddSiblingCommand = new RelayCommand(
            execute: () => AddSibling("New Topic"),
            canExecute: () => SelectedTopic != null && !SelectedTopic.IsRoot
        );

        RemoveLeafCommand = new RelayCommand(
            execute: RemoveLeaf,
            canExecute: CanRemoveLeaf
        );

        RemoveSubtreeCommand = new RelayCommand(
            execute: RemoveSubtree,
            canExecute: CanRemoveSubtree
        );

        PromoteCommand = new RelayCommand(
            execute: Promote,
            canExecute: CanPromote
        );

        DemoteCommand = new RelayCommand(
            execute: Demote,
            canExecute: CanDemote
        );

        CloneSubtreeCommand = new RelayCommand(
            execute: CloneSubtree,
            canExecute: () => SelectedTopic != null
        );

        NewMindMapCommand = new RelayCommand(
            execute: () => RebuildViewModel()
        );

        SelectRootCommand = new RelayCommand(
            execute: () => SelectedTopic = Root
        );

        RenameMapCommand = new RelayCommand(
            execute: () => RenameMap(EditingTitle ?? Title),
            canExecute: () => true
        );

        // Commands with parameters
        SelectTopicCommand = new RelayCommand<TopicViewModel>(
            execute: SelectTopic,
            canExecute: _ => true
        );

        StartDragCommand = new RelayCommand<TopicViewModel>(
            execute: StartDrag,
            canExecute: _ => true
        );

        EditTopicCommand = new RelayCommand<TopicViewModel>(
            execute: StartEditingTopic,
            canExecute: _ => true
        );

        ExtractSubtreeCommand = new RelayCommand<TopicViewModel>(
            execute: ExtractSubtree,
            canExecute: _ => true
        );
    }

    // ==================== Map Title ====================

    /// <summary>
    /// Renames the mind map. Invalid titles (null, empty, whitespace, or longer than
    /// <see cref="MindMap.MaxTitleLength"/>) are rejected and the current title is kept.
    /// </summary>
    /// <param name="newTitle">The new title.</param>
    /// <returns>True if the title was changed; otherwise, false.</returns>
    public bool RenameMap(string? newTitle)
    {
        if (string.IsNullOrWhiteSpace(newTitle) || newTitle.Length > MindMap.MaxTitleLength)
        {
            return false;
        }

        var trimmed = newTitle.Trim();
        if (trimmed == Title)
        {
            return false;
        }

        _mindMapService.CurrentMindMap.Rename(trimmed);
        OnPropertyChanged(nameof(Title));
        return true;
    }

    // ==================== Editing ====================

    /// <summary>
    /// Gets or sets the topic currently being edited.
    /// </summary>
    public TopicViewModel? EditingTopic
    {
        get => _editingTopic;
        set => SetField(ref _editingTopic, value);
    }

    /// <summary>
    /// Gets or sets the content of the topic currently being edited.
    /// </summary>
    public string? EditingTopicContent
    {
        get => _editingTopicContent;
        set => SetField(ref _editingTopicContent, value);
    }

    /// <summary>
    /// Starts editing the specified topic.
    /// </summary>
    /// <param name="topic">The topic to edit.</param>
    public void StartEditingTopic(TopicViewModel topic)
    {
        EditingTopic = topic;
        EditingTopicContent = topic.Content;
    }

    /// <summary>
    /// Commits the changes to the topic being edited.
    /// </summary>
    public void CommitTopicEdit()
    {
        if (EditingTopic != null && EditingTopicContent != null)
        {
            var command = new UpdateTopicContentCommand(
                new TopicId(EditingTopic.Id),
                EditingTopicContent
            );
            _mindMapService.ExecuteCommand(command);
            EditingTopic.Content = EditingTopicContent;
        }
        EditingTopic = null;
        EditingTopicContent = null;
    }

    /// <summary>
    /// Cancels the topic editing.
    /// </summary>
    public void CancelTopicEdit()
    {
        EditingTopic = null;
        EditingTopicContent = null;
    }

    /// <summary>
    /// Completes the drag operation by moving the dragged topic to the target topic.
    /// </summary>
    /// <param name="target">The target topic.</param>
    public void CompleteDrag(TopicViewModel target)
    {
        if (DraggedTopic == null) return;

        var draggedDomain = FindDomainTopic(DraggedTopic.Id);
        var targetDomain = FindDomainTopic(target.Id);

        if (draggedDomain == null || targetDomain == null) return;

        var command = new MoveChildToCommand(
            draggedDomain.Id,
            targetDomain.Id
        );
        _mindMapService.ExecuteCommand(command);
        _mindMapService.ExecuteCommand(command);

        // Update the view model
        var draggedParent = FindViewModelByTopicId(draggedDomain.Parent!.Id);
        if (draggedParent != null)
        {
            draggedParent.RemoveChild(DraggedTopic);
        }
        target.AddChild(DraggedTopic);
        DraggedTopic = null;
        CalculateLayout(CanvasWidth, CanvasHeight);
    }

    /// <summary>
    /// Cancels the drag operation.
    /// </summary>
    public void CancelDrag()
    {
        DraggedTopic = null;
    }

    /// <summary>
    /// Refreshes the CanExecute state for all commands.
    /// With CommunityToolkit.Mvvm, we need to recreate the commands to update CanExecute.
    /// </summary>
    private void RefreshCommands()
    {
        InitializeCommands();
    }

    // ==================== Selection & Drag/Drop ====================

    /// <summary>
    /// Selects a topic.
    /// </summary>
    /// <param name="topic">The topic to select.</param>
    private void SelectTopic(TopicViewModel? topic)
    {
        SelectedTopic = topic;
    }

    /// <summary>
    /// Starts dragging a topic.
    /// </summary>
    /// <param name="topic">The topic to drag.</param>
    private void StartDrag(TopicViewModel topic)
    {
        DraggedTopic = topic;
    }


    // ==================== Operation Methods ====================

    /// <summary>
    /// Adds a child topic to the selected topic.
    /// </summary>
    /// <param name="content">The content of the new child topic.</param>
    public void AddChild(string content)
    {
        if (SelectedTopic == null) return;

        var domainTopic = FindDomainTopic(SelectedTopic.Id);
        if (domainTopic == null) return;

        var newTopic = _mindMapService.AddChild(domainTopic.Id, content);
        var newViewModel = MapTopic(newTopic);

        SelectedTopic.AddChild(newViewModel);
        CalculateLayout(CanvasWidth, CanvasHeight);
        SelectedTopic = newViewModel;
    }

    /// <summary>
    /// Adds a sibling topic to the selected topic.
    /// </summary>
    /// <param name="content">The content of the new sibling topic.</param>
    public void AddSibling(string content)
    {
        if (SelectedTopic == null || SelectedTopic.IsRoot) return;

        var domainTopic = FindDomainTopic(SelectedTopic.Id);
        if (domainTopic == null) return;

        var newTopic = _mindMapService.AddSibling(domainTopic.Id, content);
        var newViewModel = MapTopic(newTopic);

        var parent = FindViewModelByTopicId(domainTopic.Parent!.Id);
        if (parent != null)
        {
            parent.AddChild(newViewModel);
        }

        CalculateLayout(CanvasWidth, CanvasHeight);
        SelectedTopic = newViewModel;
    }

    /// <summary>
    /// Removes the selected topic if it is a leaf.
    /// </summary>
    public void RemoveLeaf()
    {
        if (SelectedTopic == null || SelectedTopic == Root) return;

        var domainTopic = FindDomainTopic(SelectedTopic.Id);
        if (domainTopic == null || !domainTopic.IsLeaf) return;

        var parent = FindParentViewModel(SelectedTopic);
        if (parent == null) return;

        _mindMapService.RemoveLeaf(domainTopic.Id);
        parent.RemoveChild(SelectedTopic);
        CalculateLayout(CanvasWidth, CanvasHeight);
        SelectedTopic = null;
    }

    /// <summary>
    /// Removes the selected topic and all its descendants.
    /// </summary>
    public void RemoveSubtree()
    {
        if (SelectedTopic == null || SelectedTopic == Root) return;

        var domainTopic = FindDomainTopic(SelectedTopic.Id);
        if (domainTopic == null) return;

        var parent = FindParentViewModel(SelectedTopic);
        if (parent == null) return;

        _mindMapService.RemoveSubtree(domainTopic.Id);
        parent.RemoveChild(SelectedTopic);
        CalculateLayout(CanvasWidth, CanvasHeight);
        SelectedTopic = null;
    }

    /// <summary>
    /// Promotes the selected topic one level toward the root.
    /// </summary>
    public void Promote()
    {
        if (SelectedTopic == null || SelectedTopic == Root) return;

        var domainTopic = FindDomainTopic(SelectedTopic.Id);
        if (domainTopic == null) return;

        _mindMapService.Promote(domainTopic.Id);
        RebuildViewModel();
        SelectedTopic = FindViewModelByTopicId(domainTopic.Id);
    }

    /// <summary>
    /// Demotes the selected topic one level deeper.
    /// </summary>
    public void Demote()
    {
        if (SelectedTopic == null || SelectedTopic == Root) return;

        var domainTopic = FindDomainTopic(SelectedTopic.Id);
        if (domainTopic == null) return;

        _mindMapService.Demote(domainTopic.Id);
        RebuildViewModel();
        SelectedTopic = FindViewModelByTopicId(domainTopic.Id);
    }

    /// <summary>
    /// Clones the selected topic and all its descendants.
    /// </summary>
    public void CloneSubtree()
    {
        if (SelectedTopic == null) return;

        var domainTopic = FindDomainTopic(SelectedTopic.Id);
        if (domainTopic == null) return;

        var parent = domainTopic.Parent ?? domainTopic;
        var clonedTopic = _mindMapService.CloneSubtree(domainTopic.Id, parent.Id);

        RebuildViewModel();
        SelectedTopic = FindViewModelByTopicId(clonedTopic.Id);
    }

    /// <summary>
    /// <summary>
    /// Determines whether the dragged topic can be dropped on the target topic.
    /// </summary>
    /// <param name="target">The target topic.</param>
    /// <returns>True if the drop is allowed; otherwise, false.</returns>
    public bool CanDrop(TopicViewModel target)
    {
        if (DraggedTopic == null) return false;

        var draggedDomain = FindDomainTopic(DraggedTopic.Id);
        var targetDomain = FindDomainTopic(target.Id);

        if (draggedDomain == null || targetDomain == null) return false;

        // Check if this would create a cycle
        return !targetDomain.IsDescendantOf(draggedDomain);
    }

    /// <summary>
    /// Extracts the selected topic as a new mind map.
    /// </summary>
    /// <param name="topic">The topic to extract.</param>
    public void ExtractSubtree(TopicViewModel topic)
    {
        if (topic == null) return;

        var domainTopic = FindDomainTopic(topic.Id);
        if (domainTopic == null) return;

        var newMindMapService = _mindMapService.ExtractSubtree(domainTopic.Id);

        // TODO: Open new window with the extracted mind map
        // For now, just rebuild the current view
        RebuildViewModel();
    }

    /// <summary>
    /// Edits the name of a topic.
    /// </summary>
    /// <param name="topic">The topic to edit.</param>
    public void EditTopicName(TopicViewModel topic)
    {
        if (topic == null) return;

        var domainTopic = FindDomainTopic(topic.Id);
        if (domainTopic == null) return;

        // For now, just append " (Edited)" to the content
        // In a real implementation, you'd show a proper dialog
        var newContent = topic.Content + " (Edited)";
        domainTopic.Rename(newContent);
        topic.Rename(newContent);
    }

    // ==================== Layout ====================

    /// <summary>
    /// Recalculates the layout with the specified canvas dimensions.
    /// </summary>
    /// <param name="width">The width of the canvas.</param>
    /// <param name="height">The height of the canvas.</param>
    public void CalculateLayout(double width, double height)
    {
        CanvasWidth = width;
        CanvasHeight = height;

        if (Root != null)
        {
            _layoutService.CalculateLayout(Root, width, height);
        }
    }

    // ==================== Helper Methods ====================

    /// <summary>
    /// Rebuilds the entire view model from the domain model.
    /// </summary>
    private void RebuildViewModel()
    {
        var oldSelectedId = SelectedTopic?.Id;
        Root = MapTopic(_mindMapService.CurrentMindMap.Root);
        CalculateLayout(CanvasWidth, CanvasHeight);

        // Restore selection if possible
        if (oldSelectedId != null)
        {
            SelectedTopic = FindViewModel(oldSelectedId.Value);
        }
    }

    /// <summary>
    /// Maps a domain topic to a TopicViewModel.
    /// </summary>
    /// <param name="domainTopic">The domain topic to map.</param>
    /// <returns>The corresponding TopicViewModel.</returns>
    private TopicViewModel MapTopic(Topic domainTopic)
    {
        var viewModel = new TopicViewModel(domainTopic);

        // Recursively map children
        foreach (var child in domainTopic.Children)
        {
            var childViewModel = MapTopic(child);
            viewModel.AddChild(childViewModel);
        }

        return viewModel;
    }

    /// <summary>
    /// Flattens the topic hierarchy into a single list.
    /// </summary>
    /// <param name="topic">The root topic to start from.</param>
    /// <returns>A flattened list of all topics.</returns>
    private IEnumerable<TopicViewModel> Flatten(TopicViewModel topic)
    {
        if (topic == null)
        {
            yield break;
        }

        yield return topic;

        foreach (var child in topic.Children)
        {
            foreach (var descendant in Flatten(child))
            {
                yield return descendant;
            }
        }
    }

    /// <summary>
    /// Gets all connections (parent-child relationships) in the mind map.
    /// </summary>
    /// <param name="topic">The root topic to start from.</param>
    /// <returns>A list of connections as (parent, child) tuples.</returns>
    private IEnumerable<(TopicViewModel From, TopicViewModel To)> GetAllConnections(TopicViewModel topic)
    {
        if (topic == null)
        {
            yield break;
        }

        foreach (var child in topic.Children)
        {
            yield return (topic, child);

            foreach (var connection in GetAllConnections(child))
            {
                yield return connection;
            }
        }
    }

    // ==================== Validation Methods ====================

    /// <summary>
    /// Checks if the selected topic can be removed as a leaf.
    /// </summary>
    private bool CanRemoveLeaf()
    {
        if (SelectedTopic == null || SelectedTopic == Root) return false;
        var domainTopic = FindDomainTopic(SelectedTopic.Id);
        return domainTopic?.IsLeaf ?? false;
    }

    /// <summary>
    /// Checks if the selected topic can be removed with its subtree.
    /// </summary>
    private bool CanRemoveSubtree()
    {
        return SelectedTopic != null && SelectedTopic != Root;
    }

    /// <summary>
    /// Checks if the selected topic can be promoted.
    /// </summary>
    private bool CanPromote()
    {
        if (SelectedTopic == null || SelectedTopic == Root) return false;
        var domainTopic = FindDomainTopic(SelectedTopic.Id);
        return domainTopic != null && domainTopic.Parent != null && domainTopic.Parent.Parent != null;
    }

    /// <summary>
    /// Checks if the selected topic can be demoted.
    /// </summary>
    private bool CanDemote()
    {
        if (SelectedTopic == null || SelectedTopic == Root) return false;
        var domainTopic = FindDomainTopic(SelectedTopic.Id);
        if (domainTopic == null || domainTopic.Parent == null) return false;

        // Check if there is a previous sibling
        var siblings = domainTopic.Parent.Children.ToList();
        var index = siblings.IndexOf(domainTopic);
        return index > 0;
    }

    // ==================== Find Methods ====================

    /// <summary>
    /// Finds the domain topic corresponding to a view model.
    /// </summary>
    /// <param name="viewModelId">The view model identifier (Guid).</param>
    /// <returns>The domain topic, or null if not found.</returns>
    private Topic? FindDomainTopic(Guid viewModelId)
    {
        var topicId = new TopicId(viewModelId);
        return _mindMapService.FindTopic(topicId);
    }

    /// <summary>
    /// Finds the view model by Guid.
    /// </summary>
    private TopicViewModel? FindViewModel(Guid topicId)
    {
        return AllTopics.FirstOrDefault(t => t.Id == topicId);
    }

    /// <summary>
    /// Finds the view model by TopicId.
    /// </summary>
    private TopicViewModel? FindViewModelByTopicId(TopicId topicId)
    {
        if (Guid.TryParse(topicId.ToString(), out var guid))
        {
            return AllTopics.FirstOrDefault(t => t.Id == guid);
        }
        return null;
    }

    /// <summary>
    /// Finds the parent view model of the specified topic.
    /// </summary>
    private TopicViewModel? FindParentViewModel(TopicViewModel topic)
    {
        var domainTopic = FindDomainTopic(topic.Id);
        if (domainTopic == null || domainTopic.Parent == null) return null;
        return FindViewModelByTopicId(domainTopic.Parent.Id);
    }
}
