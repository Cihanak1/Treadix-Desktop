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

## 4. 11 Ekran İçin Standart Hata Mesajları ve Ekran Kabul Kriterleri

| Ekran | Temel Kullanıcı Etkileşimleri | Standart Hata / Uyarı Mesajı | Ekran Kabul Testi |
|---|---|---|---|
| `DashboardView` | `F5` yenileme, kritik stok satırına çift tıklama → `StockManagementView` | DB bağlantı hatası → `AlertControl` kırmızı uyarı | 7 günlük trend serisi ve kritik stok sayısı `DashboardService` ile birebir eşleşir |
| `ProductCatalogView` | Canlı ebat/barkod arama (`Ctrl+F`), sayfalama, Excel/PDF dışa aktar, Excel içe aktar | Bozuk Excel → satır bazlı hata listesi diyaloğu | 10.000 kayıtlı katalogda sayfa geçişi donmadan `< 250 ms` çalışır |
| `ProductEditorForm` | Serbest ebat (`205/55R16 91V`) + DOT (`1226`) anlık ayrıştırma, KDV/kâr önizleme | Geçersiz ebat/DOT → `DXErrorProvider` alan altı uyarı | Kaydet sonrası çoklu barkod ve başlangıç stoğu aynı işlemde görünür |
| `StockManagementView` | Depo/marka/kritik filtre, hızlı stok düzeltme (`F2`), hareket geçmişi + PDF | Negatif stok denemesi → "Yetersiz stok" engeli | Stok rozet renkleri (`<4` kırmızı, `=4` turuncu, `>4` yeşil) doğru boyanır |
| `SalesDocumentView` & `SalesEditorForm` | Müşteri/ürün `SearchLookUpEdit`, iskonto/KDV satır hesabı, Onayla / İptal / PDF | Stok yetersizse tüm belge rollback; onaylı belge düzenlenemez | Satış onayında hem stok düşer hem müşteri bakiyesi artar; iptalde ikisi de geri alınır |
| `PurchaseDocumentView` & `PurchaseEditorForm` | Tedarikçi/ürün seçimi, Onayla / İptal / PDF | Tekrarlanan onay/iptal → uyarı mesajı | Onayda stok artar, iptalde stok eksilir |
| `TransferView` | Kaynak/hedef depo seçimi, Onayla / İptal | Kaynak == Hedef depo → kayıt engeli | Onayda kaynak düşer/hedef artar; iptalde tersine döner |
| `InventoryCountView` | Depo seçimi → toplu mevcut stok yükleme, sayılan miktar girişi, Onayla | Negatif sayılan miktar → alan hatası | Onayda fark kadar `Adjustment` hareketi oluşur |
| `MasterDataView` (6 modül) | Ekle (`Ctrl+N`), Düzenle (`Ctrl+E`), Sil (`Del`), Arama | Geçersiz 10/11 hane dışı VKN veya e-posta → `DXErrorProvider` | Kullanılan marka/depo silinmeye çalışıldığında FK koruması anlamlı mesaj verir |
| `FinancialLedgerView` | Tahsilat/ödeme kaydı, tarih aralığı kâr/maliyet raporu | 0 veya negatif tahsilat → engellenir | Tahsilat sonrası müşteri bakiyesi ve audit log güncellenir |
| `HardwareAndLabelView` & `AdminCenterView` | HID/COM tarama, ZPL/EPL/ESC-POS test, kullanıcı/rol izin matrisi, `.treadixbak` yedek | Son aktif admin pasife alınamaz; path traversal reddedilir | Rol izin değişikliği diğer rolleri etkilemez; yedek SHA-256 doğrulanır |

