# Değişiklik Günlüğü

Bu dosyada Treadix C# projesinde yapılan önemli değişiklikler kronolojik olarak takip edilir.

## v1.2.1 — Finans Modülü Tarih ve Saat Dilimi Düzeltmesi (R13)
- `FinancialLedgerView` içinde `DateTimeKind.Local` tarihlere `TimeSpan.Zero` verilmesinden kaynaklanan `UTC Offset` istisnası ortak `DateRangeHelper` ile kökten giderildi.
- `FinancialLedgerService` ve `DashboardService` tarih filtreleri yerel saat dilimine (`TimeZoneInfo`) duyarlı yarı-açık `[FromUtcInclusive, ToUtcExclusive)` aralığına geçirildi; gün, ay ve yıl geçişlerindeki eksik/çift sayım riski kaldırıldı.
- Finans cari ekstre PDF çıktısına seçili dönem tarih aralığı eklendi.
- Teknik İngilizce hata mesajlarının kullanıcıya sızmasını önleyen ve ayrıntıları Serilog dosyasında koruyan `UserFriendlyErrorMapper` eklendi.
- UTC, UTC+3, UTC-5 ve gün/ay/yıl geçişlerini kapsayan regresyon testleri eklendi.

## v1.2.0 — Görsel Hata Giderme ve Kullanılabilirlik İyileştirmeleri (R12)
- Üst genel arama kutusundaki üst üste binen placeholder çakışması giderildi, temizle butonu ve Enter/Esc klavye akışı düzenlendi.
- Uygulamadaki tüm 19 `LookUpEdit` açılır seçim listesi ortak `LookUpHelper` üzerinden Türkçe sütun başlıkları, yeterli açılır genişlik, içerik arama (`Contains`) ve uzun metin tooltip desteğiyle yapılandırıldı; gereksiz teknik sütunlar kaldırıldı.
- Satış, transfer ve etiket ekranlarında ürün seçim listesinde alış maliyeti (`PurchasePrice`) gizlendi; satın alma ekranında `Purchase.*` yetki denetimi korundu.
- Stok ekranında buton stilleri ve kritik stok hücre renklendirmesi (`ApplyCriticalCellAppearance`) ortak sisteme taşındı, hücre başına gereksiz font tahsisi kaldırıldı.
- Etiket tasarım ekranında yazıcı protokolü adları okunabilir hale getirildi; transfer, depo, ana veri ve yeni kullanıcı diyaloglarına `Esc` ile kapatma desteği eklendi.
- R12 görsel ve RBAC regresyon testleri eklendi (82 test: 73 geçti, 0 başarısız, 9 ortam önkoşullu atlandı).

## v1.1.0 — Native DevExpress Arayüz Revizyonu (R11)
- B — Automotive Operations tasarımı ile native DevExpress WinForms 26.2.3 arayüz, buton etkileşim sistemi, açık/koyu tema desteği ve RBAC/DI düzeltmeleri tamamlandı.

## Geliştirme Aşamasında (v1.0.0 Hedefi)
- Eski C++ projesinin analizi, parola hash algoritması (PBKDF2-HMAC-SHA256) ve API yapılarının doğrulanması tamamlandı.
- .NET 10 LTS tabanlı 9 projeli modüler solution (`Treadix.slnx`) ve GitHub Actions CI akışı oluşturuldu.
- 21 tabloluk veritabanı modelleri, lastik ebat ve DOT ayrıştırıcıları, `decimal` finansal hesaplayıcı yazıldı.
- EF Core + SQLite demo başlatıcı, `StockEngine`, belge onay/iptal iş akışları ve `DashboardService` eklendi.
- Master Data CRUD, ürün kataloğu/analitik, RBAC yetkilendirme ve Excel toplu içe aktarma servisleri geliştirildi.
- PDFsharp/MigraDoc PDF üretimi, ClosedXML/CsvHelper aktarımı, Win32 ham yazıcı, ZPL/EPL/ESC-POS etiket motoru ve şifreli yedekleme servisi eklendi.
- 38 adet xUnit testi ve 10.000 sentetik ürünlü performans testi eklendi.
- Geçici referans WPF arayüzü oluşturuldu; DevExpress WinForms geçiş planı hazırlandı.
- Tüm proje dokümantasyonu ve yeni commit kuralları Türkçeye uyarlandı.
