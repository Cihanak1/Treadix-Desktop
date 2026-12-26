using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using DevExpress.Utils;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Treadix.Desktop.DevExpress.Services;

namespace Treadix.Desktop.DevExpress.Views;

/// <summary>
/// Treadix R11.1 Premium Button Interaction System — 5+1 anlamsal varyant, 8 görsel durum,
/// sonuç ayrımı (Success / Error / Cancelled / NoOperation), geri bildirim nesil sayacı
/// ve koyu tema yüksek kontrastlı Disabled/Loading desteği.
/// </summary>
public enum ButtonVariant
{
    Primary,
    Secondary,
    Ghost,
    Danger,
    Icon,
    Purchase
}

public enum ButtonFeedbackState
{
    None,
    Loading,
    Success,
    Error
}

public enum ButtonActionOutcome
{
    Success,
    Error,
    Cancelled,
    NoOperation
}

public static class TreadixButtonStyles
{
    private sealed class ButtonMetadata
    {
        public ButtonVariant Variant { get; set; }
        public string? IconKey { get; set; }
        public bool IsSelected { get; set; }
        public ButtonFeedbackState Feedback { get; set; }
        public int FeedbackGeneration { get; set; }
        public bool IsWired { get; set; }
        public bool IsBusy { get; set; }
        public string? OriginalText { get; set; }
        public EventHandler<bool>? ThemeHandler { get; set; }
    }

    private static readonly ConditionalWeakTable<SimpleButton, ButtonMetadata> MetaTable = new();

    public static SimpleButton CreateButton(
        string text,
        ButtonVariant variant,
        EventHandler onClick,
        string? iconKey = null,
        int? width = null,
        string? tooltip = null,
        bool selected = false)
    {
        var btn = new SimpleButton
        {
            Text = text,
            AccessibleName = string.IsNullOrWhiteSpace(text) ? (tooltip ?? iconKey ?? "Komut") : text,
            Height = 32,
            Margin = new Padding(0, 0, 6, 0),
            Cursor = Cursors.Hand,
            AllowFocus = true
        };

        if (width.HasValue)
        {
            btn.Width = width.Value;
        }
        else if (variant == ButtonVariant.Icon)
        {
            btn.Width = 34;
        }
        else
        {
            btn.AutoWidthInLayoutControl = true;
            btn.MinimumSize = new Size(80, 32);
            btn.Width = Math.Max(88, TextRenderer.MeasureText(text, DevExpressThemeManager.UiBodyFont).Width + (iconKey is not null ? 44 : 26));
        }

        if (!string.IsNullOrWhiteSpace(tooltip))
        {
            btn.ToolTip = tooltip;
        }

        ApplyStyle(btn, variant, iconKey, selected);
        btn.Click += onClick;
        return btn;
    }

    public static void ApplyStyle(SimpleButton btn, ButtonVariant variant, string? iconKey = null, bool selected = false)
    {
        var meta = MetaTable.GetOrCreateValue(btn);
        meta.Variant = variant;
        if (iconKey is not null)
            meta.IconKey = iconKey;
        meta.IsSelected = selected;

        if (!meta.IsWired)
        {
            meta.IsWired = true;
            btn.ButtonStyle = BorderStyles.HotFlat;
            btn.ShowFocusRectangle = DefaultBoolean.False;
            btn.Cursor = Cursors.Hand;
            btn.AllowFocus = true;
            btn.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
            btn.ImageOptions.ImageToTextIndent = 6;
            btn.ImageOptions.SvgImageSize = new Size(15, 15);

            // Erişilebilir 2px klavye odak konturu + koyu tema okunabilir Loading/Disabled metin desteği
            btn.Paint += OnButtonPaint;
            btn.GotFocus += (_, _) => btn.Invalidate();
            btn.LostFocus += (_, _) => btn.Invalidate();
            btn.EnabledChanged += (_, _) => ApplyCurrentPalette(btn, meta);

            if (DevExpressThemeManager.Current is { } tm)
            {
                EventHandler<bool> handler = (_, _) =>
                {
                    if (!btn.IsDisposed)
                        ApplyCurrentPalette(btn, meta);
                };
                meta.ThemeHandler = handler;
                tm.ThemeChanged += handler;
                btn.Disposed += (_, _) =>
                {
                    if (meta.ThemeHandler is not null && DevExpressThemeManager.Current is { } currentTm)
                        currentTm.ThemeChanged -= meta.ThemeHandler;
                };
            }
        }

        ApplyCurrentPalette(btn, meta);
    }

