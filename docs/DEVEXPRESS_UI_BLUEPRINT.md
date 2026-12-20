# Treadix — DevExpress WinForms Ekran ve Bileşen Tasarım Planı

Bu belge, geçerli DevExpress WinForms kurulumu sağlandığında `src/Treadix.Desktop.DevExpress` projesinin doğrudan ve tutarlı şekilde geliştirilmesi için hazırlanmış teknik uygulama planıdır.

## 1. Ana Kabuk ve Navigasyon Yapısı
- **Ana Form (`MainShellForm : FluentDesignForm`)**
  - Sol menü: `AccordionControl` (kategoriler: Genel, Stok ve Ürün, Ana Veri, Operasyonlar, Finans ve Raporlar, Donanım, Sistem).
  - İkonlar: `SvgImageCollection` (monokrom 16x16 vektör SVG ikonlar; emoji kullanılmaz).
  - Tema: `SkinManager` — Açık (`WXI`) ve Koyu (`WXI Dark`) tema geçişi + üst araç çubuğunda hızlı geçiş butonu.
  - Bildirimler: `AlertControl` (sağ alt köşe, işlem sonucu ve hata bildirimleri).
  - Klavye kısayolları: `F5` (Yenile), `Ctrl+F` (Tablo arama kutusuna odaklan), `Ctrl+N` (Yeni kayıt), `Ctrl+E` (Düzenle), `Del` (Silme onayı), `Ctrl+P` (PDF/Yazdır).

## 2. Ekran ve UserControl Envanteri (`XtraUserControl`)

| Ekran / UserControl | Kullanılacak DevExpress Bileşenleri | Bağlanacak Çekirdek Servisler | Temel Grid Kolonları |
|---|---|---|---|
| `DashboardView` | `ChartControl` (7 günlük satış/alış serisi), `GridControl` (kritik stoklar), `TileBar`/KPI panelleri | `DashboardService`, `FinancialLedgerService` | SKU, Marka, Ebat, Mevcut, Min. Stok |
| `ProductCatalogView` | `GridControl` + `GridView`, `SearchControl`, `LookUpEdit` filtreleri, `XtraTabControl` (detay/analitik) | `ProductCatalogService`, `ProductBulkImportService`, `TabularExportImportService` | SKU, Marka, Desen, Mevsim, Ebat, DOT, Barkod, Alış, Satış, Stok, Durum |
| `ProductEditorForm` | `XtraForm`, `LayoutControl`, `TextEdit`, `SpinEdit`, `LookUpEdit`, `CheckEdit`, `DXErrorProvider` | `ProductCatalogService`, `TireSizeParser`, `DotCodeParser`, `ProductValidator` | — (2 sekmeli form: Genel/Ebat + Fiyat/KDV) |
| `StockManagementView` | `GridControl` + `GridView` (koşullu formatlama: `<4` kırmızı, `=4` turuncu, `>4` yeşil), `DateEdit` | `StockEngine`, `StockMovementReportService`, `PdfDocumentGenerator` | Depo, SKU, Marka, Ebat, Miktar, Min. Stok, Durum |
| `SalesDocumentView` & `SalesEditorForm` | `GridControl`, `SearchLookUpEdit` (müşteri/ürün), `SpinEdit` (miktar/fiyat/iskonto), `DateEdit` | `DocumentQueryAndCrudService`, `DocumentWorkflowService`, `PdfDocumentGenerator` | Belge #, Müşteri, Depo, Kalem, Genel Toplam, Durum, Tarih |
| `PurchaseDocumentView` & `PurchaseEditorForm` | `GridControl`, `SearchLookUpEdit` (tedarikçi/ürün), `SpinEdit`, `DateEdit` | `DocumentQueryAndCrudService`, `DocumentWorkflowService`, `PdfDocumentGenerator` | Belge #, Tedarikçi, Depo, Kalem, Genel Toplam, Durum, Tarih |
| `TransferView` & `InventoryCountView` | `GridControl`, `LookUpEdit` (kaynak/hedef depo), fark sütunu koşullu renklendirme | `DocumentQueryAndCrudService`, `DocumentWorkflowService` | Belge #, Kaynak/Depo, Hedef, Kalem, Miktar/Fark, Durum, Tarih |
| `MasterDataView` (6 modül) | `GridControl`, `LayoutControl`, `DXErrorProvider` (FluentValidation hata bağlama) | `MasterDataService` | Varlığa göre Kod, Ad, Vergi No, Telefon, Bakiye, Durum |
| `FinancialLedgerView` | `GridControl`, `DateEdit` dönem seçici, tahsilat/ödeme `XtraForm` | `FinancialLedgerService` | Müşteri/Tedarikçi, Satış/Alış Toplamı, Bakiye, Brüt Kâr, Marj (%) |
| `HardwareAndLabelView` | `GridControl` (HID/COM cihazlar), `ComboBoxEdit` (ZPL/EPL/ESC-POS), `MemoEdit` önizleme | `BarcodeHardwareService`, `LabelDesignerEngine`, `Win32RawPrinter` | Cihaz Adı, Bağlantı Türü, Port, Durum |
| `AdminCenterView` | `XtraTabControl` (Kullanıcılar, Rol/İzin Matrisi, Audit Log, Yedekleme) | `AuthAndRbacService`, `BackupArchiveService` | Kullanıcı/Rol/İzin Matrisi + Audit Zaman/İşlem |

## 3. Form Doğrulama ve Servis Bağlantı Sözleşmesi
- Hiçbir `Form` veya `XtraUserControl` içine doğrudan `TreadixDbContext` veya SQL sorgusu yazılmaz.
- Her ekran `IServiceScopeFactory` üzerinden kendi scoped servislerini çözer; tüm buton olayları `async void` içinde merkezi hata yakalayıcı (`AlertControl`) ve `CancellationToken` ile çalışır.
- Form doğrulama hataları `FluentValidation` sonuçlarından doğrudan DevExpress `DXErrorProvider` bileşenine aktarılır.
