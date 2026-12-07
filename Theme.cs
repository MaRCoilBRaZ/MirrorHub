using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;

namespace MirrorHub;

public enum ThemeMode { System, Light, Dark }

/// <summary>Light / dark theme. The palettes are the ThemeDictionaries in App.axaml.</summary>
static class AppTheme
{
    public static void Apply(ThemeMode mode)
    {
        if (Application.Current is not { } app) return;
        app.RequestedThemeVariant = mode switch
        {
            ThemeMode.Light => ThemeVariant.Light,
            ThemeMode.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default,   // follow the operating system
        };
    }

    public static bool IsDark => Application.Current?.ActualThemeVariant == ThemeVariant.Dark;

    /// <summary>Binds a property to a palette brush, so it follows theme changes (like DynamicResource in XAML).</summary>
    public static void SetResource(this StyledElement element, AvaloniaProperty property, string key) =>
        element.Bind(property, element.GetResourceObservable(key));
}
