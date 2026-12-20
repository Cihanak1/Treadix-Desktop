using System.Windows;
using Microsoft.Win32;
using Treadix.Domain.Enums;

namespace Treadix.Desktop.Services;

public sealed class ThemeService
{
    public ThemePreference CurrentPreference { get; private set; } = ThemePreference.System;
    public bool IsDarkActive { get; private set; }

    public void ApplyTheme(ThemePreference preference)
    {
        CurrentPreference = preference;
        var useDark = preference switch
        {
            ThemePreference.Dark => true,
            ThemePreference.Light => false,
            _ => DetectWindowsDarkTheme()
        };

        IsDarkActive = useDark;
        var themeUri = new Uri(useDark ? "Themes/DarkTheme.xaml" : "Themes/LightTheme.xaml", UriKind.Relative);

        var dicts = System.Windows.Application.Current.Resources.MergedDictionaries;
        var existing = dicts.FirstOrDefault(d =>
            d.Source is not null &&
            (d.Source.OriginalString.EndsWith("LightTheme.xaml", StringComparison.OrdinalIgnoreCase) ||
             d.Source.OriginalString.EndsWith("DarkTheme.xaml", StringComparison.OrdinalIgnoreCase)));

        var newDict = new ResourceDictionary { Source = themeUri };
        if (existing is not null)
        {
            var idx = dicts.IndexOf(existing);
            dicts[idx] = newDict;
        }
        else
        {
            dicts.Insert(0, newDict);
        }
    }

    public ThemePreference CycleTheme()
    {
        var next = CurrentPreference switch
        {
            ThemePreference.Light => ThemePreference.Dark,
            ThemePreference.Dark => ThemePreference.System,
            _ => ThemePreference.Light
        };
        ApplyTheme(next);
        return next;
    }

    private static bool DetectWindowsDarkTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("AppsUseLightTheme") is int value)
            {
                return value == 0;
            }
        }
        catch
        {
            // Fallback to light
        }
        return false;
    }
}
