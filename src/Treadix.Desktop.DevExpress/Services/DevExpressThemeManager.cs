using System.Drawing;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.Utils.Frames;
using DevExpress.XtraEditors;

namespace Treadix.Desktop.DevExpress.Services;

/// <summary>
/// Treadix B (Automotive Operations) + WXI / WXI Darkness ortak tema ve renk token yöneticisi.
/// Tüm fontlar tekil (static readonly) olarak önbelleklenir; GDI handle tahsisi tekrarlanmaz.
/// </summary>
public sealed class DevExpressThemeManager
{
    private readonly UserPreferencesStore _preferences;

    public static DevExpressThemeManager? Current { get; private set; }

    public bool IsDark { get; private set; }
    public event EventHandler<bool>? ThemeChanged;

    // ── B — Automotive Operations Yüzeyler ──────────────────────────────
    public Color SurfaceCanvas => IsDark ? Color.FromArgb(17, 24, 32) : Color.FromArgb(242, 244, 247);      // #111820 / #F2F4F7
    public Color SurfacePanel => IsDark ? Color.FromArgb(28, 38, 50) : Color.White;                          // #1C2632 / #FFFFFF
    public Color SurfaceSubtle => IsDark ? Color.FromArgb(34, 46, 60) : Color.FromArgb(247, 248, 250);       // #222E3C / #F7F8FA
    public Color BorderDefault => IsDark ? Color.FromArgb(51, 65, 81) : Color.FromArgb(223, 228, 234);       // #334151 / #DFE4EA
    public Color EditorBorder => IsDark ? Color.FromArgb(70, 86, 106) : Color.FromArgb(203, 210, 219);       // #46566A / #CBD2DB

    // ── Kalıcı Antrasit Sol Navigasyon Rayı ─────────────────────────────
    public Color RailBackground => IsDark ? Color.FromArgb(17, 25, 35) : Color.FromArgb(25, 36, 49);         // #111923 / #192431
    public Color RailSurface => IsDark ? Color.FromArgb(23, 33, 46) : Color.FromArgb(32, 46, 63);            // #17212E / #202E3F
    public Color RailHover => IsDark ? Color.FromArgb(30, 43, 59) : Color.FromArgb(38, 54, 73);              // #1E2B3B / #263649
    public Color RailSelected => IsDark ? Color.FromArgb(46, 36, 34) : Color.FromArgb(54, 42, 38);           // Antrasit + sıcak turuncu ton
    public Color RailText => Color.FromArgb(226, 234, 243);                                                  // #E2EAF3
    public Color RailMuted => Color.FromArgb(143, 161, 181);                                                 // #8FA1B5
    public Color RailBorder => IsDark ? Color.FromArgb(30, 41, 55) : Color.FromArgb(38, 52, 69);

    // ── Metin Hiyerarşisi ───────────────────────────────────────────────
    public Color TextPrimary => IsDark ? Color.FromArgb(238, 243, 249) : Color.FromArgb(25, 36, 52);         // #EEF3F9 / #192434
    public Color TextSecondary => IsDark ? Color.FromArgb(199, 211, 226) : Color.FromArgb(63, 77, 94);       // #C7D3E2 / #3F4D5E
    public Color TextMuted => IsDark ? Color.FromArgb(169, 183, 201) : Color.FromArgb(93, 107, 124);         // #A9B7C9 / #5D6B7C

    // ── Ana Vurgu (Otomotiv Turuncu) & İkincil Vurgu (Turkuaz / Alış) ──
    public Color AccentPrimary => IsDark ? Color.FromArgb(255, 139, 90) : Color.FromArgb(191, 67, 25);       // #FF8B5A / #BF4319
    public Color AccentPrimaryHover => IsDark ? Color.FromArgb(255, 160, 118) : Color.FromArgb(168, 56, 19); // #FFA076 / #A83813
    public Color AccentPrimaryPressed => IsDark ? Color.FromArgb(232, 115, 68) : Color.FromArgb(140, 45, 14);
    public Color AccentPrimaryText => IsDark ? Color.FromArgb(32, 19, 12) : Color.White;
    public Color AccentSoftBg => IsDark ? Color.FromArgb(73, 51, 44) : Color.FromArgb(255, 240, 233);        // #49332C / #FFF0E9

    public Color AccentSecondary => IsDark ? Color.FromArgb(79, 197, 213) : Color.FromArgb(20, 126, 145);    // #4FC5D5 / #147E91
    public Color AccentSecondaryHover => IsDark ? Color.FromArgb(108, 212, 226) : Color.FromArgb(15, 107, 124);
    public Color AccentSecondaryBg => IsDark ? Color.FromArgb(22, 56, 64) : Color.FromArgb(230, 245, 248);

    // ── Grafik Renkleri ─────────────────────────────────────────────────
    public Color SalesChartColor => IsDark ? Color.FromArgb(255, 133, 80) : Color.FromArgb(232, 90, 38);     // #FF8550 / #E85A26
    public Color PurchaseChartColor => IsDark ? Color.FromArgb(79, 197, 213) : Color.FromArgb(20, 126, 145); // #4FC5D5 / #147E91

