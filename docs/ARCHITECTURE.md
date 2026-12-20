# Treadix — Mimari Yapı

## 1. Katmanlar
Proje, **.NET 10 LTS** üzerinde modüler katmanlı mimariyle geliştirilmektedir:

- `Treadix.Domain` — Harici bağımlılığı olmayan çekirdek katman: 21 veritabanı tablosuna karşılık gelen sınıflar, enum'lar, `TireSizeParser`, `DotCodeParser`, `FinancialCalculator` (`decimal`), domain olayları.
- `Treadix.Application` — Servis sözleşmeleri, DTO'lar ve `FluentValidation` doğrulama kuralları.
- `Treadix.Infrastructure` — `TreadixDbContext` (EF Core 10), `DatabaseBootstrapper` (PostgreSQL ve SQLite Demo), `StockEngine`, `DocumentWorkflowService`, `DashboardService`, `MasterDataService`, `ProductCatalogService`, `AuthAndRbacService`, Serilog ve `AppPaths`.
- `Treadix.Security` — `PasswordHasher` (PBKDF2-HMAC-SHA256), `RsaTokenVerifier`, `CloudLicenseClient`, `MachineFingerprintProvider`, `UpdateManifestClient`.
- `Treadix.Hardware` — `Win32RawPrinter` (`[LibraryImport("winspool.drv")]`), `LabelDesignerEngine` (ZPL II / EPL / ESC-POS), `BarcodeHardwareService` (ZXing.Net, HID, COM).
- `Treadix.Reporting` — `PdfDocumentGenerator` (PDFsharp + MigraDoc), `TabularExportImportService` (ClosedXML + CsvHelper), `ProductBulkImportService`.
- `Treadix.Backup` — `BackupArchiveService` (ZIP + SHA-256 + isteğe bağlı AES-256-GCM `.treadixbak` arşivleri).
- `Treadix.Desktop` — Geçici referans WPF arayüzü (donduruldu).
- `Treadix.Desktop.DevExpress` — *(Planlanan)* Resmi DevExpress WinForms kurulumu sonrası eklenecek nihai teslim arayüzü.
- `Treadix.Tests` — xUnit birim, entegrasyon, güvenlik ve 10.000 kayıtlı performans testleri.

## 2. Temel İlkeler
- İş mantığı arayüz formlarına yazılmaz; servis katmanından enjekte edilir.
- Parasal hesaplamalarda `decimal` ve `MidpointRounding.AwayFromZero` kullanılır.
- Tüm veritabanı, dosya, ağ ve donanım çağrıları `async`/`await` ve `CancellationToken` ile yürütülür.
- Olay abonelikleri `WeakReferenceMessenger` ile yönetilir; bellek sızıntısı ve dangling pointer riski engellenir.