    public static void SetSelected(SimpleButton btn, bool selected)
    {
        if (!MetaTable.TryGetValue(btn, out var meta))
            return;
        if (meta.IsSelected == selected)
            return;
        meta.IsSelected = selected;
        ApplyCurrentPalette(btn, meta);
    }

    /// <summary>
    /// Belirli bir geri bildirim durumunu (Success / Error / None) nesil sayacını artırarak uygular.
    /// </summary>
    public static void SetFeedbackState(SimpleButton btn, ButtonFeedbackState state, int autoClearMs = 0)
    {
        var meta = MetaTable.GetOrCreateValue(btn);
        var gen = ++meta.FeedbackGeneration;
        meta.Feedback = state;
        ApplyCurrentPalette(btn, meta);

        if (autoClearMs > 0 && state is ButtonFeedbackState.Success or ButtonFeedbackState.Error)
        {
            _ = ResetFeedbackLaterAsync(btn, meta, gen, autoClearMs);
        }
    }

    /// <summary>
    /// Geri dönüşsüz asenkron işlemler için kısayol: istisna yoksa Success, OperationCanceledException ise Cancelled.
    /// </summary>
    public static Task<ButtonActionOutcome> RunAsync(
        SimpleButton btn,
        Func<Task> action,
        string loadingText = "İşleniyor...",
        bool showSuccessFeedback = true)
    {
        return RunAsync(btn, async () =>
        {
            await action();
            return ButtonActionOutcome.Success;
        }, loadingText, showSuccessFeedback);
    }

    /// <summary>
    /// Uzun süren veya kritik işlemlerde çift tıklamayı engeller, önceki Enabled durumunu korur,
    /// Success / Error / Cancelled / NoOperation sonuçlarını birbirinden ayırır ve nesil sayacıyla
    /// eski zamanlayıcıların yeni geri bildirimi silmesini önler.
    /// </summary>
    public static async Task<ButtonActionOutcome> RunAsync(
        SimpleButton btn,
        Func<Task<ButtonActionOutcome>> action,
        string loadingText = "İşleniyor...",
        bool showSuccessFeedback = true)
    {
        var meta = MetaTable.GetOrCreateValue(btn);
        if (meta.IsBusy || btn.IsDisposed || !btn.Enabled)
            return ButtonActionOutcome.NoOperation;

        var wasEnabled = btn.Enabled;
        meta.IsBusy = true;
        meta.OriginalText = btn.Text;
        var loadingGen = ++meta.FeedbackGeneration;
        meta.Feedback = ButtonFeedbackState.Loading;

        var prevCursor = btn.FindForm()?.Cursor ?? Cursors.Default;
        btn.Enabled = false;
        if (meta.Variant != ButtonVariant.Icon)
            btn.Text = loadingText;
        ApplyCurrentPalette(btn, meta);

        var outcome = ButtonActionOutcome.Error;
        try
        {
            if (btn.FindForm() is { IsDisposed: false } f)
                f.Cursor = Cursors.WaitCursor;

            outcome = await action();
            return outcome;
        }
        catch (OperationCanceledException)
        {
            outcome = ButtonActionOutcome.Cancelled;
            return outcome;
        }
        catch
        {
            outcome = ButtonActionOutcome.Error;
            throw;
        }
        finally
        {
            meta.IsBusy = false;
            if (!btn.IsDisposed)
            {
                if (btn.FindForm() is { IsDisposed: false } f)
                    f.Cursor = prevCursor;

                if (meta.OriginalText is not null)
                    btn.Text = meta.OriginalText;

                // Önceden disabled olan kontrolü yanlışlıkla yeniden etkinleştirme
                btn.Enabled = wasEnabled;

                if (outcome == ButtonActionOutcome.Success && showSuccessFeedback)
                {
                    var gen = ++meta.FeedbackGeneration;
                    meta.Feedback = ButtonFeedbackState.Success;
                    ApplyCurrentPalette(btn, meta);
                    _ = ResetFeedbackLaterAsync(btn, meta, gen, 900);
                }
                else if (outcome == ButtonActionOutcome.Error)
                {
                    var gen = ++meta.FeedbackGeneration;
                    meta.Feedback = ButtonFeedbackState.Error;
                    ApplyCurrentPalette(btn, meta);
                    _ = ResetFeedbackLaterAsync(btn, meta, gen, 1400);
                }
                else if (meta.FeedbackGeneration == loadingGen)
                {
                    // Cancelled veya NoOperation: asla sahte başarı gösterme, doğrudan normale dön
                    meta.FeedbackGeneration++;
                    meta.Feedback = ButtonFeedbackState.None;
                    ApplyCurrentPalette(btn, meta);
                }
            }
        }
    }

