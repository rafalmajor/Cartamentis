using System.Windows;
using Cartamentis.Application.Services;
using Cartamentis.Infrastructure.Persistence;
using Cartamentis.Infrastructure.Settings;

namespace Cartamentis.Wpf;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : System.Windows.Application
{
    /// <summary>Base font size of mind map nodes at 100% scale.</summary>
    public const double BaseTopicFontSize = 12.0;

    /// <summary>
    /// Persistence service shared with the main window for save/load operations.
    /// </summary>
    public MindMapPersistenceService Persistence { get; private set; } = null!;

    /// <summary>
    /// Manager for new/open/delete mind map operations incl. the recent files list.
    /// </summary>
    public MindMapManager Manager { get; private set; } = null!;

    /// <summary>
    /// Settings service used to persist user preferences.
    /// </summary>
    public ISettingsService SettingsService { get; private set; } = null!;

    /// <summary>
    /// Currently active user settings.
    /// </summary>
    public AppSettings Settings { get; private set; } = AppSettings.Default();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        SettingsService = new JsonSettingsService();
        Settings = SettingsService.Load();
        ApplyTheme(Settings.Theme);
        ApplyFontSizeScale(Settings.FontSizeScale);

        // Surface unhandled UI exceptions instead of silently terminating the app.
        DispatcherUnhandledException += (sender, args) =>
        {
            System.Diagnostics.Debug.WriteLine(args.Exception);
            MessageBox.Show(
                "An unexpected error occurred:\n\n" + args.Exception.Message,
                "Cartamentis - Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            args.Handled = true;
        };

        var repository = new JsonMindMapRepository();
        Persistence = new MindMapPersistenceService(repository);
        Manager = new MindMapManager(repository, new RecentFilesService());

        // Show the start screen first; the main window opens once a map is chosen.
        // (The window is created here, so StartupUri is intentionally not set in App.xaml.)
        var startWindow = new StartWindow(Manager);
        startWindow.MapOpened += (mindMap, filePath, recoveredFromAutosave) =>
        {
            var mainWindow = new MainWindow();
            mainWindow.LoadMindMap(mindMap, filePath, recoveredFromAutosave);
            mainWindow.Show();
            startWindow.Close();
        };
        startWindow.Show();
    }

    /// <summary>
    /// Applies the given theme by swapping the theme resource dictionary.
    /// </summary>
    public void ApplyTheme(AppTheme theme)
    {
        var themeDictionary = new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/Themes/{theme}Theme.xaml")
        };

        var existing = Resources.MergedDictionaries
            .FirstOrDefault(d => d.Source?.OriginalString.Contains("/Themes/", StringComparison.OrdinalIgnoreCase) == true);
        if (existing != null)
        {
            Resources.MergedDictionaries.Remove(existing);
        }

        Resources.MergedDictionaries.Add(themeDictionary);
    }

    /// <summary>
    /// Applies the font size scale to the <c>TopicFontSize</c> resource used by node styles.
    /// </summary>
    public void ApplyFontSizeScale(double scale)
    {
        Resources["TopicFontSize"] = BaseTopicFontSize * AppSettings.ClampFontSizeScale(scale);
    }

    /// <summary>
    /// Changes the theme, applies it immediately, and persists it.
    /// </summary>
    public void SetTheme(AppTheme theme)
    {
        Settings.Theme = theme;
        ApplyTheme(theme);
        SettingsService.Save(Settings);
    }

    /// <summary>
    /// Changes the font size scale, applies it immediately, and persists it.
    /// </summary>
    public void SetFontSizeScale(double scale)
    {
        Settings.FontSizeScale = scale;
        ApplyFontSizeScale(scale);
        SettingsService.Save(Settings);
    }
}
