namespace Cartamentis.Application.Services;

/// <summary>
/// Builds the application window title from the current map state.
/// Kept out of the WPF layer so the formatting is unit-testable.
/// </summary>
public static class WindowTitleFormatter
{
    public const string AppName = "Cartamentis";
    public const string DefaultTitle = "Untitled Map";
    public const string UnsavedSuffix = "(unsaved)";
    public const string DirtyMarker = "●";

    /// <summary>
    /// Builds the window title, e.g. "Cartamentis - map.mindmap.json - My Map ●"
    /// or, when the map was never saved, "Cartamentis - My Map (unsaved)".
    /// </summary>
    public static string Build(string? mapTitle, string? filePath, bool isDirty)
    {
        var title = string.IsNullOrWhiteSpace(mapTitle) ? DefaultTitle : mapTitle;

        string core;
        if (!string.IsNullOrWhiteSpace(filePath))
        {
            var fileName = Path.GetFileName(filePath);
            core = $"{AppName} - {fileName} - {title}";
        }
        else
        {
            core = $"{AppName} - {title} {UnsavedSuffix}";
        }

        return isDirty ? $"{core} {DirtyMarker}" : core;
    }
}
