# Treadix — Otomatik Test Raporu

- **Son Doğrulama:** 20.12.2026 (`Release`, .NET 10.0.12, Docker Engine 29.8.1 + PostgreSQL 16 Alpine)
- **Derleme Durumu:** `Debug` ve `Release` **0 Uyarı, 0 Hata**

## Özet Tablo (İki Ortam Ayrı Raporlanmıştır)

| Koşum Türü | Başarılı | Başarısız | Atlanan | Ortam Eksikliği Nedeniyle Çalıştırılamayan | Toplam |
|---|---:|---:|---:|---:|---:|
| **Gerçek PostgreSQL 16 Paketi** (`Category=PostgreSQL`, `127.0.0.1:5439`) | **7** | 0 | 0 | 0 | 7 |
| **SQLite / Birim / Güvenlik / Demo / 10K Paketi** (`Category!=PostgreSQL`) | **51** | 0 | 0 | 0 | 51 |
| **Toplam (PostgreSQL Açıkken Gerçek Çalıştırma)** | **58** | **0** | **0** | **0** | **58** |
| **PostgreSQL Kapalıyken Dürüst Raporlama Kontrolü** (`TREADIX_TEST_PG_URL` tanımsız) | **51** | 0 | **7** | **7** *(xUnit Skip)* | 58 |

> Not: `PostgreSqlFactAttribute` sayesinde PostgreSQL bağlantı dizesi (`TREADIX_TEST_PG_URL`) tanımlı değilse 7 PostgreSQL testi sahte biçimde `PASS` dönmez; xUnit tarafından açıkça `Atlandı (Skip)` olarak raporlanır.

## 1. Gerçek PostgreSQL 16 Entegrasyon Testleri (7 / 7 Başarılı — 8,43 sn)

| Test Metodu | Süre | Doğrulanan Davranış |
|---|---:|---|
| `PostgreSql_CreatesAllExpectedTables_And_SeedsAcademicDemoData` | 416 ms | `information_schema.tables` üzerinden 21+ tablo oluşumu ve akademik demo verisi |
| `PostgreSql_EnforcesUniqueAndForeignKeyRestrictConstraints` | 368 ms | Mükerrer SKU (`UNIQUE`) reddi ve stoklu ürün silme (`FOREIGN KEY RESTRICT`) engeli |
| `PostgreSql_PreservesDecimalPrecision_And_TimestamptzFiltering` | 687 ms | `NUMERIC(15,4)` kuruş hassasiyeti ve `TIMESTAMPTZ` tarih aralığı sorgusu |
| `PostgreSql_RollsBackMultiLineSaleTransaction_OnInsufficientStock` | 2,0 s | Çok kalemli satışta yetersiz stok halinde stok ve müşteri bakiyesinin tam geri alınması |
| `PostgreSql_PreventsNegativeStock_UnderConcurrentSerializableSales` | 411 ms | Eş zamanlı `Serializable` satış yarışında negatif stok oluşumunun engellenmesi |
| `PostgreSql_RoundTripsEncryptedBackupArchive_WithDatabaseSnapshot` | 403 ms | Canlı PostgreSQL özeti ile AES-256-GCM + SHA-256 `.treadixbak` yedekleme/geri yükleme |
| `PostgreSql_HandlesUnreachableServerGracefully` | 2,0 s | Kapalı/erişilemeyen PostgreSQL portunda çökmeden düzenli hata yakalama |

## 2. SQLite, Birim, Güvenlik, Akademik Demo ve 10K Performans Testleri (51 / 51 Başarılı — 8,83 sn)

| Test Sınıfı | Test Sayısı | Durum | Kapsam |
|---|---:|---|---|
| `SolutionSmokeTests` | 1 | Başarılı | .NET 10 çalışma zamanı kontrolü |
| `TireSizeParserTests` | 13 | Başarılı | Standart, ticari, kompakt ebat ayrıştırma ve eski C++ öncelik hatası regresyonu |
| `DotCodeParserTests` | 7 | Başarılı | `HHYY` hafta/yıl ayrıştırma ve sınır kontrolleri |
| `FinancialCalculatorTests` | 3 | Başarılı | `decimal` yuvarlama, iskonto, KDV, belge toplamı, kâr oranı |
| `SecurityCoreTests` | 3 | Başarılı | Eski `schema.sql` PBKDF2-10k hash, v2 100k hash, RSA-2048 token doğrulama ve kurcalama testi |
| `SecurityAndIntegrityRegressionTests` | 6 | Başarılı | Çift onay/çift iptal engeli, SQL injection girişimi, yetkisiz kullanıcı + son admin koruması, kurcalanmış `.treadixbak` SHA-256 reddi, bozuk Excel dosya handle güvenliği & hatalı fiyat/miktar reddi, cari tahsilat/ödeme + kâr/maliyet + fiziksel sayım + stok PDF |
| `EndToEndCoreTests` | 6 | Başarılı | Stok iş akışları, Dashboard, ZPL/EPL/ESC-POS + path traversal engeli, ZXing, PDFsharp, ClosedXML/CSV, AES-256-GCM yedekleme |
| `CoreServicesAndRbacTests` | 4 | Başarılı | 6 Master Data CRUD + FluentValidation, Ürün Kataloğu/Analitik, RBAC rol izin matrisi, Excel toplu aktarım |
| `DocumentCrudAndLedgerTests` | 6 | Başarılı | Satış/alış belge CRUD & düzenleme engeli, alış/transfer iptal geri alımı, çok kalemli yetersiz stok rollback, stok hareket raporu, müşteri cari bakiye, hatalı Excel toleransı, akademik demo verisi |
| `AcademicDemoScenariosTests` | 1 | Başarılı | Hocaya sunulacak 6 uçtan uca demo senaryosunun tek akışta tutarlılık doğrulaması |
| `Synthetic10KBenchmarkTests` | 1 | Başarılı | 10.006 üründe sayfalama (149 ms), ebat arama (58 ms), barkod arama (66 ms) |
