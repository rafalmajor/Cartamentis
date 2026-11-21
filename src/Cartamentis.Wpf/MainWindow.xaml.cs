using System.Windows;
using System.Windows.Input;
using Cartamentis.Application.Persistence;
using Cartamentis.Application.Services;
using Cartamentis.Application.ViewModels;
using Cartamentis.Domain.MindMaps;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;

namespace Cartamentis.Wpf;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private const string FileDialogFilter = "Mind map files (*.mindmap.json)|*.mindmap.json|JSON files (*.json)|*.json|All files (*.*)|*.*";

    private string? _currentFilePath;

    public ICommand NewMapCommand { get; }
    public ICommand OpenMapCommand { get; }
    public ICommand SaveMapCommand { get; }
    public ICommand SaveAsMapCommand { get; }
    public ICommand ExitCommand { get; }

    public MainWindow()
    {
        InitializeComponent();

        NewMapCommand = new RelayCommand(NewMap);
        OpenMapCommand = new RelayCommand(OpenMap);
        SaveMapCommand = new RelayCommand(SaveMap);
        SaveAsMapCommand = new RelayCommand(SaveAsMap);
        ExitCommand = new RelayCommand(() => Close());

        // Keyboard shortcuts for the File menu commands
        InputBindings.Add(new KeyBinding(NewMapCommand, Key.N, ModifierKeys.Control));
        InputBindings.Add(new KeyBinding(OpenMapCommand, Key.O, ModifierKeys.Control));
        InputBindings.Add(new KeyBinding(SaveMapCommand, Key.S, ModifierKeys.Control));
        InputBindings.Add(new KeyBinding(SaveAsMapCommand, Key.S, ModifierKeys.Control | ModifierKeys.Shift));
    }

    private App App => (App)System.Windows.Application.Current;

    /// <summary>
    /// Loads a mind map into the editor (used when the map is chosen on the start screen).
    /// </summary>
    public void LoadMindMap(MindMap mindMap, string? filePath) => SetCurrentMindMap(mindMap, filePath);

    private void NewMap()
    {
        SetCurrentMindMap(App.Manager.CreateNew(), filePath: null);
    }

    private void OpenMap()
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

        try
        {
            var mindMap = App.Manager.OpenAsync(dialog.FileName).GetAwaiter().GetResult();
            SetCurrentMindMap(mindMap, dialog.FileName);
        }
        catch (MindMapPersistenceException ex)
        {
            MessageBox.Show(this, ex.Message, "Cannot open mind map", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void SaveMap()
    {
        if (_currentFilePath == null)
        {
            SaveAsMap();
            return;
        }
        SaveTo(_currentFilePath);
    }

    private void SaveAsMap()
    {
        var dialog = new SaveFileDialog
        {
            Filter = FileDialogFilter,
            DefaultExt = ".mindmap.json",
            FileName = "Untitled.mindmap.json",
            Title = "Save mind map as"
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }
        SaveTo(dialog.FileName);
    }

    private void SaveTo(string filePath)
    {
        if (MindMapControl.DataContext is not MindMapViewModel viewModel)
        {
            return;
        }

        try
        {
            App.Persistence.SaveAsync(viewModel.MindMapService.CurrentMindMap, filePath).GetAwaiter().GetResult();
            App.Manager.RecentFiles.Add(filePath);
            _currentFilePath = filePath;
        }
        catch (MindMapPersistenceException ex)
        {
            MessageBox.Show(this, ex.Message, "Cannot save mind map", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void SetCurrentMindMap(MindMap mindMap, string? filePath)
    {
        _currentFilePath = filePath;
        var layoutService = new LayoutService();
        MindMapControl.DataContext = new MindMapViewModel(mindMap, layoutService);
    }
}
