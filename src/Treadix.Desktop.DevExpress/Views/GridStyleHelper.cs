using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Treadix.Desktop.DevExpress.Services;

namespace Treadix.Desktop.DevExpress.Views;

/// <summary>
/// Tüm ekranlarda tutarlı, yüksek yoğunluklu ticari ERP tablo, editör ve araç çubuğu biçimlendirmesi sağlar.
/// Hover, seçili satır, odaklı hücre, kritik stok korunumu ve tema duyarlılığı burada merkezileştirilir.
/// </summary>
public static class GridStyleHelper
{
    public static void ConfigureEnterpriseGrid(GridControl grid, GridView view, bool editable = false, string? emptyText = null)
    {
        grid.Dock = DockStyle.Fill;
        grid.MainView = view;

        view.GridControl = grid;
        view.OptionsBehavior.Editable = editable;
        view.OptionsBehavior.ReadOnly = !editable;
        view.OptionsBehavior.EditorShowMode = EditorShowMode.MouseDown;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ShowIndicator = false;
        view.OptionsView.EnableAppearanceEvenRow = false;
        view.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        view.OptionsView.ShowHorizontalLines = DefaultBoolean.True;
        view.OptionsView.ColumnAutoWidth = true;
        view.OptionsView.RowAutoHeight = false;
        view.RowHeight = 36;
        view.ColumnPanelRowHeight = 34;
        view.OptionsBehavior.AllowPixelScrolling = DefaultBoolean.True;
        view.OptionsHint.ShowCellHints = true;
        view.OptionsSelection.EnableAppearanceFocusedCell = editable;
        view.OptionsSelection.EnableAppearanceFocusedRow = true;
        view.OptionsSelection.EnableAppearanceHotTrackedRow = DefaultBoolean.True;
        view.OptionsSelection.MultiSelect = false;
        view.OptionsFind.AlwaysVisible = false;
        view.OptionsFind.FindNullPrompt = "Tabloda ara...";
        view.OptionsCustomization.AllowColumnMoving = true;
        view.OptionsCustomization.AllowFilter = true;
        view.OptionsCustomization.AllowSort = true;

        view.Appearance.HeaderPanel.Font = DevExpressThemeManager.UiSmallBoldFont;
        view.Appearance.Row.Font = DevExpressThemeManager.UiBodyFont;
        view.Appearance.FooterPanel.Font = DevExpressThemeManager.UiButtonBoldFont;

        void ApplyGridPalette()
        {
            var tm = DevExpressThemeManager.Current;
            if (tm is null || grid.IsDisposed) return;

            view.Appearance.Empty.BackColor = tm.SurfacePanel;
            view.Appearance.Empty.Options.UseBackColor = true;

            view.Appearance.Row.BackColor = tm.SurfacePanel;
            view.Appearance.Row.ForeColor = tm.TextPrimary;
            view.Appearance.Row.Options.UseBackColor = true;
            view.Appearance.Row.Options.UseForeColor = true;

            view.Appearance.HeaderPanel.BackColor = tm.SurfaceSubtle;
            view.Appearance.HeaderPanel.ForeColor = tm.TextMuted;
            view.Appearance.HeaderPanel.Options.UseBackColor = true;
            view.Appearance.HeaderPanel.Options.UseForeColor = true;

            view.Appearance.HorzLine.BackColor = tm.BorderDefault;
            view.Appearance.HorzLine.Options.UseBackColor = true;

            view.Appearance.HotTrackedRow.BackColor = tm.GridHoverBg;
            view.Appearance.HotTrackedRow.ForeColor = tm.TextPrimary;
            view.Appearance.HotTrackedRow.Options.UseBackColor = true;
            view.Appearance.HotTrackedRow.Options.UseForeColor = true;

            view.Appearance.FocusedRow.BackColor = tm.GridSelectedBg;
            view.Appearance.FocusedRow.ForeColor = tm.TextPrimary;
            view.Appearance.FocusedRow.Options.UseBackColor = true;
            view.Appearance.FocusedRow.Options.UseForeColor = true;

            view.Appearance.HideSelectionRow.BackColor = tm.GridSelectedBg;
            view.Appearance.HideSelectionRow.ForeColor = tm.TextPrimary;
            view.Appearance.HideSelectionRow.Options.UseBackColor = true;
            view.Appearance.HideSelectionRow.Options.UseForeColor = true;

            if (editable)
            {
                view.Appearance.FocusedCell.BackColor = tm.SurfacePanel;
                view.Appearance.FocusedCell.ForeColor = tm.TextPrimary;
                view.Appearance.FocusedCell.Options.UseBackColor = true;
                view.Appearance.FocusedCell.Options.UseForeColor = true;
            }
        }

        ApplyGridPalette();

        if (DevExpressThemeManager.Current is { } themeMgr)
        {
            EventHandler<bool> handler = (_, _) => ApplyGridPalette();
            themeMgr.ThemeChanged += handler;
            grid.Disposed += (_, _) =>
            {
                if (DevExpressThemeManager.Current is { } currentTm)
                    currentTm.ThemeChanged -= handler;
            };
        }

        // Boş liste durumu metni (kayıt yokken kullanıcıya açık bilgi verir — sıfır Font tahsisi)
        var emptyMessage = emptyText ?? "Gösterilecek kayıt bulunamadı.";
        view.CustomDrawEmptyForeground += (_, e) =>
        {
            if (view.RowCount > 0) return;
            var tm = DevExpressThemeManager.Current;
            var fg = tm?.TextMuted ?? Color.Gray;
            using var brush = new SolidBrush(fg);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            e.Graphics.DrawString(emptyMessage, DevExpressThemeManager.UiBodyFont, brush, e.Bounds, sf);
        };

        view.DataSourceChanged += (_, _) =>
        {
            LocalizeTurkishCaptions(view);
            AlignNumericColumns(view);
        };
    }

