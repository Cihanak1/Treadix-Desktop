using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace Treadix.Desktop.DevExpress.Views;

/// <summary>
/// Uygulamadaki tüm DevExpress LookUpEdit açılır seçim listelerini tek merkezden yapılandırır.
/// Gereksiz teknik sütunları (Id, CreatedAt, Active vb.) gizler, Türkçe başlıklar, yeterli açılır
/// pencere genişliği, içerik arama (Contains), klavye gezintisi ve uzun adlar için tooltip sağlar.
/// </summary>
public static class LookUpHelper
{
    private static void ConfigureBase(
        LookUpEdit edit,
        string displayMember,
        string valueMember,
        string nullText,
        int popupWidth,
        int autoSearchColumnIndex = 0,
        bool showHeader = true)
    {
        edit.Properties.DisplayMember = displayMember;
        edit.Properties.ValueMember = valueMember;
        edit.Properties.NullText = nullText;
        edit.Properties.Columns.Clear();
        edit.Properties.ShowHeader = showHeader;
        edit.Properties.ShowFooter = false;
        edit.Properties.ShowLines = false;
        edit.Properties.DropDownRows = 12;
        edit.Properties.PopupWidth = popupWidth;
        edit.Properties.PopupFormMinSize = new Size(popupWidth, 220);
        edit.Properties.BestFitMode = BestFitMode.BestFitResizePopup;
        edit.Properties.PopupSizeable = true;
        edit.Properties.TextEditStyle = TextEditStyles.Standard;
        edit.Properties.SearchMode = SearchMode.AutoFilter;
        edit.Properties.PopupFilterMode = PopupFilterMode.Contains;
        edit.Properties.ImmediatePopup = true;
        edit.Properties.AutoSearchColumnIndex = autoSearchColumnIndex;
        edit.Properties.AllowNullInput = DefaultBoolean.False;

        GridStyleHelper.StyleEditor(edit);
        AttachSelectedTextTooltip(edit);
    }

    private static void AttachSelectedTextTooltip(LookUpEdit edit)
    {
        edit.EditValueChanged += (_, _) =>
        {
            var txt = edit.Text;
            if (!string.IsNullOrWhiteSpace(txt))
                edit.ToolTip = txt;
        };
    }

    /// <summary>
    /// Müşteri seçim listesi: Müşteri Adı, Kod, Telefon ve (yetkiliyse) Bakiye.
    /// </summary>
    public static void ConfigureCustomerLookUp(LookUpEdit edit, bool showBalance = true, string nullText = "Perakende / Müşteri seçin...")
    {
        var width = showBalance ? 580 : 470;
        ConfigureBase(edit, "Name", "Id", nullText, width, autoSearchColumnIndex: 0);

        edit.Properties.Columns.Add(new LookUpColumnInfo("Name", "Müşteri Adı", 240));
        edit.Properties.Columns.Add(new LookUpColumnInfo("Code", "Kod", 95));
        edit.Properties.Columns.Add(new LookUpColumnInfo("Phone", "Telefon", 120));

        if (showBalance)
        {
            var balCol = new LookUpColumnInfo("Balance", "Bakiye (₺)", 105, FormatType.Numeric, "N2", true, HorzAlignment.Far);
            edit.Properties.Columns.Add(balCol);
        }
    }

    /// <summary>
    /// Tedarikçi seçim listesi: Tedarikçi Adı, Kod ve Telefon.
    /// </summary>
    public static void ConfigureSupplierLookUp(LookUpEdit edit, string nullText = "Tedarikçi seçin...")
    {
        ConfigureBase(edit, "Name", "Id", nullText, 490, autoSearchColumnIndex: 0);

        edit.Properties.Columns.Add(new LookUpColumnInfo("Name", "Tedarikçi Adı", 250));
        edit.Properties.Columns.Add(new LookUpColumnInfo("Code", "Kod", 95));
        edit.Properties.Columns.Add(new LookUpColumnInfo("Phone", "Telefon", 120));
    }

    /// <summary>
    /// Ürün (ProductCatalogItemDto) seçim listesi: SKU, Marka, Desen, Ebat, Stok ve yetkiye göre Satış/Alış fiyatı.
    /// Yetkisiz kullanıcılara alış maliyeti (PurchasePrice) kesinlikle gösterilmez.
    /// </summary>
    public static void ConfigureProductLookUp(
        LookUpEdit edit,
        bool showPurchasePrice,
        bool showSalePrice = true,
        string nullText = "Ürün (SKU, marka veya ebat) seçin...")
    {
        var width = 560 + (showSalePrice ? 95 : 0) + (showPurchasePrice ? 95 : 0);
        ConfigureBase(edit, "Code", "Id", nullText, width, autoSearchColumnIndex: 0);

        edit.Properties.Columns.Add(new LookUpColumnInfo("Code", "SKU", 130));
        edit.Properties.Columns.Add(new LookUpColumnInfo("BrandName", "Marka", 105));
        edit.Properties.Columns.Add(new LookUpColumnInfo("PatternName", "Desen", 125));
        edit.Properties.Columns.Add(new LookUpColumnInfo("TireSize", "Ebat", 130));
        edit.Properties.Columns.Add(new LookUpColumnInfo("TotalStock", "Stok", 58, FormatType.Numeric, "N0", true, HorzAlignment.Far));

        if (showSalePrice)
        {
            edit.Properties.Columns.Add(new LookUpColumnInfo("SalePrice", "Satış (₺)", 92, FormatType.Numeric, "N2", true, HorzAlignment.Far));
        }

        if (showPurchasePrice)
        {
            edit.Properties.Columns.Add(new LookUpColumnInfo("PurchasePrice", "Alış (₺)", 92, FormatType.Numeric, "N2", true, HorzAlignment.Far));
        }
    }

    /// <summary>
    /// Depo seçim listesi: Depo Adı ve Depo Kodu (Id, Adres, Active gibi teknik alanlar gizlenir).
    /// </summary>
    public static void ConfigureWarehouseLookUp(LookUpEdit edit, string nullText = "Depo seçin...")
    {
        ConfigureBase(edit, "Name", "Id", nullText, 340, autoSearchColumnIndex: 0);

        edit.Properties.Columns.Add(new LookUpColumnInfo("Name", "Depo Adı", 220));
        edit.Properties.Columns.Add(new LookUpColumnInfo("Code", "Kod", 100));
    }

    /// <summary>
    /// Marka, Mevsim, Desen ve Rol gibi tek ad sütunlu seçim listeleri.
    /// </summary>
    public static void ConfigureSimpleNameLookUp(
        LookUpEdit edit,
        string caption,
        string nullText,
        string displayMember = "Name",
        string valueMember = "Id",
        int popupWidth = 240)
    {
        ConfigureBase(edit, displayMember, valueMember, nullText, popupWidth, autoSearchColumnIndex: 0, showHeader: true);
        edit.Properties.Columns.Add(new LookUpColumnInfo(displayMember, caption, popupWidth - 16));
    }
}