    private static async Task ResetFeedbackLaterAsync(SimpleButton btn, ButtonMetadata meta, int expectedGeneration, int delayMs)
    {
        try
        {
            await Task.Delay(delayMs);
            if (!btn.IsDisposed && !meta.IsBusy && meta.FeedbackGeneration == expectedGeneration)
            {
                meta.Feedback = ButtonFeedbackState.None;
                ApplyCurrentPalette(btn, meta);
            }
        }
        catch
        {
            // Form kapanmış olabilir.
        }
    }

    private static void ApplyCurrentPalette(SimpleButton btn, ButtonMetadata meta)
    {
        var tm = DevExpressThemeManager.Current;
        if (tm is null || btn.IsDisposed)
            return;

        Color bg, fg, border, hoverBg, hoverBorder, pressedBg;
        var font = meta.Variant is ButtonVariant.Primary or ButtonVariant.Purchase or ButtonVariant.Danger || meta.IsSelected
            ? DevExpressThemeManager.UiButtonBoldFont
            : DevExpressThemeManager.UiButtonFont;

        if (meta.Feedback == ButtonFeedbackState.Loading)
        {
            bg = tm.LoadingBtnBg;
            fg = tm.LoadingBtnFg;
            border = tm.LoadingBtnBorder;
            hoverBg = tm.LoadingBtnBg;
            hoverBorder = tm.LoadingBtnBorder;
            pressedBg = tm.LoadingBtnBg;
        }
        else if (meta.Feedback == ButtonFeedbackState.Success)
        {
            bg = tm.StatusSuccessBg;
            fg = tm.StatusSuccess;
            border = tm.StatusSuccess;
            hoverBg = tm.StatusSuccessBg;
            hoverBorder = tm.StatusSuccess;
            pressedBg = tm.StatusSuccessBg;
        }
        else if (meta.Feedback == ButtonFeedbackState.Error)
        {
            bg = tm.StatusDangerBg;
            fg = tm.StatusDanger;
            border = tm.StatusDanger;
            hoverBg = tm.StatusDangerHover;
            hoverBorder = tm.StatusDanger;
            pressedBg = tm.StatusDangerBg;
        }
        else
        {
            switch (meta.Variant)
            {
                case ButtonVariant.Primary:
                    bg = tm.AccentPrimary;
                    fg = tm.AccentPrimaryText;
                    border = tm.AccentPrimary;
                    hoverBg = tm.AccentPrimaryHover;
                    hoverBorder = tm.AccentPrimaryHover;
                    pressedBg = tm.AccentPrimaryPressed;
                    break;

                case ButtonVariant.Purchase:
                    bg = tm.AccentSecondary;
                    fg = tm.IsDark ? Color.FromArgb(14, 28, 34) : Color.White;
                    border = tm.AccentSecondary;
                    hoverBg = tm.AccentSecondaryHover;
                    hoverBorder = tm.AccentSecondaryHover;
                    pressedBg = tm.AccentSecondary;
                    break;

                case ButtonVariant.Danger:
                    bg = tm.StatusDangerBg;
                    fg = tm.StatusDanger;
                    border = tm.StatusDanger;
                    hoverBg = tm.StatusDangerHover;
                    hoverBorder = tm.StatusDanger;
                    pressedBg = tm.StatusDangerBg;
                    break;

                case ButtonVariant.Ghost:
                    bg = meta.IsSelected ? tm.AccentSoftBg : Color.Transparent;
                    fg = meta.IsSelected ? tm.AccentPrimary : tm.TextSecondary;
                    border = meta.IsSelected ? tm.AccentPrimary : Color.Transparent;
                    hoverBg = tm.GhostBtnHoverBg;
                    hoverBorder = tm.BorderDefault;
                    pressedBg = tm.GhostBtnPressedBg;
                    break;

                case ButtonVariant.Icon:
                    bg = meta.IsSelected ? tm.AccentSoftBg : tm.SecondaryBtnBg;
                    fg = meta.IsSelected ? tm.AccentPrimary : tm.TextSecondary;
                    border = meta.IsSelected ? tm.AccentPrimary : tm.BorderDefault;
                    hoverBg = tm.SecondaryBtnHoverBg;
                    hoverBorder = tm.EditorBorder;
                    pressedBg = tm.SecondaryBtnPressedBg;
                    break;

                case ButtonVariant.Secondary:
                default:
                    bg = meta.IsSelected ? tm.AccentSoftBg : tm.SecondaryBtnBg;
                    fg = meta.IsSelected ? tm.AccentPrimary : tm.TextPrimary;
                    border = meta.IsSelected ? tm.AccentPrimary : tm.EditorBorder;
                    hoverBg = meta.IsSelected ? tm.AccentSoftBg : tm.SecondaryBtnHoverBg;
                    hoverBorder = meta.IsSelected ? tm.AccentPrimary : tm.AccentPrimary;
                    pressedBg = tm.SecondaryBtnPressedBg;
                    break;
            }
        }

        // Normal
        btn.Appearance.BackColor = bg;
        btn.Appearance.ForeColor = fg;
        btn.Appearance.BorderColor = border;
        btn.Appearance.Font = font;
        btn.Appearance.Options.UseBackColor = true;
        btn.Appearance.Options.UseForeColor = true;
        btn.Appearance.Options.UseBorderColor = true;
        btn.Appearance.Options.UseFont = true;

        // Hover
        btn.AppearanceHovered.BackColor = hoverBg;
        btn.AppearanceHovered.ForeColor = fg;
        btn.AppearanceHovered.BorderColor = hoverBorder;
        btn.AppearanceHovered.Font = font;
        btn.AppearanceHovered.Options.UseBackColor = true;
        btn.AppearanceHovered.Options.UseForeColor = true;
        btn.AppearanceHovered.Options.UseBorderColor = true;
        btn.AppearanceHovered.Options.UseFont = true;

        // Pressed
        btn.AppearancePressed.BackColor = pressedBg;
        btn.AppearancePressed.ForeColor = fg;
        btn.AppearancePressed.BorderColor = border;
        btn.AppearancePressed.Font = font;
        btn.AppearancePressed.Options.UseBackColor = true;
        btn.AppearancePressed.Options.UseForeColor = true;
        btn.AppearancePressed.Options.UseBorderColor = true;
        btn.AppearancePressed.Options.UseFont = true;

        // Disabled (ve Loading sırasında yüksek kontrastlı görünüm)
        var isLoading = meta.Feedback == ButtonFeedbackState.Loading;
        btn.AppearanceDisabled.BackColor = isLoading ? tm.LoadingBtnBg : tm.DisabledBtnBg;
        btn.AppearanceDisabled.ForeColor = isLoading ? tm.LoadingBtnFg : tm.DisabledBtnFg;
        btn.AppearanceDisabled.BorderColor = isLoading ? tm.LoadingBtnBorder : tm.DisabledBtnBorder;
        btn.AppearanceDisabled.Font = font;
        btn.AppearanceDisabled.Options.UseBackColor = true;
        btn.AppearanceDisabled.Options.UseForeColor = true;
        btn.AppearanceDisabled.Options.UseBorderColor = true;
        btn.AppearanceDisabled.Options.UseFont = true;

        // SVG Icon
        var activeIcon = meta.Feedback switch
        {
            ButtonFeedbackState.Loading => "refresh",
            ButtonFeedbackState.Success => "check",
            ButtonFeedbackState.Error => "alert",
            _ => meta.IconKey
        };

        if (!string.IsNullOrEmpty(activeIcon))
        {
            var iconColor = btn.Enabled ? fg : (isLoading ? tm.LoadingBtnFg : tm.DisabledBtnFg);
            btn.ImageOptions.SvgImage = BrandAssetProvider.GetIcon(activeIcon, iconColor);
        }

        btn.Invalidate();
    }