    private static void AlignNumericColumns(GridView view)
    {
        foreach (global::DevExpress.XtraGrid.Columns.GridColumn col in view.Columns)
        {
            if (col.ColumnType == typeof(int) || col.ColumnType == typeof(long) ||
                col.ColumnType == typeof(decimal) || col.ColumnType == typeof(double) ||
                col.ColumnType == typeof(float))
            {
                col.AppearanceCell.TextOptions.HAlignment = HorzAlignment.Far;
                col.AppearanceHeader.TextOptions.HAlignment = HorzAlignment.Far;
            }
        }
    }

    /// <summary>
    /// Kritik stok hücresini seçili satır veya hover durumunda dahi yüksek görünürlükle boyar.
    /// </summary>
    public static void ApplyCriticalCellAppearance(RowCellStyleEventArgs e, bool isCritical, bool isWarning = false)
    {
        var tm = DevExpressThemeManager.Current;
        if (tm is null) return;

        if (isCritical)
        {
            e.Appearance.BackColor = tm.StatusDangerBg;
            e.Appearance.ForeColor = tm.StatusDanger;
            e.Appearance.Font = DevExpressThemeManager.MonoBoldFont;
            e.Appearance.Options.UseBackColor = true;
            e.Appearance.Options.UseForeColor = true;
            e.Appearance.Options.UseFont = true;
        }
        else if (isWarning)
        {
            e.Appearance.BackColor = tm.StatusWarningBg;
            e.Appearance.ForeColor = tm.StatusWarning;
            e.Appearance.Font = DevExpressThemeManager.MonoBoldFont;
            e.Appearance.Options.UseBackColor = true;
            e.Appearance.Options.UseForeColor = true;
            e.Appearance.Options.UseFont = true;
        }
    }

    /// <summary>
    /// Form editörlerine tutarlı yükseklik, odak çerçevesi ve araç ipucu uygular.
    /// </summary>
    public static void StyleEditor(BaseEdit editor, string? tooltip = null)
    {
        editor.Properties.AppearanceFocused.BorderColor = DevExpressThemeManager.Current?.FocusRingColor ?? Color.FromArgb(21, 114, 201);
        editor.Properties.AppearanceFocused.Options.UseBorderColor = true;
        if (!string.IsNullOrWhiteSpace(tooltip))
            editor.ToolTip = tooltip;
    }

