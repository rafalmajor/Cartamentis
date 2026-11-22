using Cartamentis.Application.Services;
using Cartamentis.Infrastructure.Settings;

namespace Cartamentis.Infrastructure.Tests.Settings;

public sealed class JsonSettingsServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _settingsFile;

    public JsonSettingsServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "CartamentisSettingsTests", Guid.NewGuid().ToString("N"));
        _settingsFile = Path.Combine(_tempDir, "settings.json");
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [Fact]
    public void Load_MissingFile_ReturnsDefaults()
    {
        var service = new JsonSettingsService(_settingsFile);

        var settings = service.Load();

        Assert.Equal(AppTheme.Light, settings.Theme);
        Assert.Equal(AppSettings.DefaultFontSizeScale, settings.FontSizeScale);
    }

    [Fact]
    public void Save_ThenLoad_RoundTripsValues()
    {
        var service = new JsonSettingsService(_settingsFile);
        var settings = new AppSettings { Theme = AppTheme.Dark, FontSizeScale = 1.5 };

        service.Save(settings);
        var loaded = service.Load();

        Assert.Equal(AppTheme.Dark, loaded.Theme);
        Assert.Equal(1.5, loaded.FontSizeScale);
    }

    [Fact]
    public void Save_CreatesDirectoryWhenMissing()
    {
        var nested = Path.Combine(_tempDir, "sub", "dir", "settings.json");
        var service = new JsonSettingsService(nested);

        service.Save(new AppSettings { Theme = AppTheme.Dark });

        Assert.True(File.Exists(nested));
    }

    [Fact]
    public void Load_CorruptJson_ReturnsDefaults()
    {
        Directory.CreateDirectory(_tempDir);
        File.WriteAllText(_settingsFile, "{ this is not valid json !!!");
        var service = new JsonSettingsService(_settingsFile);

        var settings = service.Load();

        Assert.Equal(AppTheme.Light, settings.Theme);
        Assert.Equal(AppSettings.DefaultFontSizeScale, settings.FontSizeScale);
    }

    [Fact]
    public void Load_UnknownThemeValue_FallsBackToLight()
    {
        Directory.CreateDirectory(_tempDir);
        File.WriteAllText(_settingsFile, """{"Theme":"Blue","FontSizeScale":1.0}""");
        var service = new JsonSettingsService(_settingsFile);

        var settings = service.Load();

        Assert.Equal(AppTheme.Light, settings.Theme);
    }

    [Fact]
    public void Load_OutOfRangeFontSizeScale_IsClamped()
    {
        Directory.CreateDirectory(_tempDir);
        File.WriteAllText(_settingsFile, """{"Theme":"Dark","FontSizeScale":99.0}""");
        var service = new JsonSettingsService(_settingsFile);

        var settings = service.Load();

        Assert.Equal(AppTheme.Dark, settings.Theme);
        Assert.Equal(AppSettings.MaxFontSizeScale, settings.FontSizeScale);
    }
}
