using AudioBookGenerator.App.Views;
using AudioBookGenerator.ViewModels.Audiobooks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;

namespace AudioBookGenerator.App.Tests;

/// <summary>The theme, the accent color and the window tint.</summary>
public sealed class ThemingTests
{
    private static Application App => Application.Current!;

    private static Color AccentButton()
    {
        Assert.True(App.TryGetResource("AccentButtonBackground", ThemeVariant.Light, out object? value));
        return Assert.IsAssignableFrom<ISolidColorBrush>(value).Color;
    }

    [AvaloniaFact]
    public void A_custom_accent_color_replaces_the_OS_color_until_it_is_removed()
    {
        Color before = AccentButton();

        AppTheming.SetAccent(App, Color.Parse("#E74856"));
        Color custom = AccentButton();
        AppTheming.SetAccent(App, accent: null);

        Assert.NotEqual(before, custom);
        Assert.Equal(before, AccentButton());
    }

    [AvaloniaFact]
    public async Task The_settings_apply_at_once()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        Color before = AccentButton();
        AppTheming.Follow(App, test.Main.Settings);

        test.Main.Settings.ThemeIndex = 2;
        test.Main.Settings.PickAccentCommand.Execute("#E74856");

        Assert.Equal(ThemeVariant.Dark, test.Window.ActualThemeVariant);
        Assert.NotEqual(before, AccentButton());

        test.Main.Settings.UseSystemAccent = true;
        test.Main.Settings.ThemeIndex = 0;
        Assert.Equal(before, AccentButton());
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public async Task A_window_without_transparency_effects_is_solid_in_the_color_of_the_theme(string theme)
    {
        using TestWindow test = await TestWindow.OpenAsync();

        test.Window.RequestedThemeVariant = theme == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        TestWindow.Settle();

        Assert.Contains("solid", test.Window.Classes);
        Assert.Equal(test.Window.FindResource(test.Window.ActualThemeVariant, "WindowFallbackBrush"), test.Window.Background);
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public async Task Characters_with_a_voice_have_different_colors_which_start_again_after_the_last_one(string theme)
    {
        using TestWindow test = await TestWindow.OpenAsync();
        test.Window.RequestedThemeVariant = theme == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        TestWindow.Settle();

        Color background = ColorOf(LaneBrushes.Find(test.Window, "WindowFallbackBrush"));
        Color grey = LaneColor(1, isInUse: false);
        Color narrator = LaneColor(0, isInUse: true);
        Color[] colors = [.. Enumerable.Range(1, LaneColors.Count).Select(n => LaneColor(n, isInUse: true))];

        Assert.True(colors.Length >= 20);
        Assert.Equal(colors.Length + 2, colors.Append(grey).Append(narrator).Distinct().Count());
        Assert.All(colors, c => Assert.True(ContrastOf(c, background) > 2.7));
        Assert.Equal(colors, Enumerable.Range(LaneColors.Count + 1, LaneColors.Count).Select(n => LaneColor(n, isInUse: true)));

        Color LaneColor(int number, bool isInUse)
        {
            var lane = new LaneViewModel(number, "Malin", HasVoice: isInUse, IsInUse: isInUse, Uses: null, Level: 0, "");
            return ColorOf(LaneBrushes.Of(test.Window, lane));
        }
    }

    private static Color ColorOf(IBrush brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;

    /// <summary>The contrast ratio of WCAG.</summary>
    private static double ContrastOf(Color color, Color background)
    {
        double[] light = [LightOf(color), LightOf(background)];
        return (light.Max() + 0.05) / (light.Min() + 0.05);

        static double LightOf(Color c) => (0.2126 * Linear(c.R)) + (0.7152 * Linear(c.G)) + (0.0722 * Linear(c.B));

        static double Linear(byte part) => part <= 10 ? part / 255.0 / 12.92 : Math.Pow(((part / 255.0) + 0.055) / 1.055, 2.4);
    }

    [AvaloniaFact]
    public async Task A_window_with_transparency_effects_lets_the_chosen_share_through()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        Func<bool> before = WindowTheming.TransparencyEffects;
        try
        {
            WindowTheming.TransparencyEffects = () => true;
            WindowTheming.SetTransparency(0.4);

            Assert.DoesNotContain("solid", test.Window.Classes);
            Assert.Equal(0.6, Assert.IsAssignableFrom<ISolidColorBrush>(test.Window.Background).Opacity, 2);
        }
        finally
        {
            WindowTheming.TransparencyEffects = before;
            WindowTheming.SetTransparency(0.25);
        }
    }

    [AvaloniaFact]
    public void The_app_icon_is_in_the_assets() =>
        Assert.True(AssetLoader.Exists(new Uri("avares://AudioBookGenerator.App/Assets/app-icon.ico")));
}
