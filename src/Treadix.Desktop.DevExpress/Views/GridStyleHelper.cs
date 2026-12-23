using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Treadix.Desktop.DevExpress.Services;

namespace Treadix.Desktop.DevExpress.Views;

/// <summary>
/// Tüm ekranlarda tutarlı, yüksek yoğunluklu ticari ERP tablo ve araç çubuğu biçimlendirmesi sağlar.
/// </summary>
public static class GridStyleHelper
{
    public static void ConfigureEnterpriseGrid(GridControl grid, GridView view, bool editable = false)
    {
        grid.Dock = DockStyle.Fill;
        grid.MainView = view;

        view.GridControl = grid;
        view.OptionsBehavior.Editable = editable;
        view.OptionsBehavior.ReadOnly = !editable;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ShowIndicator = false;
        view.OptionsView.EnableAppearanceEvenRow = true;
        view.OptionsView.ColumnAutoWidth = true;
        view.OptionsView.RowAutoHeight = false;
        view.RowHeight = 32;
        view.ColumnPanelRowHeight = 36;
        view.OptionsBehavior.AllowPixelScrolling = DefaultBoolean.True;
        view.OptionsHint.ShowCellHints = true;
        view.OptionsSelection.EnableAppearanceFocusedCell = editable;
        view.OptionsSelection.MultiSelect = false;
        view.OptionsFind.AlwaysVisible = false;
        view.OptionsFind.FindNullPrompt = "Tabloda ara...";
        view.OptionsCustomization.AllowColumnMoving = true;
        view.OptionsCustomization.AllowFilter = true;
        view.OptionsCustomization.AllowSort = true;

        view.Appearance.HeaderPanel.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
        view.Appearance.Row.Font = DevExpressThemeManager.UiBodyFont;
        view.Appearance.FooterPanel.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
        view.DataSourceChanged += (_, _) => LocalizeTurkishCaptions(view);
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

    public static SimpleButton CreateToolbarButton(string text, EventHandler onClick, bool primary = false, int width = 112)
    {
        var btn = new SimpleButton
        {
            Text = text,
            Width = width,
            Height = 30,
            Margin = new Padding(0, 0, 6, 0)
        };
        if (primary)
        {
            btn.Appearance.BackColor = Color.FromArgb(13, 122, 95);
            btn.Appearance.ForeColor = Color.White;
            btn.Appearance.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            btn.Appearance.Options.UseBackColor = true;
            btn.Appearance.Options.UseForeColor = true;
            btn.Appearance.Options.UseFont = true;
        }
        btn.Click += onClick;
        return btn;
    }

    public static PanelControl CreateToolbarPanel(int height = 46)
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
