using System.Globalization;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Localization;

namespace Treadix.Desktop.DevExpress.Services;

/// <summary>
/// DevExpress WinForms yerleşik bileşenlerinin (GridControl sağ tık menüleri, Filtre Düzenleyicisi,
/// Tarih Seçici, XtraMessageBox butonları ve editör menüleri) resmî Localizer mekanizmasıyla
/// Türkçeleştirilmesini sağlar.
/// </summary>
public static class DevExpressTurkishLocalizer
{
    public static void Install()
    {
        var tr = new CultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = tr;
        CultureInfo.DefaultThreadCurrentUICulture = tr;
        Thread.CurrentThread.CurrentCulture = tr;
        Thread.CurrentThread.CurrentUICulture = tr;

        GridLocalizer.Active = new TreadixGridLocalizer();
        Localizer.Active = new TreadixEditorsLocalizer();
    }

    private sealed class TreadixGridLocalizer : GridLocalizer
    {
        public override string Language => "Türkçe";

        public override string GetLocalizedString(GridStringId id) => id switch
        {
            GridStringId.FindControlFindButton => "Ara",
            GridStringId.FindControlClearButton => "Temizle",
            GridStringId.FindNullPrompt => "Tabloda aramak için metin girin...",
            GridStringId.GridGroupPanelText => "Gruplamak istediğiniz sütun başlığını buraya sürükleyin",
            GridStringId.MenuColumnSortAscending => "Artan Sırala",
            GridStringId.MenuColumnSortDescending => "Azalan Sırala",
            GridStringId.MenuColumnClearSorting => "Sıralamayı Temizle",
            GridStringId.MenuColumnGroup => "Bu Sütuna Göre Grupla",
            GridStringId.MenuColumnUnGroup => "Grubu Çöz",
            GridStringId.MenuColumnColumnCustomization => "Sütun Seçici",
            GridStringId.MenuColumnBestFit => "En Uygun Genişlik",
            GridStringId.MenuColumnBestFitAllColumns => "Tüm Sütunları Sığdır",
            GridStringId.MenuColumnFilter => "Filtrele",
            GridStringId.MenuColumnFilterEditor => "Filtre Düzenleyici...",
            GridStringId.MenuColumnClearFilter => "Filtreyi Temizle",
            GridStringId.MenuColumnClearAllSorting => "Tüm Sıralamaları Temizle",
            GridStringId.MenuColumnFindFilterShow => "Arama Panelini Göster",
            GridStringId.MenuColumnFindFilterHide => "Arama Panelini Gizle",
            GridStringId.MenuColumnAutoFilterRowShow => "Otomatik Filtre Satırını Göster",
            GridStringId.MenuColumnAutoFilterRowHide => "Otomatik Filtre Satırını Gizle",
            GridStringId.MenuColumnRemoveColumn => "Sütunu Gizle",
            GridStringId.MenuColumnShowColumn => "Sütunu Göster",
            GridStringId.MenuGroupPanelFullExpand => "Tüm Grupları Genişlet",
            GridStringId.MenuGroupPanelFullCollapse => "Tüm Grupları Daralt",
            GridStringId.MenuGroupPanelClearGrouping => "Gruplamayı Temizle",
            GridStringId.MenuGroupPanelShow => "Grup Panelini Göster",
            GridStringId.MenuGroupPanelHide => "Grup Panelini Gizle",
            GridStringId.MenuFooterSum => "Toplam",
            GridStringId.MenuFooterMin => "En Küçük",
            GridStringId.MenuFooterMax => "En Büyük",
            GridStringId.MenuFooterCount => "Kayıt Sayısı",
            GridStringId.MenuFooterAverage => "Ortalama",
            GridStringId.MenuFooterNone => "Yok",
            GridStringId.MenuFooterAddSummaryItem => "Yeni Özet Ekle",
            GridStringId.MenuFooterClearSummaryItems => "Özetleri Temizle",
            GridStringId.PopupFilterAll => "(Tümü)",
            GridStringId.PopupFilterCustom => "(Özel...)",
            GridStringId.PopupFilterBlanks => "(Boş Olanlar)",
            GridStringId.PopupFilterNonBlanks => "(Boş Olmayanlar)",
            GridStringId.CustomFilterDialogCaption => "Özel Filtre",
            GridStringId.CustomFilterDialogOkButton => "Tamam",
            GridStringId.CustomFilterDialogCancelButton => "İptal",
            GridStringId.CustomFilterDialogClearFilter => "Filtreyi Temizle",
            GridStringId.CustomFilterDialogRadioAnd => "Ve",
            GridStringId.CustomFilterDialogRadioOr => "Veya",
            GridStringId.CustomFilterDialogFormCaption => "Özel Otomatik Filtre",
            GridStringId.FilterBuilderCaption => "Filtre Düzenleyici",
            GridStringId.FilterBuilderOkButton => "Tamam",
            GridStringId.FilterBuilderCancelButton => "İptal",
            GridStringId.FilterBuilderApplyButton => "Uygula",
            GridStringId.CustomizationCaption => "Sütun Seçici",
            GridStringId.CustomizationFormColumnHint => "Sütunu gizlemek veya göstermek için sürükleyip bırakın",
            GridStringId.WindowErrorCaption => "Hata",
            GridStringId.WindowWarningCaption => "Uyarı",
            _ => base.GetLocalizedString(id)
        };
    }

