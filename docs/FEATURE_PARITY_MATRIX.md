# Treadix — 29 Özellik Eşdeğerlik Matrisi (Eski C++ ↔ Yeni C#)

Sınıflandırma:
- **Tamamlandı ve test edildi**
- **Kısmen tamamlandı**
- **DevExpress arayüzü bekliyor**
- **Eksik C++ kaynakları nedeniyle doğrulanamıyor**
- **Akademik proje kapsamı dışında**

| # | Özellik | Eski C++ Karşılığı | Yeni C# Karşılığı & Servisler | Test Kanıtı | Güncel Durum |
|---:|---|---|---|---|---|
| 1 | Başlatma, DI ve çalışma zamanı kontrolü | `main.cpp` | `App.xaml.cs`, `Microsoft.Extensions.DependencyInjection` | `SolutionSmokeTests` | Tamamlandı ve test edildi |
| 2 | Ana pencere, navigasyon, favoriler ve son modüller | `shell/*` | WPF referans hazır; `Treadix.Desktop.DevExpress` planlandı | Manuel görsel doğrulama (WPF) | DevExpress arayüzü bekliyor |
| 3 | Komut paleti (`Ctrl+K`) | `ApplicationShell.cpp:31-180` | WPF `Ctrl+K` arama; DevExpress `AccordionControl` filtresi planlandı | Manuel doğrulama (WPF) | DevExpress arayüzü bekliyor |
| 4 | Tema sistemi (Açık/Koyu/Sistem) ve vektör ikonlar | `theme/*` | `ThemeService` (WPF); DevExpress `SkinManager` + `SvgImageCollection` planlandı | WPF ekran görüntüsü | DevExpress arayüzü bekliyor |
| 5 | Durum çubuğu ve canlı saat | `StatusBarController.*` | `MainWindowViewModel` + DevExpress `RibbonStatusBar` planlandı | WPF doğrulandı | DevExpress arayüzü bekliyor |
| 6 | Kullanıcı girişi, RBAC ve şifre güvenliği | `LoginDialog.*`, `AdminHomePage.cpp` | `PasswordHasher`, `AuthAndRbacService` (v2 yükseltme + son admin koruması) | `SecurityCoreTests`, `CoreServicesAndRbacTests`, `SecurityAndIntegrityRegressionTests` | Tamamlandı ve test edildi |
| 7 | Bulut lisanslama, RSA-2048 ve heartbeat | `enterprise/licensing/*` | `CloudLicenseClient`, `RsaTokenVerifier` (protokol doğrulandı, üretim anahtarı hariç) | `SecurityCoreTests` | Akademik proje kapsamı dışında *(izole korundu)* |
| 8 | Demo modu (`SQLite`) | `#ifdef TREADIX_DEMO` | `DatabaseBootstrapper` (izole SQLite + akademik demo verisi) | `DocumentCrudAndLedgerTests` | Tamamlandı ve test edildi |
| 9 | Etkileşimli başlangıç rehberi | `TutorialOverlay.*` | DevExpress `AdornerUIManager` ile planlandı | — | DevExpress arayüzü bekliyor |
| 10 | Bildirim (Toast) yöneticisi | `ToastManager.*` | DevExpress `AlertControl` ile planlandı | — | DevExpress arayüzü bekliyor |
| 11 | Genel CRUD ve sayfalanmış tablo motoru | `modules/framework/*` | `PagedResult<T>`, `MasterDataService`, `ProductCatalogService` | `CoreServicesAndRbacTests`, `Synthetic10KBenchmarkTests` | Tamamlandı ve test edildi *(DevExpress GridControl bekleniyor)* |
| 12 | Lastik ebat ve DOT ayrıştırıcıları | `TireSizeParser.h`, `DotCodeParser.h` | `TireSizeParser`, `DotCodeParser` (`[GeneratedRegex]`, öncelik hatası düzeltildi) | `TireSizeParserTests`, `DotCodeParserTests` (20 test) | Tamamlandı ve test edildi |
| 13 | CSV ve Excel (`.xlsx`) dışa/içe aktarma | `ExportDialog.*` | `TabularExportImportService` (ClosedXML + UTF-8 BOM CsvHelper) | `EndToEndCoreTests`, `SecurityAndIntegrityRegressionTests` | Tamamlandı ve test edildi |
| 14 | PDF raporlama ve yazdırma | `*PrintPreview.*` | `PdfDocumentGenerator` (PDFsharp + MigraDoc: ticari belge + stok raporu) | `EndToEndCoreTests`, `SecurityAndIntegrityRegressionTests` | Tamamlandı ve test edildi |
| 15 | 6 Ana Veri modülü (Marka, Mevsim, Desen, Depo, Tedarikçi, Müşteri) | `brand..customer` | `MasterDataService` + `DomainValidators` (FluentValidation) | `CoreServicesAndRbacTests` | Tamamlandı ve test edildi *(DevExpress formları bekleniyor)* |
| 16 | Ürün (Lastik) kataloğu, çoklu barkod ve analitik | `modules/product/*` | `ProductCatalogService` (CRUD, çoklu barkod, ebat arama, `GetAnalyticsAsync`) | `CoreServicesAndRbacTests`, `Synthetic10KBenchmarkTests` | Tamamlandı ve test edildi |
| 17 | Toplu ürün ve hızlı stok Excel aktarımı | `ProductImportDialog.*` | `ProductBulkImportService` (Tam Ürün + Hızlı Stok + hatalı satır toleransı) | `CoreServicesAndRbacTests`, `DocumentCrudAndLedgerTests` | Tamamlandı ve test edildi |
| 18 | Kontrol paneli (Dashboard) veri servisleri | `modules/dashboard/*` | `DashboardService` (gerçek 7 günlük trend, kritik stok, en çok satan ebatlar) | `EndToEndCoreTests`, `DocumentCrudAndLedgerTests`, `PostgreSqlRealIntegrationTests` | Tamamlandı ve test edildi *(DevExpress ChartControl bekleniyor)* |
| 19 | Stok yönetimi, kritik stok ve hareket raporu | `modules/stock/*` | `StockEngine`, `StockMovementReportService` | `EndToEndCoreTests`, `DocumentCrudAndLedgerTests` | Tamamlandı ve test edildi |
| 20 | Satın alma işlemleri (CRUD, onay, iptal, filtreleme) | `modules/purchase/*` | `DocumentWorkflowService`, `DocumentQueryAndCrudService` | `EndToEndCoreTests`, `DocumentCrudAndLedgerTests` | Tamamlandı ve test edildi |
| 21 | Satış işlemleri, iskonto/KDV, iade ve iptal | `modules/sales/*` | `DocumentWorkflowService`, `DocumentQueryAndCrudService`, `FinancialCalculator` | `FinancialCalculatorTests`, `DocumentCrudAndLedgerTests`, `SecurityAndIntegrityRegressionTests` | Tamamlandı ve test edildi |
| 22 | Depolar arası transfer (CRUD, onay, iptal) | `modules/transfer/*` | `DocumentWorkflowService`, `DocumentQueryAndCrudService` | `EndToEndCoreTests`, `DocumentCrudAndLedgerTests` | Tamamlandı ve test edildi |
| 23 | Fiziksel stok sayımı (toplu stok okuma, fark düzeltme) | `modules/inventory/*` | `DocumentWorkflowService`, `DocumentQueryAndCrudService` | `SecurityAndIntegrityRegressionTests` | Tamamlandı ve test edildi |
| 24 | Yönetim paneli (kullanıcı, rol, izin matrisi, audit) | `modules/admin/*` | `AuthAndRbacService` (rol matrisi bugı düzeltildi, şifre sıfırlama, son admin koruması) | `CoreServicesAndRbacTests`, `SecurityAndIntegrityRegressionTests` | Tamamlandı ve test edildi *(DevExpress ekranı bekleniyor)* |
| 25 | Yedekleme, geri yükleme, şifreleme ve bütünlük | `core/backup/*` | `BackupArchiveService` (ZIP + AES-256-GCM + SHA-256) | `EndToEndCoreTests`, `SecurityAndIntegrityRegressionTests` | Tamamlandı ve test edildi *(eski C++ trailer formatı doğrulanamıyor)* |
| 26 | Barkod okuyucu donanımı (USB HID, COM, kamera) | `modules/barcode/*` | `BarcodeHardwareService` (HID, COM, ZXing.Net); kamera soyutlaması hazır | `EndToEndCoreTests` | Kısmen tamamlandı *(fiziksel kamera/HID cihaz testi donanıma bağlı)* |
| 27 | Ham termal yazıcı (ZPL/EPL/ESC-POS) ve etiket motoru | `Win32RawPrinter`, `LabelDesignerWidget` | `Win32RawPrinter` (`LibraryImport`), `LabelDesignerEngine` (path traversal korumalı) | `EndToEndCoreTests` | Tamamlandı ve test edildi |
| 28 | Domain olayları ve denetim günlüğü | `core/events/*`, `AuditInterceptor` | `WeakReferenceMessenger` + 19 `DomainEvent` + `AuditLog` | `CoreServicesAndRbacTests`, `DocumentCrudAndLedgerTests` | Tamamlandı ve test edildi |
| 29 | PostgreSQL 21 tablo şema, cari hesap, kâr/maliyet | `schema.sql`, `DatabaseConnection` | `TreadixDbContext` (Npgsql + EF Core), `FinancialLedgerService` | `PostgreSqlRealIntegrationTests`, `SecurityAndIntegrityRegressionTests` | Tamamlandı ve test edildi |
