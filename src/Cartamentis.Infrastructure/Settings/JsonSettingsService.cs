using System.Text.Json;
using Cartamentis.Application.Services;

namespace Cartamentis.Infrastructure.Settings;

/// <summary>
/// Persists <see cref="AppSettings"/> as JSON in the user's AppData folder
/// (<c>%AppData%/Cartamentis/settings.json</c> by default). Missing or corrupt
/// files fall back to defaults instead of crashing.
/// </summary>
public sealed class JsonSettingsService : ISettingsService
{
    private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = true };

    private readonly string _filePath;

    public JsonSettingsService(string? filePath = null)
    {
        _filePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Cartamentis",
            "settings.json");
    }

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                return AppSettings.Default();
            }

            var dto = JsonSerializer.Deserialize<SettingsDto>(File.ReadAllText(_filePath));
            if (dto == null)
            {
                return AppSettings.Default();
            }

            return new AppSettings
            {
                Theme = Enum.TryParse<AppTheme>(dto.Theme, ignoreCase: true, out var theme) ? theme : AppTheme.Light,
                FontSizeScale = dto.FontSizeScale
            };
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return AppSettings.Default();
        }
    }

    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var dto = new SettingsDto
        {
            Theme = settings.Theme.ToString(),
            FontSizeScale = settings.FontSizeScale
        };

        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(_filePath, JsonSerializer.Serialize(dto, SerializerOptions));
    }

    private sealed class SettingsDto
    {
        public string? Theme { get; set; }
        public double FontSizeScale { get; set; } = AppSettings.DefaultFontSizeScale;
    }
}
