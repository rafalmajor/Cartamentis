using System.Windows;
using Cartamentis.Application.Services;
using Cartamentis.Infrastructure.Persistence;

namespace Cartamentis.Wpf;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : System.Windows.Application
{
    /// <summary>
    /// Persistence service shared with the main window for save/load operations.
    /// </summary>
    public MindMapPersistenceService Persistence { get; private set; } = null!;

    /// <summary>
    /// Manager for new/open/delete mind map operations incl. the recent files list.
    /// </summary>
    public MindMapManager Manager { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var repository = new JsonMindMapRepository();
        Persistence = new MindMapPersistenceService(repository);
        Manager = new MindMapManager(repository, new RecentFilesService());

        // Show the start screen first; the main window opens once a map is chosen.
        // (The window is created here, so StartupUri is intentionally not set in App.xaml.)
        var startWindow = new StartWindow(Manager);
        startWindow.MapOpened += (mindMap, filePath) =>
        {
            var mainWindow = new MainWindow();
            mainWindow.LoadMindMap(mindMap, filePath);
            mainWindow.Show();
            startWindow.Close();
        };
        startWindow.Show();
    }
}
