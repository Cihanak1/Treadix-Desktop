using System.Drawing;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.Utils.Frames;
using DevExpress.XtraEditors;

namespace Treadix.Desktop.DevExpress.Services;

public sealed class DevExpressThemeManager
{
    private readonly UserPreferencesStore _preferences;

    public bool IsDark { get; private set; }
    public event EventHandler<bool>? ThemeChanged;

    // Treadix Design System Color Tokens (WCAG AA contrast verified for Light & Dark)
    public Color AccentPrimary => IsDark ? Color.FromArgb(16, 185, 129) : Color.FromArgb(13, 122, 95);
    public Color AccentSoftBg => IsDark ? Color.FromArgb(14, 46, 38) : Color.FromArgb(232, 245, 240);
    public Color SurfaceCanvas => IsDark ? Color.FromArgb(24, 27, 32) : Color.FromArgb(243, 245, 248);
    public Color SurfacePanel => IsDark ? Color.FromArgb(32, 36, 43) : Color.White;
    public Color SurfaceSubtle => IsDark ? Color.FromArgb(40, 46, 56) : Color.FromArgb(237, 240, 245);
    public Color BorderDefault => IsDark ? Color.FromArgb(58, 66, 78) : Color.FromArgb(214, 220, 229);
    public Color TextPrimary => IsDark ? Color.FromArgb(241, 245, 249) : Color.FromArgb(17, 24, 39);
    public Color TextSecondary => IsDark ? Color.FromArgb(196, 206, 218) : Color.FromArgb(71, 85, 105);
    public Color TextMuted => IsDark ? Color.FromArgb(148, 163, 184) : Color.FromArgb(100, 116, 139);

    public Color StatusSuccess => IsDark ? Color.FromArgb(74, 222, 128) : Color.FromArgb(21, 128, 61);
    public Color StatusSuccessBg => IsDark ? Color.FromArgb(16, 56, 36) : Color.FromArgb(220, 252, 231);
    public Color StatusWarning => IsDark ? Color.FromArgb(251, 191, 36) : Color.FromArgb(180, 83, 9);
    public Color StatusWarningBg => IsDark ? Color.FromArgb(66, 42, 12) : Color.FromArgb(254, 243, 199);
    public Color StatusDanger => IsDark ? Color.FromArgb(252, 165, 165) : Color.FromArgb(185, 28, 28);
    public Color StatusDangerBg => IsDark ? Color.FromArgb(72, 24, 28) : Color.FromArgb(254, 226, 226);
    public Color StatusInfo => IsDark ? Color.FromArgb(96, 165, 250) : Color.FromArgb(29, 78, 216);
    public Color StatusInfoBg => IsDark ? Color.FromArgb(22, 42, 76) : Color.FromArgb(219, 234, 254);

    public static Font UiBodyFont => new("Segoe UI", 9.5f, FontStyle.Regular);
    public static Font UiSmallFont => new("Segoe UI", 8.5f, FontStyle.Regular);
    public static Font UiLabelFont => new("Segoe UI", 9f, FontStyle.Bold);
    public static Font UiSectionFont => new("Segoe UI", 11f, FontStyle.Bold);
    public static Font UiTitleFont => new("Segoe UI", 15f, FontStyle.Bold);
    public static Font UiKpiFont => new("Segoe UI", 16.5f, FontStyle.Bold);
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

    public void ToggleTheme() => ApplyTheme(!IsDark, persist: true);

    public void ApplyTheme(bool dark, bool persist = true)
    {
        // Windows sistem koyu modunun açık tema seçimini ezmesini engelle
        WindowsFormsSettings.TrackWindowsAppMode = DefaultBoolean.False;

        if (dark)
        {
            UserLookAndFeel.Default.SetSkinStyle(SkinSvgPalette.WXI.Darkness);
        }
        else
        {
            UserLookAndFeel.Default.SetSkinStyle(SkinSvgPalette.WXI.Default);
        }

        IsDark = FrameHelper.IsDarkSkin(UserLookAndFeel.Default);

        if (persist)
        {
            _preferences.Current.ThemeMode = IsDark ? "Dark" : "Light";
            _preferences.Save();
        }

        foreach (Form f in WinFormsApp.OpenForms)
        {
            if (!f.IsDisposed)
            {
                f.Invalidate(true);
                f.Update();
            }
        }

        ThemeChanged?.Invoke(this, IsDark);
    }
}
