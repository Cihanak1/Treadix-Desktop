# Değişiklik Günlüğü

Bu dosyada Treadix C# projesinde yapılan önemli değişiklikler kronolojik olarak takip edilir.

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
