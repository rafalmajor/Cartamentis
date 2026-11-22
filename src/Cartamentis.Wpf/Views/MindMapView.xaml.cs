using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Cartamentis.Application.ViewModels;

namespace Cartamentis.Wpf.Views;

/// <summary>
/// Interaction logic for MindMapView.xaml
/// </summary>
public partial class MindMapView : UserControl
{
    private Point _dragStartPoint;
    private TopicViewModel? _draggedTopic;
    private bool _isDragging;
    private bool _isConnectionDrag;

    public MindMapView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        KeyDown += MindMapView_KeyDown;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (DataContext is MindMapViewModel viewModel)
        {
            // Initial layout calculation
            CalculateAndApplyLayout(viewModel);

            // Recalculate layout when the viewport size changes (not on zoom,
            // so the LayoutTransform does not feed back into the layout)
            ScrollViewer.SizeChanged += (s, args) =>
            {
                CalculateAndApplyLayout(viewModel);
            };
        }
    }

    private void CalculateAndApplyLayout(MindMapViewModel viewModel)
    {
        // Calculate layout with the current viewport dimensions
        var width = ScrollViewer.ViewportWidth > 0 ? ScrollViewer.ViewportWidth : MindMapCanvas.Width;
        var height = ScrollViewer.ViewportHeight > 0 ? ScrollViewer.ViewportHeight : MindMapCanvas.Height;
        viewModel.CalculateLayout(width, height);
    }

    // ==================== Zoom and Pan ====================

    private bool _isPanning;
    private Point _panStartMousePosition;
    private double _panStartHorizontalOffset;
    private double _panStartVerticalOffset;

    private void ScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        // Ctrl+wheel zooms around the cursor position; plain wheel scrolls normally
        if (Keyboard.Modifiers == ModifierKeys.Control && DataContext is MindMapViewModel viewModel)
        {
            e.Handled = true;

            var oldZoom = viewModel.ZoomLevel;
            if (e.Delta > 0)
            {
                viewModel.ZoomIn();
            }
            else
            {
                viewModel.ZoomOut();
            }

            var newZoom = viewModel.ZoomLevel;
            if (newZoom != oldZoom)
            {
                // Keep the content point under the cursor stable
                var mouseInViewport = e.GetPosition(ScrollViewer);
                var ratio = newZoom / oldZoom;
                ScrollViewer.ScrollToHorizontalOffset((ScrollViewer.HorizontalOffset + mouseInViewport.X) * ratio - mouseInViewport.X);
                ScrollViewer.ScrollToVerticalOffset((ScrollViewer.VerticalOffset + mouseInViewport.Y) * ratio - mouseInViewport.Y);
            }
        }
    }

    private void ScrollViewer_PreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        // Middle mouse button starts panning
        if (e.ChangedButton == MouseButton.Middle)
        {
            _isPanning = true;
            _panStartMousePosition = e.GetPosition(ScrollViewer);
            _panStartHorizontalOffset = ScrollViewer.HorizontalOffset;
            _panStartVerticalOffset = ScrollViewer.VerticalOffset;
            ScrollViewer.CaptureMouse();
            e.Handled = true;
        }
    }

    private void ScrollViewer_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (!_isPanning) return;

        var current = e.GetPosition(ScrollViewer);
        var delta = Point.Subtract(current, _panStartMousePosition);
        ScrollViewer.ScrollToHorizontalOffset(_panStartHorizontalOffset - delta.X);
        ScrollViewer.ScrollToVerticalOffset(_panStartVerticalOffset - delta.Y);
    }

    private void ScrollViewer_PreviewMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Middle && _isPanning)
        {
            _isPanning = false;
            ScrollViewer.ReleaseMouseCapture();
            e.Handled = true;
        }
    }

    // ==================== Drag and Drop ====================

    private void Canvas_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragStartPoint = e.GetPosition(MindMapCanvas);
        _isDragging = false;
        
        // Get the topic under the mouse
        var hitTestResult = VisualTreeHelper.HitTest(MindMapCanvas, _dragStartPoint);
        if (hitTestResult?.VisualHit is Border border)
        {
            var topic = border.DataContext as TopicViewModel;
            if (topic != null)
            {
                _draggedTopic = topic;
                border.CaptureMouse();
            }
        }
        else
        {
            // Clicked on empty space - clear selection
            if (DataContext is MindMapViewModel viewModel)
            {
                viewModel.SelectedTopic = null;
            }
        }
    }

    private void Canvas_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (_draggedTopic == null || Mouse.Captured == null) return;

        var currentPosition = e.GetPosition(MindMapCanvas);
        var distance = Point.Subtract(currentPosition, _dragStartPoint).Length;

        // Start drag operation if mouse has moved far enough
        if (distance > SystemParameters.MinimumHorizontalDragDistance &&
            distance > SystemParameters.MinimumVerticalDragDistance && !_isDragging)
        {
            _isDragging = true;
            // Ctrl+drag creates a cross-connection instead of moving the topic
            _isConnectionDrag = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);

            if (DataContext is MindMapViewModel viewModel)
            {
                viewModel.DraggedTopic = _draggedTopic;
                viewModel.SelectedTopic = _draggedTopic;
            }

            // Show drag adorner
            DragAdorner.Visibility = Visibility.Visible;
            DragAdornerText.Text = _draggedTopic.Content;
            Canvas.SetLeft(DragAdorner, currentPosition.X - 60);
            Canvas.SetTop(DragAdorner, currentPosition.Y - 20);

            // Release mouse capture from the border
            if (Mouse.Captured is Border)
            {
                Mouse.Capture(null);
            }
        }

        if (_isDragging)
        {
            // Update adorner position
            Canvas.SetLeft(DragAdorner, currentPosition.X - 60);
            Canvas.SetTop(DragAdorner, currentPosition.Y - 20);

            UpdateDropIndicator(currentPosition);
        }
    }

    /// <summary>
    /// Shows the insertion indicator between siblings when hovering a sibling of the
    /// dragged topic; hides it otherwise.
    /// </summary>
    private void UpdateDropIndicator(Point canvasPosition)
    {
        DropIndicator.Visibility = Visibility.Collapsed;

        if (_isConnectionDrag) return; // connection drag has no sibling insertion indicator
        if (DataContext is not MindMapViewModel viewModel || viewModel.DraggedTopic == null) return;

        var hitTestResult = VisualTreeHelper.HitTest(MindMapCanvas, canvasPosition);
        if (hitTestResult?.VisualHit is not Border border) return;

        if (border.DataContext is TopicViewModel target && viewModel.CanDropBetween(target))
        {
            var borderTopLeft = border.TranslatePoint(new Point(0, 0), MindMapCanvas);

            var insertBefore = canvasPosition.Y < borderTopLeft.Y + border.ActualHeight / 2;
            DropIndicator.Width = border.ActualWidth;
            Canvas.SetLeft(DropIndicator, borderTopLeft.X);
            Canvas.SetTop(DropIndicator,
                insertBefore ? borderTopLeft.Y - 2 : borderTopLeft.Y + border.ActualHeight - 1);
            DropIndicator.Visibility = Visibility.Visible;
        }
    }

    private void Canvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDragging && _draggedTopic != null)
        {
            // Single click - select topic
            if (DataContext is MindMapViewModel currentViewModel)
            {
                currentViewModel.SelectedTopic = _draggedTopic;
            }
        }
        else if (_isDragging)
        {
            // Drop operation
            var dropPosition = e.GetPosition(MindMapCanvas);
            var hitTestResult = VisualTreeHelper.HitTest(MindMapCanvas, dropPosition);
            
            TopicViewModel? dropTarget = null;
            
            // Find the topic under the drop position
            Border? targetBorder = null;
            if (hitTestResult?.VisualHit is Border hitBorder)
            {
                targetBorder = hitBorder;
                dropTarget = hitBorder.DataContext as TopicViewModel;
            }

            if (DataContext is MindMapViewModel currentViewModel)
            {
                if (_isConnectionDrag)
                {
                    // Ctrl+drag onto another topic creates a cross-connection
                    // (AddConnection ignores same-topic and duplicate pairs)
                    if (dropTarget != null && _draggedTopic != null && dropTarget != _draggedTopic
                        && currentViewModel.CanConnect(dropTarget))
                    {
                        currentViewModel.AddConnection(_draggedTopic, dropTarget);
                    }
                    else
                    {
                        currentViewModel.CancelDrag();
                    }
                }
                else if (dropTarget != null && targetBorder != null && currentViewModel.CanDrop(dropTarget))
                {
                    var borderPos = dropPosition.Y - targetBorder.TranslatePoint(new Point(0, 0), MindMapCanvas).Y;
                    var insertBefore = borderPos < targetBorder.ActualHeight / 2;
                    currentViewModel.CompleteDrop(dropTarget, insertBefore);
                }
                else
                {
                    currentViewModel.CancelDrag();
                }
            }

            // Hide drag adorner and drop indicator
            DragAdorner.Visibility = Visibility.Collapsed;
            DropIndicator.Visibility = Visibility.Collapsed;
        }

        // Clean up
        if (Mouse.Captured != null)
        {
            Mouse.Capture(null);
        }

        _draggedTopic = null;
        _isDragging = false;
        _isConnectionDrag = false;

        if (DataContext is MindMapViewModel viewModel)
        {
            viewModel.DraggedTopic = null;
        }
    }

    private void Canvas_Drop(object sender, DragEventArgs e)
    {
        // Handle external drag/drop if needed
        e.Handled = true;
    }

    private void Canvas_DragOver(object sender, DragEventArgs e)
    {
        if (DataContext is MindMapViewModel viewModel && viewModel.DraggedTopic != null)
        {
            var position = e.GetPosition(MindMapCanvas);
            var hitTestResult = VisualTreeHelper.HitTest(MindMapCanvas, position);
            
            if (hitTestResult?.VisualHit is Border border)
            {
                var target = border.DataContext as TopicViewModel;
                if (target != null && viewModel.CanDrop(target))
                {
                    e.Effects = DragDropEffects.Move;
                    e.Handled = true;
                    return;
                }
            }
        }

        e.Effects = DragDropEffects.None;
        e.Handled = true;
    }

    private void Canvas_DragLeave(object sender, DragEventArgs e)
    {
        // Clean up drag state if needed
    }

    // ==================== Mouse Events ====================

    private void Topic_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is Border border && border.DataContext is TopicViewModel topic)
        {
            // If we're starting a drag from the topic itself, capture it
            if (_draggedTopic == null && DataContext is MindMapViewModel viewModel)
            {
                _draggedTopic = topic;
                _dragStartPoint = e.GetPosition(MindMapCanvas);
                border.CaptureMouse();
                e.Handled = true;
            }
        }
    }

    private void Topic_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        // PreviewMouseMove handles tunneling - we use this to check if drag should start
        if (_draggedTopic != null && Mouse.Captured == sender)
        {
            var currentPosition = e.GetPosition(MindMapCanvas);
            var distance = Point.Subtract(currentPosition, _dragStartPoint).Length;

            if (distance > SystemParameters.MinimumHorizontalDragDistance &&
                distance > SystemParameters.MinimumVerticalDragDistance && !_isDragging)
            {
                _isDragging = true;
                _isConnectionDrag = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
                DragAdorner.Visibility = Visibility.Visible;
                DragAdornerText.Text = _draggedTopic.Content;
                Canvas.SetLeft(DragAdorner, currentPosition.X - 60);
                Canvas.SetTop(DragAdorner, currentPosition.Y - 20);

                // Release mouse capture
                Mouse.Capture(null);
            }
        }
        
        // Handle mouse move for drag adorner positioning
        if (_isDragging)
        {
            var currentPosition = e.GetPosition(MindMapCanvas);
            Canvas.SetLeft(DragAdorner, currentPosition.X - 60);
            Canvas.SetTop(DragAdorner, currentPosition.Y - 20);
        }
    }

    private void Topic_MouseMove(object sender, MouseEventArgs e)
    {
        // Handle mouse move for drag adorner positioning
        if (_isDragging)
        {
            var currentPosition = e.GetPosition(MindMapCanvas);
            Canvas.SetLeft(DragAdorner, currentPosition.X - 60);
            Canvas.SetTop(DragAdorner, currentPosition.Y - 20);
        }
    }

    private void Topic_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        // Select the topic and show context menu
        if (sender is Border border && border.DataContext is TopicViewModel topic)
        {
            if (DataContext is MindMapViewModel viewModel)
            {
                viewModel.SelectedTopic = topic;
            }
        }
        
        e.Handled = false; // Allow context menu to open
    }

    private void Canvas_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        // Right-click on empty canvas - clear selection
        var hitTestResult = VisualTreeHelper.HitTest(MindMapCanvas, e.GetPosition(MindMapCanvas));
        if (!(hitTestResult?.VisualHit is Border))
        {
            if (DataContext is MindMapViewModel viewModel)
            {
                viewModel.SelectedTopic = null;
            }
        }
    }

    private void Topic_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2 && sender is Border border && border.DataContext is TopicViewModel topic)
        {
            if (DataContext is MindMapViewModel viewModel)
            {
                viewModel.StartEditingTopic(topic);
            }
            e.Handled = true;
        }
    }

    private void TextBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (DataContext is MindMapViewModel viewModel)
        {
            viewModel.CommitTopicEdit();
        }
    }

    private void TextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            if (DataContext is MindMapViewModel viewModel)
            {
                viewModel.CommitTopicEdit();
            }
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            if (DataContext is MindMapViewModel viewModel)
            {
                viewModel.CancelTopicEdit();
            }
            e.Handled = true;
        }
    }

    private void MindMapView_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F2 && DataContext is MindMapViewModel viewModel && viewModel.SelectedTopic != null)
        {
            viewModel.StartEditingTopic(viewModel.SelectedTopic);
            e.Handled = true;
        }
    }
}
