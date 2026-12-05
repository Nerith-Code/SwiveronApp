using Avalonia;
using Avalonia.Styling;
using Swiveron.Core.Models;

namespace Swiveron;

public static class ThemeHelper
{
    public static void Apply(ThemeMode mode)
    {
        if (Application.Current is null) return;

        Application.Current.RequestedThemeVariant = mode switch
        {
            ThemeMode.Light => ThemeVariant.Light,
            ThemeMode.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default
        };
    }
}