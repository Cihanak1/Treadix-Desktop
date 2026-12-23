using System.Drawing;
using DevExpress.LookAndFeel;

namespace Treadix.Desktop.DevExpress.Services;

public sealed class DevExpressThemeManager
{
    public const string LightSkinName = "WXI";
    public const string DarkSkinName = "WXI";
    public const string LightPaletteName = "Default";
    public const string DarkPaletteName = "Darkness";

    private readonly UserPreferencesStore _preferences;

    public bool IsDark { get; private set; }
    public event EventHandler<bool>? ThemeChanged;

    // Treadix Design System Color Tokens
    public Color AccentPrimary => IsDark ? Color.FromArgb(16, 185, 129) : Color.FromArgb(13, 122, 95);
    public Color SurfaceCanvas => IsDark ? Color.FromArgb(15, 18, 23) : Color.FromArgb(244, 245, 247);
    public Color SurfacePanel => IsDark ? Color.FromArgb(22, 27, 34) : Color.White;
    public Color SurfaceSubtle => IsDark ? Color.FromArgb(30, 37, 46) : Color.FromArgb(235, 238, 242);
    public Color BorderDefault => IsDark ? Color.FromArgb(43, 51, 62) : Color.FromArgb(216, 222, 230);
    public Color TextPrimary => IsDark ? Color.FromArgb(241, 245, 249) : Color.FromArgb(17, 24, 39);
    public Color TextSecondary => IsDark ? Color.FromArgb(203, 213, 225) : Color.FromArgb(75, 85, 99);
    public Color TextMuted => IsDark ? Color.FromArgb(139, 152, 168) : Color.FromArgb(107, 114, 128);
    public Color StatusSuccess => IsDark ? Color.FromArgb(52, 211, 153) : Color.FromArgb(21, 128, 61);
    public Color StatusSuccessBg => IsDark ? Color.FromArgb(6, 78, 59) : Color.FromArgb(220, 252, 231);
    public Color StatusWarning => IsDark ? Color.FromArgb(251, 191, 36) : Color.FromArgb(180, 83, 9);
    public Color StatusWarningBg => IsDark ? Color.FromArgb(69, 26, 3) : Color.FromArgb(254, 243, 199);
    public Color StatusDanger => IsDark ? Color.FromArgb(248, 113, 113) : Color.FromArgb(185, 28, 28);
    public Color StatusDangerBg => IsDark ? Color.FromArgb(69, 10, 10) : Color.FromArgb(254, 226, 226);
    public Color StatusInfo => IsDark ? Color.FromArgb(96, 165, 250) : Color.FromArgb(29, 78, 216);

    public static Font UiBodyFont => new("Segoe UI", 9.5f, FontStyle.Regular);
    public static Font UiLabelFont => new("Segoe UI", 9f, FontStyle.Bold);
    public static Font UiSectionFont => new("Segoe UI", 11f, FontStyle.Bold);
    public static Font UiTitleFont => new("Segoe UI", 14f, FontStyle.Bold);
    public static Font UiKpiFont => new("Segoe UI", 18f, FontStyle.Bold);
    public static Font MonoFont => new("Consolas", 9.5f, FontStyle.Regular);

    public DevExpressThemeManager(UserPreferencesStore preferences)
    {
        _preferences = preferences;
    }

    public void ApplySavedTheme()
    {
        var dark = string.Equals(_preferences.Current.ThemeMode, "Dark", StringComparison.OrdinalIgnoreCase);
        ApplyTheme(dark, persist: false);
    }

    public void ToggleTheme()
    {
        ApplyTheme(!IsDark, persist: true);
    }

    public void ApplyTheme(bool dark, bool persist = true)
    {
        IsDark = dark;
        if (dark)
        {
            UserLookAndFeel.Default.SetSkinStyle(DarkSkinName, DarkPaletteName);
        }
        else
        {
            UserLookAndFeel.Default.SetSkinStyle(LightSkinName, LightPaletteName);
        }

        if (persist)
        {
            _preferences.Current.ThemeMode = dark ? "Dark" : "Light";
            _preferences.Save();
        }

        ThemeChanged?.Invoke(this, IsDark);
    }
}