    private static void OnButtonPaint(object? sender, PaintEventArgs e)
    {
        if (sender is not SimpleButton btn)
            return;

        var tm = DevExpressThemeManager.Current;
        if (tm is null)
            return;

        // Koyu temada WXI skininin Disabled/Loading metnini soluklaştırmasını engelleyen yüksek kontrastlı çizim
        if (!btn.Enabled && tm.IsDark && MetaTable.TryGetValue(btn, out var meta))
        {
            var isLoading = meta.Feedback == ButtonFeedbackState.Loading;
            var bg = isLoading ? tm.LoadingBtnBg : tm.DisabledBtnBg;
            var fg = isLoading ? tm.LoadingBtnFg : tm.DisabledBtnFg;
            var border = isLoading ? tm.LoadingBtnBorder : tm.DisabledBtnBorder;

            using var bgBrush = new SolidBrush(bg);
            using var borderPen = new Pen(border, 1f);
            e.Graphics.FillRectangle(bgBrush, 0, 0, btn.Width, btn.Height);
            e.Graphics.DrawRectangle(borderPen, 0, 0, btn.Width - 1, btn.Height - 1);

            var textRect = new Rectangle(8, 0, btn.Width - 16, btn.Height);
            if (btn.ImageOptions.SvgImage is { } svg)
            {
                var iconSize = 15;
                var textW = string.IsNullOrEmpty(btn.Text)
                    ? 0
                    : TextRenderer.MeasureText(e.Graphics, btn.Text, btn.AppearanceDisabled.Font).Width;
                var totalW = iconSize + (textW > 0 ? 6 + textW : 0);
                var startX = Math.Max(8, (btn.Width - totalW) / 2);
                var iconY = (btn.Height - iconSize) / 2;
                using var bmp = SvgBitmap.Create(svg).Render(new Size(iconSize, iconSize), null);
                e.Graphics.DrawImage(bmp, startX, iconY, iconSize, iconSize);
                textRect = new Rectangle(startX + iconSize + 4, 0, Math.Max(0, btn.Width - (startX + iconSize + 8)), btn.Height);
                TextRenderer.DrawText(e.Graphics, btn.Text, btn.AppearanceDisabled.Font, textRect, fg,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            }
            else
            {
                TextRenderer.DrawText(e.Graphics, btn.Text, btn.AppearanceDisabled.Font, textRect, fg,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
            }
            return;
        }

        // Klavye odağı: 2px yüksek kontrastlı çerçeve
        if (btn.Focused && btn.Enabled)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var pen = new Pen(tm.FocusRingColor, 2f);
            var rect = new Rectangle(1, 1, btn.Width - 3, btn.Height - 3);
            e.Graphics.DrawRectangle(pen, rect);
        }
    }
}
