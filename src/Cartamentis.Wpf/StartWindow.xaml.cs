using System.Windows;
using System.Windows.Input;
using Cartamentis.Application.Persistence;
using Cartamentis.Application.Services;
using Cartamentis.Domain.MindMaps;
using Microsoft.Win32;

namespace Cartamentis.Wpf;

/// <summary>
/// Start screen: shows recently used mind maps and offers New / Open / Delete.
/// Raises <see cref="MapOpened"/> when the user picks a map to work on.
/// </summary>
public partial class StartWindow : Window
{
    private const string FileDialogFilter = "Mind map files (*.mindmap.json)|*.mindmap.json|JSON files (*.json)|*.json|All files (*.*)|*.*";

    private readonly MindMapManager _manager;

    /// <summary>Raised with the mind map to open and its file path (null for a new map).</summary>
    public event Action<MindMap, string?>? MapOpened;

    public StartWindow(MindMapManager manager)
    {
        InitializeComponent();
        _manager = manager ?? throw new ArgumentNullException(nameof(manager));
        RefreshRecent();
    }

    private void RefreshRecent()
    {
        RecentListBox.ItemsSource = null;
        RecentListBox.ItemsSource = _manager.RecentFiles.GetAll();
    }

    private void New_Click(object sender, RoutedEventArgs e)
    {
        MapOpened?.Invoke(_manager.CreateNew(), null);
    }

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = FileDialogFilter,
            Title = "Open mind map"
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }
        OpenFile(dialog.FileName);
    }

    private void RecentListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (RecentListBox.SelectedItem is string path)
        {
            OpenFile(path);
        }
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (RecentListBox.SelectedItem is not string path)
        {
            return;
        }

        var result = MessageBox.Show(this,
            $"Delete the file and remove it from the list?\n\n{path}",
            "Delete mind map",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            _manager.DeleteAsync(path).GetAwaiter().GetResult();
        }
        catch (MindMapPersistenceException ex)
        {
            MessageBox.Show(this, ex.Message, "Cannot delete mind map", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        RefreshRecent();
    }

    private void OpenFile(string path)
    {
        try
        {
            var mindMap = _manager.OpenAsync(path).GetAwaiter().GetResult();
            MapOpened?.Invoke(mindMap, path);
        }
        catch (MindMapPersistenceException ex)
        {
            MessageBox.Show(this, ex.Message, "Cannot open mind map", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
