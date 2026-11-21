using Cartamentis.Application.Services;

namespace Cartamentis.Application.Tests.Services;

/// <summary>
/// Tests for <see cref="RecentFilesService"/> using an isolated temp storage file.
/// </summary>
public sealed class RecentFilesServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _storageFile;

    public RecentFilesServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "CartamentisTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _storageFile = Path.Combine(_tempDir, "recent.json");
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [Fact]
    public void GetAll_WhenStorageFileMissing_ReturnsEmpty()
    {
        var service = new RecentFilesService(_storageFile);

        Assert.Empty(service.GetAll());
    }

    [Fact]
    public void GetAll_WhenStorageFileCorrupt_ReturnsEmpty()
    {
        File.WriteAllText(_storageFile, "{ not json !");

        var service = new RecentFilesService(_storageFile);

        Assert.Empty(service.GetAll());
    }

    [Fact]
    public void Add_NewPath_IsAddedToFront()
    {
        var service = new RecentFilesService(_storageFile);

        service.Add(@"C:\maps\a.json");
        service.Add(@"C:\maps\b.json");

        Assert.Equal(new[] { @"C:\maps\b.json", @"C:\maps\a.json" }, service.GetAll());
    }

    [Fact]
    public void Add_ExistingPath_MovesToFrontWithoutDuplicate()
    {
        var service = new RecentFilesService(_storageFile);
        service.Add(@"C:\maps\a.json");
        service.Add(@"C:\maps\b.json");

        service.Add(@"C:\maps\a.json");

        Assert.Equal(new[] { @"C:\maps\a.json", @"C:\maps\b.json" }, service.GetAll());
    }

    [Fact]
    public void Add_MoreThanMax_KeepsOnlyMostRecentEntries()
    {
        var service = new RecentFilesService(_storageFile);

        for (var i = 0; i < RecentFilesService.MaxEntries + 5; i++)
        {
            service.Add($@"C:\maps\{i}.json");
        }

        var all = service.GetAll();
        Assert.Equal(RecentFilesService.MaxEntries, all.Count);
        Assert.Equal(@"C:\maps\14.json", all[0]);
        Assert.DoesNotContain(@"C:\maps\0.json", all);
    }

    [Fact]
    public void Remove_ExistingPath_RemovesEntry()
    {
        var service = new RecentFilesService(_storageFile);
        service.Add(@"C:\maps\a.json");
        service.Add(@"C:\maps\b.json");

        service.Remove(@"C:\maps\a.json");

        Assert.Equal(new[] { @"C:\maps\b.json" }, service.GetAll());
    }

    [Fact]
    public void Remove_UnknownPath_KeepsListUnchanged()
    {
        var service = new RecentFilesService(_storageFile);
        service.Add(@"C:\maps\a.json");

        service.Remove(@"C:\maps\zzz.json");

        Assert.Equal(new[] { @"C:\maps\a.json" }, service.GetAll());
    }

    [Fact]
    public void Entries_PersistAcrossServiceInstances()
    {
        var service = new RecentFilesService(_storageFile);
        service.Add(@"C:\maps\a.json");
        service.Add(@"C:\maps\b.json");

        var reloaded = new RecentFilesService(_storageFile);

        Assert.Equal(new[] { @"C:\maps\b.json", @"C:\maps\a.json" }, reloaded.GetAll());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Add_EmptyPath_ThrowsArgumentException(string path)
    {
        var service = new RecentFilesService(_storageFile);

        Assert.Throws<ArgumentException>(() => service.Add(path));
    }
}
