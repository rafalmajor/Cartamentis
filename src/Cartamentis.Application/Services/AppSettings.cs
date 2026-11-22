namespace Cartamentis.Application.Services;

/// <summary>
/// User-configurable application settings. Persisted outside the domain layer.
/// </summary>
public sealed class AppSettings
{
    public const double MinFontSizeScale = 0.75;
    public const double MaxFontSizeScale = 2.0;
    public const double DefaultFontSizeScale = 1.0;

    private double _fontSizeScale = DefaultFontSizeScale;

    /// <summary>
    /// Gets or sets the UI color theme. Defaults to <see cref="AppTheme.Light"/>.
    /// </summary>
    public AppTheme Theme { get; set; } = AppTheme.Light;

    /// <summary>
    /// Gets or sets the font size scale for mind map nodes.
    /// Values are clamped to [<see cref="MinFontSizeScale"/>, <see cref="MaxFontSizeScale"/>];
    /// NaN falls back to <see cref="DefaultFontSizeScale"/>.
    /// </summary>
    public double FontSizeScale
    {
        get => _fontSizeScale;
        set => _fontSizeScale = ClampFontSizeScale(value);
    }

    /// <summary>
    /// Clamps a font size scale into the allowed range.
    /// </summary>
    public static double ClampFontSizeScale(double value)
        => double.IsNaN(value) ? DefaultFontSizeScale : Math.Clamp(value, MinFontSizeScale, MaxFontSizeScale);

    /// <summary>
    /// Returns a new instance with default values.
    /// </summary>
    public static AppSettings Default() => new();
}
