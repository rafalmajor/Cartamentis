namespace Cartamentis.Wpf;

/// <summary>
/// A single keyboard shortcut shown in the help window and (via gesture text) in menus.
/// </summary>
public sealed record ShortcutEntry(string Gesture, string Description);

/// <summary>
/// Single source of truth for keyboard shortcuts: menu <c>InputGestureText</c> values
/// reference the constants via <c>x:Static</c>, and the help window lists <see cref="All"/>.
/// </summary>
public static class ShortcutCatalog
{
    public const string NewMapGesture = "Ctrl+N";
    public const string OpenMapGesture = "Ctrl+O";
    public const string SaveMapGesture = "Ctrl+S";
    public const string SaveAsMapGesture = "Ctrl+Shift+S";
    public const string ExitGesture = "Alt+F4";
    public const string UndoGesture = "Ctrl+Z";
    public const string RedoGesture = "Ctrl+Y";
    public const string ZoomInGesture = "Ctrl++";
    public const string ZoomOutGesture = "Ctrl+-";
    public const string ResetZoomGesture = "Ctrl+0";
    public const string HelpGesture = "F1";
    public const string CreateConnectionGesture = "Ctrl+Drag";

    public static IReadOnlyList<ShortcutEntry> All { get; } = new[]
    {
        new ShortcutEntry(NewMapGesture, "New mind map"),
        new ShortcutEntry(OpenMapGesture, "Open mind map..."),
        new ShortcutEntry(SaveMapGesture, "Save"),
        new ShortcutEntry(SaveAsMapGesture, "Save as..."),
        new ShortcutEntry("Ctrl+Enter / Insert", "Add child topic"),
        new ShortcutEntry("Ctrl+Shift+Enter", "Add sibling topic"),
        new ShortcutEntry("F2", "Rename selected topic"),
        new ShortcutEntry("Delete", "Remove leaf topic"),
        new ShortcutEntry("Ctrl+Delete", "Remove topic with its subtree"),
        new ShortcutEntry("Tab", "Demote topic (make it a child)"),
        new ShortcutEntry("Shift+Tab", "Promote topic (move up a level)"),
        new ShortcutEntry("Ctrl+D", "Clone subtree"),
        new ShortcutEntry("Home", "Select root topic"),
        new ShortcutEntry("Arrow keys", "Navigate between topics"),
        new ShortcutEntry(UndoGesture, "Undo"),
        new ShortcutEntry(RedoGesture + " / Ctrl+Shift+Z", "Redo"),
        new ShortcutEntry(ZoomInGesture, "Zoom in"),
        new ShortcutEntry(ZoomOutGesture, "Zoom out"),
        new ShortcutEntry(ResetZoomGesture, "Reset zoom"),
        new ShortcutEntry(CreateConnectionGesture + " node onto another", "Create connection between topics"),
        new ShortcutEntry(HelpGesture, "Show this help"),
        new ShortcutEntry(ExitGesture, "Exit"),
    };
}