    // ── Anlamsal Durum Renkleri (WCAG AA+ Yüksek Kontrast) ──────────────
    public Color StatusSuccess => IsDark ? Color.FromArgb(110, 231, 183) : Color.FromArgb(12, 117, 78);      // #6EE7B7 / #0C754E
    public Color StatusSuccessBg => IsDark ? Color.FromArgb(20, 66, 52) : Color.FromArgb(230, 246, 237);     // #144234 / #E6F6ED
    public Color StatusWarning => IsDark ? Color.FromArgb(255, 202, 120) : Color.FromArgb(152, 83, 18);      // #FFCA78 / #985312
    public Color StatusWarningBg => IsDark ? Color.FromArgb(70, 56, 34) : Color.FromArgb(255, 242, 216);     // #463822 / #FFF2D8
    public Color StatusDanger => IsDark ? Color.FromArgb(255, 178, 176) : Color.FromArgb(179, 52, 50);       // #FFB2B0 / #B33432
    public Color StatusDangerBg => IsDark ? Color.FromArgb(88, 34, 42) : Color.FromArgb(252, 234, 234);      // #58222A / #FCEAEA
    public Color StatusDangerHover => IsDark ? Color.FromArgb(108, 42, 52) : Color.FromArgb(247, 216, 216);
    public Color StatusInfo => IsDark ? Color.FromArgb(157, 202, 255) : Color.FromArgb(22, 86, 147);         // #9DCAFF / #165693
    public Color StatusInfoBg => IsDark ? Color.FromArgb(32, 57, 83) : Color.FromArgb(234, 243, 253);        // #203953 / #EAF3FD

    // ── Etkileşim, Disabled/Loading & Tablo Durumları ───────────────────
    public Color GridHoverBg => IsDark ? Color.FromArgb(43, 56, 72) : Color.FromArgb(240, 244, 248);         // #2B3848 / #F0F4F8
    public Color GridSelectedBg => IsDark ? Color.FromArgb(73, 51, 44) : Color.FromArgb(255, 240, 233);      // #49332C / #FFF0E9
    public Color FocusRingColor => IsDark ? Color.FromArgb(125, 187, 247) : Color.FromArgb(21, 114, 201);    // #7DBBF7 / #1572C9

    public Color SecondaryBtnBg => IsDark ? Color.FromArgb(34, 46, 60) : Color.White;
    public Color SecondaryBtnHoverBg => IsDark ? Color.FromArgb(45, 60, 78) : Color.FromArgb(240, 244, 248);
    public Color SecondaryBtnPressedBg => IsDark ? Color.FromArgb(26, 36, 48) : Color.FromArgb(228, 234, 242);

    public Color GhostBtnHoverBg => IsDark ? Color.FromArgb(38, 51, 67) : Color.FromArgb(233, 238, 244);
    public Color GhostBtnPressedBg => IsDark ? Color.FromArgb(28, 39, 52) : Color.FromArgb(220, 227, 236);

    // Koyu ve açık temada yüksek okunabilirlikli Disabled & Loading renkleri
    public Color DisabledBtnBg => IsDark ? Color.FromArgb(36, 48, 63) : Color.FromArgb(237, 241, 245);       // #24303F / #EDF1F5
    public Color DisabledBtnFg => IsDark ? Color.FromArgb(186, 200, 216) : Color.FromArgb(93, 107, 124);     // #BAC8D8 / #5D6B7C
    public Color DisabledBtnBorder => IsDark ? Color.FromArgb(62, 78, 98) : Color.FromArgb(207, 215, 224);   // #3E4E62 / #CFD7E0
    public Color LoadingBtnBg => IsDark ? Color.FromArgb(42, 56, 74) : Color.FromArgb(234, 243, 253);        // #2A384A / #EAF3FD
    public Color LoadingBtnFg => IsDark ? Color.FromArgb(224, 236, 248) : Color.FromArgb(22, 86, 147);       // #E0ECF8 / #165693
    public Color LoadingBtnBorder => IsDark ? Color.FromArgb(90, 122, 158) : Color.FromArgb(147, 189, 235);

    // ── Tekil Önbellekli Tipografi (Sıfır GDI Font Sızıntısı) ───────────
    public static readonly Font UiBodyFont = new("Segoe UI", 9.5f, FontStyle.Regular);
    public static readonly Font UiBodyBoldFont = new("Segoe UI", 9.5f, FontStyle.Bold);
    public static readonly Font UiSmallFont = new("Segoe UI", 8.5f, FontStyle.Regular);
    public static readonly Font UiSmallBoldFont = new("Segoe UI", 8.5f, FontStyle.Bold);
    public static readonly Font UiButtonFont = new("Segoe UI", 9f, FontStyle.Regular);
    public static readonly Font UiButtonBoldFont = new("Segoe UI", 9f, FontStyle.Bold);
    public static readonly Font UiLabelFont = new("Segoe UI", 9f, FontStyle.Bold);
    public static readonly Font UiSectionFont = new("Segoe UI", 11f, FontStyle.Bold);
    public static readonly Font UiTitleFont = new("Segoe UI", 16f, FontStyle.Bold);
    public static readonly Font UiKpiFont = new("Segoe UI", 17f, FontStyle.Bold);
    public static readonly Font MonoFont = new("Consolas", 9.5f, FontStyle.Regular);
    public static readonly Font MonoBoldFont = new("Consolas", 9.5f, FontStyle.Bold);

    public static int DpiScale(Control control, int logicalPx)
    {
        var dpi = control.DeviceDpi > 0 ? control.DeviceDpi : 96;
        return (int)Math.Round(logicalPx * dpi / 96d, MidpointRounding.AwayFromZero);
    }

    public DevExpressThemeManager(UserPreferencesStore preferences)
    {
        _preferences = preferences;
        Current = this;
    }

    public void ApplySavedTheme()
    {
        var dark = string.Equals(_preferences.Current.ThemeMode, "Dark", StringComparison.OrdinalIgnoreCase);
        ApplyTheme(dark, persist: false);
    }

    public void ToggleTheme() => ApplyTheme(!IsDark, persist: true);

    public void ApplyTheme(bool dark, bool persist = true)
    {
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
