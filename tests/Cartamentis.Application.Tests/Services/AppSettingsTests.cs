using Cartamentis.Application.Services;

namespace Cartamentis.Application.Tests.Services;

public class AppSettingsTests
{
    [Fact]
    public void Default_HasLightThemeAndScaleOne()
    {
        var settings = AppSettings.Default();

        Assert.Equal(AppTheme.Light, settings.Theme);
        Assert.Equal(AppSettings.DefaultFontSizeScale, settings.FontSizeScale);
    }

    [Fact]
    public void FontSizeScale_BelowMinimum_IsClampedToMinimum()
    {
        var settings = new AppSettings { FontSizeScale = 0.1 };

        Assert.Equal(AppSettings.MinFontSizeScale, settings.FontSizeScale);
    }

    [Fact]
    public void FontSizeScale_AboveMaximum_IsClampedToMaximum()
    {
        var settings = new AppSettings { FontSizeScale = 10.0 };

        Assert.Equal(AppSettings.MaxFontSizeScale, settings.FontSizeScale);
    }

    [Fact]
    public void FontSizeScale_WithinRange_IsKept()
    {
        var settings = new AppSettings { FontSizeScale = 1.5 };

        Assert.Equal(1.5, settings.FontSizeScale);
    }

    [Fact]
    public void FontSizeScale_NaN_FallsBackToDefault()
    {
        var settings = new AppSettings { FontSizeScale = double.NaN };

        Assert.Equal(AppSettings.DefaultFontSizeScale, settings.FontSizeScale);
    }

    [Theory]
    [InlineData(0.0, AppSettings.MinFontSizeScale)]
    [InlineData(0.75, 0.75)]
    [InlineData(1.0, 1.0)]
    [InlineData(2.0, 2.0)]
    [InlineData(5.0, AppSettings.MaxFontSizeScale)]
    public void ClampFontSizeScale_ClampsToAllowedRange(double value, double expected)
    {
        Assert.Equal(expected, AppSettings.ClampFontSizeScale(value));
    }

    [Fact]
    public void AppTheme_OffersLightAndDark()
    {
        var values = Enum.GetValues<AppTheme>();

        Assert.Contains(AppTheme.Light, values);
        Assert.Contains(AppTheme.Dark, values);
    }
}
