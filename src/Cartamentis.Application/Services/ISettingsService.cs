namespace Cartamentis.Application.Services;

/// <summary>
/// Provides loading and saving of <see cref="AppSettings"/>.
/// </summary>
public interface ISettingsService
{
    /// <summary>
    /// Loads the persisted settings, or defaults when none exist or the store is unreadable.
    /// </summary>
    AppSettings Load();

    /// <summary>
    /// Persists the given settings.
    /// </summary>
    void Save(AppSettings settings);
}
