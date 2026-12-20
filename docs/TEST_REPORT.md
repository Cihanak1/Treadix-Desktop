# Treadix — Otomatik Test Raporu

- **Son Doğrulama:** 20.12.2026 (`Release`, .NET 10.0.12)
- **Sonuç:** **38 / 38 Başarılı** (0 Başarısız, 0 Atlanan, 0 Uyarı, 0 Hata)

| Test Sınıfı | Test Sayısı | Durum | Kapsam |
|---|---:|---|---|
| `SolutionSmokeTests` | 1 | Başarılı | .NET 10 çalışma zamanı kontrolü |
| `TireSizeParserTests` | 13 | Başarılı | `205/55R16 91V`, `205 55 16` (eski C++ hatası regresyonu), `195R14C`, `215/75R17.5`, kompakt formatlar |
| `DotCodeParserTests` | 7 | Başarılı | `HHYY` hafta/yıl ayrıştırma ve sınır kontrolleri |
| `FinancialCalculatorTests` | 3 | Başarılı | `decimal` yuvarlama, iskonto, KDV, belge toplamı, kâr oranı |
| `SecurityCoreTests` | 3 | Başarılı | Eski `schema.sql` PBKDF2-10k hash doğrulaması, yeni v2 100k hash, RSA-2048 token imzalama ve kurcalama testi |
| `EndToEndCoreTests` | 6 | Başarılı | Alış/satış/iptal/transfer stok akışları, Dashboard, ZPL/EPL/ESC-POS + path traversal engeli, ZXing, PDFsharp, ClosedXML/CSV, AES-256-GCM yedekleme |
| `CoreServicesAndRbacTests` | 4 | Başarılı | 6 Master Data CRUD + FluentValidation, Ürün Kataloğu/Analitik, RBAC rol izin matrisi regresyonu, Excel toplu aktarım |
| `Synthetic10KBenchmarkTests` | 1 | Başarılı | 10.006 üründe sayfalama (149 ms), ebat arama (58 ms), barkod arama (66 ms) |
