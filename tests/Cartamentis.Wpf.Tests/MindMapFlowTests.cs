using Cartamentis.Application.Persistence;
using Cartamentis.Application.Services;
using Cartamentis.Application.ViewModels;
using Cartamentis.Infrastructure.Persistence;

namespace Cartamentis.Wpf.Tests;

/// <summary>
/// UI-level flow tests for the critical user flows, driving the same components the WPF
/// shell wires up in App.xaml.cs / MainWindow: <see cref="MindMapManager"/> +
/// <see cref="MindMapViewModel"/> + <see cref="JsonMindMapRepository"/> against real files.
/// Flows covered: create -> edit -> save -> reopen, dirty tracking, and autosave recovery.
/// </summary>
public sealed class MindMapFlowTests : IDisposable
{
    private readonly string _tempDir;

    public MindMapFlowTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "CartamentisWpfTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    private (MindMapManager Manager, MindMapViewModel ViewModel) CreateSession(IMindMapRepository repository, string recentFile)
    {
        var manager = new MindMapManager(repository, new RecentFilesService(recentFile));
        var map = manager.CreateNew();
        var viewModel = new MindMapViewModel(map, new LayoutService());
        manager.SetCurrentMap(map, viewModel.MindMapService, filePath: null);
        return (manager, viewModel);
    }

    private string RecentFile(string name) => Path.Combine(_tempDir, name);

    [Fact]
    public async Task Create_Edit_Save_Reopen_PreservesMapState()
    {
        var repository = new JsonMindMapRepository();
        var (manager, viewModel) = CreateSession(repository, RecentFile("recent.json"));

        // "create + edit" through the view model commands, like the UI does
        viewModel.EditingTitle = "Flow Map";
        viewModel.RenameMapCommand.Execute(null);
        viewModel.AddChildCommand.Execute(null);
        viewModel.SelectedTopic!.Content = "Child A";
        viewModel.AddChildCommand.Execute(null);
        viewModel.SelectedTopic!.Content = "Grandchild B";

        Assert.True(manager.IsDirty);

        // "save" (Save As equivalent: assign path, then save)
        var filePath = Path.Combine(_tempDir, "flow.mindmap.json");
        manager.AssignFilePath(filePath);
        await manager.SaveCurrentAsync();

        Assert.False(manager.IsDirty);
        Assert.True(File.Exists(filePath));

        // "reopen" in a fresh session, like the app does on startup
        var manager2 = new MindMapManager(repository, new RecentFilesService(RecentFile("recent2.json")));
        var loaded = await manager2.OpenAsync(filePath);
        var reopenedViewModel = new MindMapViewModel(loaded, new LayoutService());

        Assert.Equal("Flow Map", loaded.Title);
        Assert.Equal("Flow Map", reopenedViewModel.Title);
        var child = loaded.Root.Children.Single();
        Assert.Equal("Child A", child.Content);
        var grandchild = child.Children.Single();
        Assert.Equal("Grandchild B", grandchild.Content);
        Assert.Contains(filePath, manager2.RecentFiles.GetAll());
    }

    [Fact]
    public async Task Edit_AfterSave_MarksDirty_AndAutosave_AllowsRecovery()
    {
        var repository = new JsonMindMapRepository();
        var filePath = Path.Combine(_tempDir, "recover.mindmap.json");
        var (manager, viewModel) = CreateSession(repository, RecentFile("recent.json"));
        manager.AssignFilePath(filePath);
        await manager.SaveCurrentAsync();
        Assert.False(manager.IsDirty);

        // edit without saving -> dirty + autosave (what the 30s timer does)
        viewModel.AddChildCommand.Execute(null);
        viewModel.SelectedTopic!.Content = "Unsaved idea";
        Assert.True(manager.IsDirty);

        await manager.AutosaveCurrentAsync();
        Assert.True(await manager.HasRecoverableAutosaveAsync(filePath));

        // simulate app restart: open with recovery picks the newer autosave
        var manager2 = new MindMapManager(repository, new RecentFilesService(RecentFile("recent2.json")));
        var result = await manager2.OpenWithRecoveryAsync(filePath);

        Assert.True(result.RecoveredFromAutosave);
        Assert.Equal(filePath, result.FilePath);
        var recoveredChild = result.MindMap.Root.Children.Single();
        Assert.Equal("Unsaved idea", recoveredChild.Content);
    }

    [Fact]
    public async Task Save_AfterAutosave_RemovesRecoverableAutosave()
    {
        var repository = new JsonMindMapRepository();
        var filePath = Path.Combine(_tempDir, "clean.mindmap.json");
        var (manager, viewModel) = CreateSession(repository, RecentFile("recent.json"));
        manager.AssignFilePath(filePath);
        await manager.SaveCurrentAsync();

        viewModel.AddChildCommand.Execute(null);
        await manager.AutosaveCurrentAsync();
        Assert.True(await manager.HasRecoverableAutosaveAsync(filePath));

        await manager.SaveCurrentAsync();

        Assert.False(await manager.HasRecoverableAutosaveAsync(filePath));
        Assert.False(manager.IsDirty);
    }

    [Fact]
    public async Task Open_MissingFile_ThrowsPersistenceException()
    {
        var manager = new MindMapManager(new JsonMindMapRepository(), new RecentFilesService(RecentFile("recent.json")));

        await Assert.ThrowsAsync<MindMapPersistenceException>(
            () => manager.OpenAsync(Path.Combine(_tempDir, "missing.mindmap.json")));
    }
}