    private sealed class TreadixEditorsLocalizer : Localizer
    {
        public override string Language => "Türkçe";

        public override string GetLocalizedString(StringId id) => id switch
        {
            StringId.XtraMessageBoxOkButtonText => "Tamam",
            StringId.XtraMessageBoxCancelButtonText => "İptal",
            StringId.XtraMessageBoxYesButtonText => "Evet",
            StringId.XtraMessageBoxNoButtonText => "Hayır",
            StringId.XtraMessageBoxAbortButtonText => "Durdur",
            StringId.XtraMessageBoxRetryButtonText => "Yeniden Dene",
            StringId.XtraMessageBoxIgnoreButtonText => "Yoksay",
            StringId.OK => "Tamam",
            StringId.Cancel => "İptal",
            StringId.DateEditToday => "Bugün",
            StringId.DateEditClear => "Temizle",
            StringId.LookUpEditValueIsNull => "[Seçiniz]",
            StringId.LookUpInvalidEditValueType => "Geçersiz değer türü",
            StringId.TextEditMenuUndo => "Geri Al",
            StringId.TextEditMenuCut => "Kes",
            StringId.TextEditMenuCopy => "Kopyala",
            StringId.TextEditMenuPaste => "Yapıştır",
            StringId.TextEditMenuDelete => "Sil",
            StringId.TextEditMenuSelectAll => "Tümünü Seç",
            StringId.PictureEditMenuCut => "Kes",
            StringId.PictureEditMenuCopy => "Kopyala",
            StringId.PictureEditMenuPaste => "Yapıştır",
            StringId.PictureEditMenuDelete => "Sil",
            StringId.PictureEditMenuLoad => "Yükle...",
            StringId.PictureEditMenuSave => "Kaydet...",
            StringId.InvalidValueText => "Geçersiz değer",
            StringId.DataEmpty => "Kayıt bulunamadı",
            StringId.FilterGroupAnd => "Ve",
            StringId.FilterGroupOr => "Veya",
            StringId.FilterGroupNotAnd => "Ve Değil",
            StringId.FilterGroupNotOr => "Veya Değil",
            StringId.FilterClauseEquals => "Eşittir",
            StringId.FilterClauseDoesNotEqual => "Eşit değildir",
            StringId.FilterClauseGreater => "Büyüktür",
            StringId.FilterClauseGreaterOrEqual => "Büyük veya eşittir",
            StringId.FilterClauseLess => "Küçüktür",
            StringId.FilterClauseLessOrEqual => "Küçük veya eşittir",
            StringId.FilterClauseBetween => "Arasında",
            StringId.FilterClauseNotBetween => "Arasında değil",
            StringId.FilterClauseContains => "İçerir",
            StringId.FilterClauseDoesNotContain => "İçermez",
            StringId.FilterClauseBeginsWith => "İle başlar",
            StringId.FilterClauseEndsWith => "İle biter",
            StringId.FilterClauseLike => "Benzer",
            StringId.FilterClauseNotLike => "Benzer değil",
            StringId.FilterClauseIsNull => "Boş",
            StringId.FilterClauseIsNotNull => "Boş değil",
            StringId.FilterClauseIsNullOrEmpty => "Boş veya metinsiz",
            StringId.FilterClauseIsNotNullOrEmpty => "Dolu",
            StringId.FilterMenuConditionAdd => "Koşul Ekle",
            StringId.FilterMenuGroupAdd => "Grup Ekle",
            StringId.FilterMenuRowRemove => "Koşulu Sil",
            StringId.FilterMenuClearAll => "Tümünü Temizle",
            StringId.FilterToolTipNodeAdd => "Bu gruba yeni koşul ekle",
            StringId.FilterToolTipNodeRemove => "Bu koşulu kaldır",
            StringId.FilterEmptyEnter => "<değer girin>",
            StringId.FilterEmptyValue => "<boş>",
            StringId.FilterCriteriaToStringGroupOperatorAnd => "Ve",
            StringId.FilterCriteriaToStringGroupOperatorOr => "Veya",
            _ => base.GetLocalizedString(id)
        };
    }
}
