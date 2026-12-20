# Treadix — Otomatik Test Raporu

- **Son Doğrulama:** 20.12.2026 (`Release`, .NET 10.0.12)
- **Sonuç:** **44 / 44 Başarılı** (0 Başarısız, 0 Atlanan, 0 Uyarı, 0 Hata)

| Test Sınıfı | Test Sayısı | Durum | Kapsam |
|---|---:|---|---|
| `SolutionSmokeTests` | 1 | Başarılı | .NET 10 çalışma zamanı kontrolü |
| `TireSizeParserTests` | 13 | Başarılı | Standart, ticari, kompakt ebat ayrıştırma ve eski C++ öncelik hatası regresyonu |
| `DotCodeParserTests` | 7 | Başarılı | `HHYY` hafta/yıl ayrıştırma ve sınır kontrolleri |
| `FinancialCalculatorTests` | 3 | Başarılı | `decimal` yuvarlama, iskonto, KDV, belge toplamı, kâr oranı |
| `SecurityCoreTests` | 3 | Başarılı | Eski `schema.sql` PBKDF2-10k hash, v2 100k hash, RSA-2048 token doğrulama ve kurcalama testi |
| `EndToEndCoreTests` | 6 | Başarılı | Stok iş akışları, Dashboard, ZPL/EPL/ESC-POS + path traversal engeli, ZXing, PDFsharp, ClosedXML/CSV, AES-256-GCM yedekleme |
| `CoreServicesAndRbacTests` | 4 | Başarılı | 6 Master Data CRUD + FluentValidation, Ürün Kataloğu/Analitik, RBAC rol izin matrisi, Excel toplu aktarım |
| `DocumentCrudAndLedgerTests` | 6 | Başarılı | Satış/alış belge CRUD & düzenleme engeli, alış/transfer iptal geri alımı, çok kalemli yetersiz stok transaction rollback, stok hareket raporu, müşteri cari bakiye, hatalı Excel satır toleransı, akademik demo veri doğrulaması |
| `Synthetic10KBenchmarkTests` | 1 | Başarılı | 10.006 üründe sayfalama (149 ms), ebat arama (58 ms), barkod arama (66 ms) |
