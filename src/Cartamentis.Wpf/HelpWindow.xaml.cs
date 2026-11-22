using System.Windows;

namespace Cartamentis.Wpf;

/// <summary>
/// Help window (F1) listing all keyboard shortcuts from the single <see cref="ShortcutCatalog"/> source.
/// </summary>
public partial class HelpWindow : Window
{
    public HelpWindow()
    {
        InitializeComponent();
        DataContext = ShortcutCatalog.All;
    }
}
