using System.Collections.ObjectModel;
using System.Windows;
using Cartamentis.Application.Commands;
using Cartamentis.Application.Commands.Undoable;
using Cartamentis.Application.Services;
using Cartamentis.Domain.Connections;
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
    /// Gets the cross-connections between arbitrary topics (in addition to the tree edges
    /// exposed via <see cref="Connections"/>). Rebuilt together with the topic tree.
    /// </summary>
    public ObservableCollection<ConnectionViewModel> ExtraConnections { get; } = new();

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
    /// The minimum zoom level.
    /// </summary>
    public const double MinZoomLevel = 0.5;

    /// <summary>
    /// The maximum zoom level.
    /// </summary>
    public const double MaxZoomLevel = 2.0;

    /// <summary>
    /// The zoom multiplier applied by a single zoom-in/zoom-out step.
    /// </summary>
    public const double ZoomStep = 1.2;

    private double _zoomLevel = 1.0;

    /// <summary>
    /// Gets or sets the current zoom level. Values are clamped to
    /// [<see cref="MinZoomLevel"/>, <see cref="MaxZoomLevel"/>].
    /// </summary>
    public double ZoomLevel
    {
        get => _zoomLevel;
        set => SetField(ref _zoomLevel, Math.Clamp(value, MinZoomLevel, MaxZoomLevel));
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
    public RelayCommand UndoCommand { get; private set; } = null!;
    public RelayCommand RedoCommand { get; private set; } = null!;
    public RelayCommand NavigateUpCommand { get; private set; } = null!;
    public RelayCommand NavigateDownCommand { get; private set; } = null!;
    public RelayCommand NavigateLeftCommand { get; private set; } = null!;
    public RelayCommand NavigateRightCommand { get; private set; } = null!;
    public RelayCommand ZoomInCommand { get; private set; } = null!;
    public RelayCommand ZoomOutCommand { get; private set; } = null!;
    public RelayCommand ResetZoomCommand { get; private set; } = null!;

    /// <summary>
    /// Gets the undo/redo history of the edited mind map.
    /// </summary>
    public CommandHistory History => _mindMapService.History;

    /// <summary>
    /// Gets a value indicating whether the mind map has unsaved changes.
    /// </summary>
    public bool IsDirty => _mindMapService.History.IsDirty;

    /// <summary>
    /// Commands with parameters
    /// </summary>
    public RelayCommand<TopicViewModel> SelectTopicCommand { get; private set; } = null!;
    public RelayCommand<TopicViewModel> StartDragCommand { get; private set; } = null!;
    public RelayCommand<TopicViewModel> EditTopicCommand { get; private set; } = null!;
    public RelayCommand<TopicViewModel> ExtractSubtreeCommand { get; private set; } = null!;
    public RelayCommand<ConnectionViewModel> RemoveConnectionCommand { get; private set; } = null!;

    /// <summary>
    /// Initializes a new instance of the <see cref="MindMapViewModel"/> class.
    /// </summary>
    /// <param name="mindMap">The domain mind map to visualize.</param>
    /// <param name="layoutService">The layout service to use for positioning topics.</param>
    public MindMapViewModel(MindMap mindMap, LayoutService layoutService)
    {
        _layoutService = layoutService ?? throw new ArgumentNullException(nameof(layoutService));
        _mindMapService = new MindMapService(mindMap, layoutService);
        _mindMapService.History.Changed += OnHistoryChanged;

        if (mindMap == null)
        {
            throw new ArgumentNullException(nameof(mindMap));
        }

        // Map the domain model to view models
        Root = MapTopic(mindMap.Root);
        RebuildExtraConnections();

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

        UndoCommand = new RelayCommand(
            execute: Undo,
            canExecute: () => _mindMapService.History.CanUndo
        );

        RedoCommand = new RelayCommand(
            execute: Redo,
            canExecute: () => _mindMapService.History.CanRedo
        );

        NavigateUpCommand = new RelayCommand(
            execute: NavigateUp,
            canExecute: () => SelectedTopic != null
        );

        NavigateDownCommand = new RelayCommand(
            execute: NavigateDown,
            canExecute: () => SelectedTopic != null
        );

        NavigateLeftCommand = new RelayCommand(
            execute: NavigateLeft,
            canExecute: () => SelectedTopic != null
        );

        NavigateRightCommand = new RelayCommand(
            execute: NavigateRight,
            canExecute: () => SelectedTopic != null
        );

        ZoomInCommand = new RelayCommand(
            execute: ZoomIn,
            canExecute: () => true
        );

        ZoomOutCommand = new RelayCommand(
            execute: ZoomOut,
            canExecute: () => true
        );

        ResetZoomCommand = new RelayCommand(
            execute: ResetZoom,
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

        RemoveConnectionCommand = new RelayCommand<ConnectionViewModel>(
            execute: RemoveConnection,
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

        _mindMapService.History.Execute(new RenameMindMapCommand(_mindMapService, trimmed));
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
            var trimmed = EditingTopicContent.Trim();
            if (!string.IsNullOrWhiteSpace(trimmed) && trimmed != EditingTopic.Content)
            {
                _mindMapService.History.Execute(
                    new RenameTopicCommand(_mindMapService, new TopicId(EditingTopic.Id), trimmed));
            }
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

        if (draggedDomain != null && targetDomain != null
            && draggedDomain.Parent?.Id != targetDomain.Id
            && !targetDomain.IsDescendantOf(draggedDomain))
        {
            _mindMapService.History.Execute(
                new MoveSubtreeCommand(_mindMapService, draggedDomain.Id, targetDomain.Id));
        }

        DraggedTopic = null;
    }

    /// <summary>
    /// Cancels the drag operation.
    /// </summary>
    public void CancelDrag()
    {
        DraggedTopic = null;
    }

    /// <summary>
    /// Determines whether a connection can be created between the dragged topic and the target:
    /// they must be different topics and not already connected (in either direction).
    /// </summary>
    /// <param name="target">The drop target topic.</param>
    public bool CanConnect(TopicViewModel target)
    {
        if (DraggedTopic == null || target == null) return false;
        if (DraggedTopic.Id == target.Id) return false;
        var from = FindDomainTopic(DraggedTopic.Id);
        var to = FindDomainTopic(target.Id);
        if (from == null || to == null) return false;
        return !_mindMapService.CurrentMindMap.Connections.Any(c => c.Connects(from.Id, to.Id));
    }

    /// <summary>
    /// Creates a cross-connection between two topics (Ctrl+drag gesture). Invalid pairs
    /// (same topic, already connected) are ignored. The operation is undoable.
    /// </summary>
    /// <param name="from">The source topic.</param>
    /// <param name="to">The target topic.</param>
    public void AddConnection(TopicViewModel from, TopicViewModel to)
    {
        if (from == null || to == null || from.Id == to.Id) return;

        var fromDomain = FindDomainTopic(from.Id);
        var toDomain = FindDomainTopic(to.Id);
        if (fromDomain == null || toDomain == null) return;

        try
        {
            _mindMapService.History.Execute(
                new AddConnectionCommand(_mindMapService, fromDomain.Id, toDomain.Id));
        }
        catch (InvalidOperationException)
        {
            // Duplicate connection between these topics already exists - ignore.
        }

        DraggedTopic = null;
    }

    /// <summary>
    /// Removes the given cross-connection. The operation is undoable.
    /// </summary>
    /// <param name="connection">The connection view model to remove.</param>
    private void RemoveConnection(ConnectionViewModel? connection)
    {
        if (connection == null) return;
        _mindMapService.History.Execute(
            new RemoveConnectionCommand(_mindMapService, new ConnectionId(connection.Id)));
    }

    /// <summary>
    /// Determines whether the dragged topic can be dropped between siblings of the target
    /// (i.e. both share the same parent), which triggers a reorder instead of a move.
    /// </summary>
    /// <param name="target">The target topic under the drop position.</param>
    public bool CanDropBetween(TopicViewModel target)
    {
        if (DraggedTopic == null || target == null) return false;
        if (DraggedTopic.Id == target.Id) return false;
        var draggedParent = FindParentViewModel(DraggedTopic);
        var targetParent = FindParentViewModel(target);
        return draggedParent != null && ReferenceEquals(draggedParent, targetParent);
    }

    /// <summary>
    /// Completes the drag operation. When the target is a sibling of the dragged topic the
    /// dragged topic is reordered among the siblings (before or after the target depending on
    /// <paramref name="insertBefore"/>); otherwise it is moved as a child of the target.
    /// </summary>
    /// <param name="target">The target topic under the drop position.</param>
    /// <param name="insertBefore">True to insert before the target sibling; false to insert after it.</param>
    public void CompleteDrop(TopicViewModel target, bool insertBefore)
    {
        if (DraggedTopic == null || target == null) return;

        var draggedDomain = FindDomainTopic(DraggedTopic.Id);
        var targetDomain = FindDomainTopic(target.Id);

        if (draggedDomain != null && targetDomain != null
            && draggedDomain.Id != targetDomain.Id)
        {
            if (CanDropBetween(target))
            {
                var parent = FindParentViewModel(DraggedTopic)!;
                var oldIndex = parent.Children.IndexOf(DraggedTopic);
                var targetIndex = parent.Children.IndexOf(target);
                var newIndex = insertBefore ? targetIndex : targetIndex + 1;
                if (oldIndex >= 0 && oldIndex < newIndex)
                {
                    newIndex--;
                }
                if (newIndex != oldIndex && newIndex >= 0 && newIndex < parent.Children.Count)
                {
                    _mindMapService.History.Execute(
                        new ReorderSiblingCommand(_mindMapService, draggedDomain.Id, newIndex));
                }
            }
            else if (draggedDomain.Parent?.Id != targetDomain.Id
                && !targetDomain.IsDescendantOf(draggedDomain))
            {
                _mindMapService.History.Execute(
                    new MoveSubtreeCommand(_mindMapService, draggedDomain.Id, targetDomain.Id));
            }
        }

        DraggedTopic = null;
    }

    /// <summary>
    /// Refreshes the CanExecute state for all commands.
    /// </summary>
    private void RefreshCommands()
    {
        AddChildCommand?.RaiseCanExecuteChanged();
        AddSiblingCommand?.RaiseCanExecuteChanged();
        RemoveLeafCommand?.RaiseCanExecuteChanged();
        RemoveSubtreeCommand?.RaiseCanExecuteChanged();
        PromoteCommand?.RaiseCanExecuteChanged();
        DemoteCommand?.RaiseCanExecuteChanged();
        CloneSubtreeCommand?.RaiseCanExecuteChanged();
        NewMindMapCommand?.RaiseCanExecuteChanged();
        SelectRootCommand?.RaiseCanExecuteChanged();
        RenameMapCommand?.RaiseCanExecuteChanged();
        UndoCommand?.RaiseCanExecuteChanged();
        RedoCommand?.RaiseCanExecuteChanged();
        NavigateUpCommand?.RaiseCanExecuteChanged();
        NavigateDownCommand?.RaiseCanExecuteChanged();
        NavigateLeftCommand?.RaiseCanExecuteChanged();
        NavigateRightCommand?.RaiseCanExecuteChanged();
        ZoomInCommand?.RaiseCanExecuteChanged();
        ZoomOutCommand?.RaiseCanExecuteChanged();
        ResetZoomCommand?.RaiseCanExecuteChanged();
        SelectTopicCommand?.RaiseCanExecuteChanged();
        StartDragCommand?.RaiseCanExecuteChanged();
        EditTopicCommand?.RaiseCanExecuteChanged();
        ExtractSubtreeCommand?.RaiseCanExecuteChanged();
        RemoveConnectionCommand?.RaiseCanExecuteChanged();
    }

    /// <summary>
    /// Handles history changes: rebuilds the view model tree from the domain and refreshes commands.
    /// </summary>
    private void OnHistoryChanged(object? sender, EventArgs e)
    {
        RebuildViewModel();
        RefreshCommands();
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(IsDirty));
    }

    /// <summary>
    /// Undoes the most recent mind map mutation.
    /// </summary>
    public void Undo() => _mindMapService.History.Undo();

    /// <summary>
    /// Redoes the most recently undone mind map mutation.
    /// </summary>
    public void Redo() => _mindMapService.History.Redo();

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

    // ==================== Keyboard Navigation ====================

    /// <summary>
    /// Moves the selection to the previous sibling; if there is none, to the parent.
    /// </summary>
    public void NavigateUp()
    {
        if (SelectedTopic == null) return;
        var parent = FindParentViewModel(SelectedTopic);
        if (parent == null) return;
        var index = parent.Children.IndexOf(SelectedTopic);
        SelectedTopic = index > 0 ? parent.Children[index - 1] : parent;
    }

    /// <summary>
    /// Moves the selection to the next sibling, if any.
    /// </summary>
    public void NavigateDown()
    {
        if (SelectedTopic == null) return;
        var parent = FindParentViewModel(SelectedTopic);
        if (parent == null) return;
        var index = parent.Children.IndexOf(SelectedTopic);
        if (index >= 0 && index < parent.Children.Count - 1)
        {
            SelectedTopic = parent.Children[index + 1];
        }
    }

    /// <summary>
    /// Moves the selection to the parent topic, if any.
    /// </summary>
    public void NavigateLeft()
    {
        if (SelectedTopic == null) return;
        var parent = FindParentViewModel(SelectedTopic);
        if (parent != null)
        {
            SelectedTopic = parent;
        }
    }

    /// <summary>
    /// Moves the selection to the first child topic, if any.
    /// </summary>
    public void NavigateRight()
    {
        if (SelectedTopic == null || SelectedTopic.Children.Count == 0) return;
        SelectedTopic = SelectedTopic.Children[0];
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

        var command = new AddTopicCommand(_mindMapService, domainTopic.Id, content, asSibling: false);
        _mindMapService.History.Execute(command);

        if (command.CreatedTopicId is { } createdId)
        {
            SelectedTopic = FindViewModelByTopicId(createdId);
        }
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

        var command = new AddTopicCommand(_mindMapService, domainTopic.Id, content, asSibling: true);
        _mindMapService.History.Execute(command);

        if (command.CreatedTopicId is { } createdId)
        {
            SelectedTopic = FindViewModelByTopicId(createdId);
        }
    }

    /// <summary>
    /// Removes the selected topic if it is a leaf.
    /// </summary>
    public void RemoveLeaf()
    {
        if (SelectedTopic == null || SelectedTopic == Root) return;

        var domainTopic = FindDomainTopic(SelectedTopic.Id);
        if (domainTopic == null || !domainTopic.IsLeaf) return;

        _mindMapService.History.Execute(new RemoveTopicCommand(_mindMapService, domainTopic.Id));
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

        _mindMapService.History.Execute(new RemoveTopicCommand(_mindMapService, domainTopic.Id));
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

        _mindMapService.History.Execute(new PromoteTopicCommand(_mindMapService, domainTopic.Id));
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

        _mindMapService.History.Execute(new DemoteTopicCommand(_mindMapService, domainTopic.Id));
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
        var command = new CloneSubtreeCommand(_mindMapService, domainTopic.Id, parent.Id);
        _mindMapService.History.Execute(command);

        if (command.CloneTopicId is { } cloneId)
        {
            SelectedTopic = FindViewModelByTopicId(cloneId);
        }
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

    // ==================== Zoom ====================

    /// <summary>
    /// Zooms in by one <see cref="ZoomStep"/> multiplier, clamped to <see cref="MaxZoomLevel"/>.
    /// </summary>
    public void ZoomIn()
    {
        ZoomLevel = ZoomLevel * ZoomStep;
    }

    /// <summary>
    /// Zooms out by one <see cref="ZoomStep"/> multiplier, clamped to <see cref="MinZoomLevel"/>.
    /// </summary>
    public void ZoomOut()
    {
        ZoomLevel = ZoomLevel / ZoomStep;
    }

    /// <summary>
    /// Resets the zoom level to 100%.
    /// </summary>
    public void ResetZoom()
    {
        ZoomLevel = 1.0;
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
        RebuildExtraConnections();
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
    /// Rebuilds <see cref="ExtraConnections"/> from the domain connections, skipping
    /// connections whose endpoint view models no longer exist.
    /// </summary>
    private void RebuildExtraConnections()
    {
        ExtraConnections.Clear();
        foreach (var connection in _mindMapService.CurrentMindMap.Connections)
        {
            var from = FindViewModel(connection.FromTopicId.Value);
            var to = FindViewModel(connection.ToTopicId.Value);
            if (from != null && to != null)
            {
                ExtraConnections.Add(new ConnectionViewModel(connection, from, to));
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
