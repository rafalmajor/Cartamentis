using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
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
    private static readonly TimeSpan AutosaveInterval = TimeSpan.FromSeconds(30);

    private string? _currentFilePath;
    private readonly DispatcherTimer _autosaveTimer;

    public MainWindow()
    {
        InitializeComponent();

        NewMapCommand = new RelayCommand(NewMap);
        OpenMapCommand = new RelayCommand(OpenMap);
        SaveMapCommand = new RelayCommand(SaveMap);
        SaveAsMapCommand = new RelayCommand(SaveAsMap);
        ExportMarkdownCommand = new RelayCommand(() => ExportTo("markdown"));
        ExportTextCommand = new RelayCommand(() => ExportTo("text"));
        FontLargerCommand = new RelayCommand(() => ChangeFontScale(0.25));
        FontSmallerCommand = new RelayCommand(() => ChangeFontScale(-0.25));
        FontResetCommand = new RelayCommand(() => App.SetFontSizeScale(AppSettings.DefaultFontSizeScale));
        HelpCommand = new RelayCommand(ShowHelp);
        ExitCommand = new RelayCommand(() => Close());

        // Keyboard shortcuts for the File menu commands
        InputBindings.Add(new KeyBinding(NewMapCommand, Key.N, ModifierKeys.Control));
        InputBindings.Add(new KeyBinding(OpenMapCommand, Key.O, ModifierKeys.Control));
        InputBindings.Add(new KeyBinding(SaveMapCommand, Key.S, ModifierKeys.Control));
        InputBindings.Add(new KeyBinding(SaveAsMapCommand, Key.S, ModifierKeys.Control | ModifierKeys.Shift));
        InputBindings.Add(new KeyBinding(HelpCommand, new KeyGesture(Key.F1)));

        // Periodic autosave of unsaved changes
        _autosaveTimer = new DispatcherTimer { Interval = AutosaveInterval };
        _autosaveTimer.Tick += async (_, _) => await AutosaveTickAsync();
        _autosaveTimer.Start();

        App.Manager.DirtyChanged += (_, _) => UpdateWindowTitle();
        UpdateWindowTitle();
        ThemeLightItem.IsChecked = App.Settings.Theme == AppTheme.Light;
        ThemeDarkItem.IsChecked = App.Settings.Theme == AppTheme.Dark;
    }

    public static readonly DependencyProperty WindowTitleProperty =
        DependencyProperty.Register(nameof(WindowTitle), typeof(string), typeof(MainWindow),
            new PropertyMetadata("Cartamentis - Mind Map"));

    /// <summary>Window title including the unsaved-changes marker (●) when the map is dirty.</summary>
    public string WindowTitle
    {
        get => (string)GetValue(WindowTitleProperty);
        set => SetValue(WindowTitleProperty, value);
    }

    public ICommand NewMapCommand { get; }
    public ICommand OpenMapCommand { get; }
    public ICommand SaveMapCommand { get; }
    public ICommand SaveAsMapCommand { get; }
    public ICommand ExportMarkdownCommand { get; }
    public ICommand ExportTextCommand { get; }
    public ICommand FontLargerCommand { get; }
    public ICommand FontSmallerCommand { get; }
    public ICommand FontResetCommand { get; }
    public ICommand HelpCommand { get; }
    public ICommand ExitCommand { get; }

    private App App => (App)System.Windows.Application.Current;

    /// <summary>
    /// Loads a mind map into the editor (used when the map is chosen on the start screen).
    /// </summary>
    public void LoadMindMap(MindMap mindMap, string? filePath, bool recoveredFromAutosave = false)
        => SetCurrentMindMap(mindMap, filePath, recoveredFromAutosave);

    private void NewMap()
    {
        if (!ConfirmUnsavedChanges())
        {
            return;
        }
        SetCurrentMindMap(App.Manager.CreateNew(), filePath: null);
    }

    private void OpenMap()
    {
        if (!ConfirmUnsavedChanges())
        {
            return;
        }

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

    private void OpenFile(string path)
    {
        try
        {
            var result = App.Manager.OpenWithRecoveryAsync(path).GetAwaiter().GetResult();
            var recovered = result.RecoveredFromAutosave;
            if (recovered)
            {
                var answer = MessageBox.Show(this,
                    "Found unsaved changes from a previous session (autosave is newer than the file). Recover them?",
                    "Recover autosave",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);
                if (answer != MessageBoxResult.Yes)
                {
                    result = new OpenMapResult(App.Manager.OpenAsync(path).GetAwaiter().GetResult(), path, false);
                    recovered = false;
                }
            }
            SetCurrentMindMap(result.MindMap, result.FilePath, recovered);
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
        try
        {
            if (_currentFilePath == null)
            {
                App.Manager.AssignFilePath(filePath);
            }
            App.Manager.SaveCurrentAsync().GetAwaiter().GetResult();
            _currentFilePath = filePath;
            UpdateWindowTitle();
        }
        catch (MindMapPersistenceException ex)
        {
            MessageBox.Show(this, ex.Message, "Cannot save mind map", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(this, ex.Message, "Cannot save mind map", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ChangeFontScale(double delta)
        => App.SetFontSizeScale(App.Settings.FontSizeScale + delta);

    private void ShowHelp()
    {
        var help = new HelpWindow { Owner = this };
        help.Show();
    }

    private void ThemeMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.MenuItem item || item.Tag is not string themeName)
        {
            return;
        }

        if (Enum.TryParse<AppTheme>(themeName, out var theme))
        {
            App.SetTheme(theme);
        }

        ThemeLightItem.IsChecked = App.Settings.Theme == AppTheme.Light;
        ThemeDarkItem.IsChecked = App.Settings.Theme == AppTheme.Dark;
    }

    /// <summary>
    /// Exports the current map to a Markdown or plain-text file. Export is read-only:
    /// it does not change the dirty flag or trigger autosave.
    /// </summary>
    private void ExportTo(string format)
    {
        var map = App.Manager.CurrentMap;
        if (map == null)
        {
            return;
        }

        var isMarkdown = format == "markdown";
        var dialog = new SaveFileDialog
        {
            Filter = isMarkdown ? "Markdown files (*.md)|*.md|All files (*.*)|*.*" : "Text files (*.txt)|*.txt|All files (*.*)|*.*",
            DefaultExt = isMarkdown ? ".md" : ".txt",
            FileName = (map.Title ?? "Untitled Map") + (isMarkdown ? ".md" : ".txt"),
            Title = isMarkdown ? "Export mind map as Markdown" : "Export mind map as plain text"
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            var content = isMarkdown ? MindMapExporter.ToMarkdown(map) : MindMapExporter.ToPlainText(map);
            System.IO.File.WriteAllText(dialog.FileName, content);
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, ex.Message, "Cannot export mind map", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// Asks the user what to do with unsaved changes (save / discard / cancel).
    /// Returns false when the action should be aborted (cancel, or save failed/was cancelled).
    /// </summary>
    private bool ConfirmUnsavedChanges()
    {
        if (!App.Manager.IsDirty)
        {
            return true;
        }

        var name = _currentFilePath ?? App.Manager.CurrentMap?.Title ?? "Untitled Map";
        var result = MessageBox.Show(this,
            $"Save changes to '{name}' before continuing?",
            "Unsaved changes",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Warning);
        return result switch
        {
            MessageBoxResult.Yes => SaveAndCheck(),
            MessageBoxResult.No => true,
            _ => false,
        };

        bool SaveAndCheck()
        {
            SaveMap();
            return !App.Manager.IsDirty;
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!ConfirmUnsavedChanges())
        {
            e.Cancel = true;
        }
        base.OnClosing(e);
    }

    private async Task AutosaveTickAsync()
    {
        if (!App.Manager.IsDirty || App.Manager.CurrentMap == null)
        {
            return;
        }

        try
        {
            await App.Manager.AutosaveCurrentAsync();
        }
        catch (Exception ex)
        {
            // Autosave is best-effort; never crash the app because of it.
            System.Diagnostics.Debug.WriteLine($"Autosave failed: {ex.Message}");
        }
    }

    private void UpdateWindowTitle()
    {
        var title = (MindMapControl.DataContext as MindMapViewModel)?.Title;
        var filePath = _currentFilePath ?? App.Manager.CurrentFilePath;
        WindowTitle = WindowTitleFormatter.Build(title, filePath, App.Manager.IsDirty);
    }

    private void SetCurrentMindMap(MindMap mindMap, string? filePath, bool recoveredFromAutosave = false)
    {
        _currentFilePath = filePath;
        var layoutService = new LayoutService();
        var viewModel = new MindMapViewModel(mindMap, layoutService);
        MindMapControl.DataContext = viewModel;
        App.Manager.SetCurrentMap(mindMap, viewModel.MindMapService, filePath, markDirty: recoveredFromAutosave);
        viewModel.PropertyChanged += (_, e) =>
        {
            if (string.IsNullOrEmpty(e.PropertyName) || e.PropertyName == nameof(MindMapViewModel.Title))
            {
                UpdateWindowTitle();
            }
        };
        UpdateWindowTitle();
    }
}
