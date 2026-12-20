# Katkı ve Geliştirme Kuralları

## Kod Standartları
- Proje **.NET 10 LTS** ve nullable reference types açık olacak şekilde geliştirilir.
- Tüm parasal hesaplamalarda `decimal` kullanılır.
- Veritabanı, dosya, ağ ve donanım işlemleri `async`/`await` ve `CancellationToken` ile yazılır.
- İş mantığı arayüz formlarına yazılmaz, servis katmanında tutulur.
- C# sınıf, metot ve değişken isimleri standart İngilizce adlandırma kurallarıyla yazılır.

## Commit ve Test Kuralları
- Tüm commit mesajları kısa, anlaşılır ve doğal Türkçe olmalıdır.
- Değişiklik göndermeden önce `dotnet build Treadix.slnx -c Release` ve `dotnet test Treadix.slnx -c Release` komutları hatasız tamamlanmalıdır.
- Şifre, bağlantı bilgisi, lisans anahtarı veya gerçek kullanıcı verisi depoya eklenmez.