    /// <summary>
    /// Modal diyalog formlarına Esc ile güvenli kapatma ekler; canClose false dönerse kapatmayı engeller.
    /// </summary>
    public static void EnableEscapeToClose(XtraForm form, Func<bool>? canClose = null)
    {
        form.KeyPreview = true;
        form.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape)
            {
                e.Handled = true;
                if (canClose is not null && !canClose())
                    return;
                form.DialogResult = DialogResult.Cancel;
                form.Close();
            }
        };
    }

    private static readonly Dictionary<string, string> TurkishCaptions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["BelgeNo"] = "Belge No",
        ["Musteri"] = "Müşteri",
        ["Tedarikci"] = "Tedarikçi",
        ["GenelToplam"] = "Genel Toplam (₺)",
        ["Alis"] = "Alış (₺)",
        ["Satis"] = "Satış (₺)",
        ["MinStok"] = "Min. Stok",
        ["Kullanici"] = "Kullanıcı",
        ["KullaniciAdi"] = "Kullanıcı Adı",
        ["AdSoyad"] = "Ad Soyad",
        ["Eposta"] = "E-posta",
        ["DepoAdi"] = "Depo Adı",
        ["Varsayilan"] = "Varsayılan",
        ["KaynakDepo"] = "Kaynak Depo",
        ["HedefDepo"] = "Hedef Depo",
        ["ToplamAdet"] = "Toplam Adet",
        ["ToplamFark"] = "Toplam Fark",
        ["SistemStok"] = "Sistem Stoğu",
        ["SayilanStok"] = "Sayılan Stok",
        ["OnayliSatis"] = "Onaylı Satış",
        ["ToplamSatis"] = "Toplam Satış (₺)",
        ["TahsilEdilen"] = "Tahsil Edilen (₺)",
        ["GuncelBakiye"] = "Güncel Bakiye (₺)",
        ["OnayliAlis"] = "Onaylı Alış",
        ["ToplamAlis"] = "Toplam Alış (₺)",
        ["BirimFiyat"] = "Birim Fiyat (₺)",
        ["BirimMaliyet"] = "Birim Maliyet (₺)",
        ["Iskonto"] = "İskonto (%)",
        ["Kdv"] = "KDV (%)",
        ["SatirToplam"] = "Satır Toplamı (₺)",
        ["SatilanAdet"] = "Satılan Adet",
        ["Islem"] = "İşlem",
        ["Modul"] = "Modül",
        ["Unvan"] = "Unvan",
        ["VergiNo"] = "Vergi / TCKN"
    };

    public static void LocalizeTurkishCaptions(GridView view)
    {
        foreach (global::DevExpress.XtraGrid.Columns.GridColumn col in view.Columns)
        {
            if (TurkishCaptions.TryGetValue(col.FieldName, out var caption))
            {
                col.Caption = caption;
            }
        }
    }

    public static SimpleButton CreateToolbarButton(
        string text,
        EventHandler onClick,
        bool primary = false,
        int width = 112,
        ButtonVariant? variant = null,
        string? iconKey = null,
        string? tooltip = null)
    {
        var resolvedVariant = variant ?? (primary ? ButtonVariant.Primary : ButtonVariant.Secondary);
        return TreadixButtonStyles.CreateButton(text, resolvedVariant, onClick, iconKey, width, tooltip);
    }

    public static PanelControl CreateToolbarPanel(int height = 48)
    {
        return new PanelControl
        {
            Dock = DockStyle.Top,
            Height = height,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(12, 8, 12, 8)
        };
    }

    public static void FormatCurrencyColumn(GridView view, string fieldName)
    {
        var col = view.Columns.ColumnByFieldName(fieldName);
        if (col is null) return;
        col.DisplayFormat.FormatType = FormatType.Numeric;
        col.DisplayFormat.FormatString = "N2";
        col.AppearanceCell.TextOptions.HAlignment = HorzAlignment.Far;
        col.AppearanceHeader.TextOptions.HAlignment = HorzAlignment.Far;
        col.AppearanceCell.Font = DevExpressThemeManager.MonoFont;
    }

    public static void FormatDateColumn(GridView view, string fieldName)
    {
        var col = view.Columns.ColumnByFieldName(fieldName);
        if (col is null) return;
        col.DisplayFormat.FormatType = FormatType.DateTime;
        col.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm";
    }
}
