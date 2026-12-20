# AGENTS.md — Treadix C# Geliştirme Kuralları

## Proje Özeti
- **Proje:** Treadix — Lastik ve Çoklu Depo Stok Yönetim Uygulaması
- **Kapsam:** Fırat Üniversitesi Yazılım Mühendisliği 2. sınıf dersi kapsamında geliştirilen akademik masaüstü uygulaması
- **Geliştirici:** Cihan Akalın
- **Teknoloji:** C# / .NET 10 LTS, nihai arayüz hedefi DevExpress WinForms (kurulum bekleniyor), geçici referans arayüzü WPF, PostgreSQL (EF Core + Dapper), SQLite (Demo/Test), PDFsharp + MigraDoc, ClosedXML, CsvHelper, ZXing.Net, Serilog, xUnit
- **Referans C++ Klasörü (SADECE OKUMA — DEĞİŞTİRME):** `C:\Users\cihan\Desktop\Treadix2`
- **Aktif C# Klasörü:** `C:\Users\cihan\Desktop\Treadix-CSharp`
- **GitHub Deposu:** `https://github.com/Cihanak1/Treadix-Desktop` (Private). `Cihanak1/Treadix` deposuna dokunulmaz.

## Dil ve Commit Kuralları (Kalıcı)
1. **Bütün yeni commit mesajları Türkçe yazılmalıdır.**
2. Commit mesajları kısa, anlaşılır, yapılan değişikliği doğrudan anlatan doğal cümleler olmalıdır (örnek: `Ürün arama servisi eklendi`, `Satış hesaplama hatası düzeltildi`, `README dosyası Türkçeye çevrildi`).
3. İngilizce Conventional Commits formatı zorunlu değildir; emoji, abartılı kurumsal ifadeler ve yapay başlıklar kullanılmaz.
4. Her commit gerçek ve anlamlı bir değişikliği temsil etmelidir. 230 commit hedefi korunur ancak yapay commit üretilmez.
5. Uzak depoya gönderilmiş commitler için otomatik geçmiş düzenlemesi veya force push yapılmaz.
6. Kullanıcı ve geliştirici dokümantasyonunun tamamı (`README.md`, `CHANGELOG.md`, `CONTRIBUTING.md`, `SECURITY.md`, `docs/*.md`, GitHub şablonları) sade ve anlaşılır Türkçe hazırlanır.
7. Programlama diline ait standart terimler, C# sınıf, metot, değişken ve kütüphane isimleri İngilizce olarak korunur.

## Kod Kalitesi ve Güvenlik Kuralları
1. Eski C++ projesindeki hiçbir dosya değiştirilmez, taşınmaz veya silinmez.
2. Parola, API anahtarı, lisans anahtarı, özel anahtar, bağlantı dizesi veya gerçek kullanıcı verisi GitHub'a gönderilmez.
3. Parasal hesaplamalarda `double`/`float` değil her zaman `decimal` kullanılır.
4. Tüm veritabanı, dosya, ağ ve donanım işlemleri `async`/`await` ve `CancellationToken` ile yazılır.
5. İş mantığı UI formlarına taşınmaz; servis katmanında tutulur.
6. Crackli veya doğrulanmamış DevExpress DLL'leri kullanılmaz; lisans doğrulama mekanizmaları atlatılmaz.
7. Her aşama sonunda `docs/` altındaki belgeler güncel tutulur.
