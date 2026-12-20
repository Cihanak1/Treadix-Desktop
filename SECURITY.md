# Güvenlik Politikası

## Temel Güvenlik Önlemleri
- Kullanıcı parolaları PBKDF2-HMAC-SHA256 ile saklanır ve sabit zamanlı (`CryptographicOperations.FixedTimeEquals`) karşılaştırma ile doğrulanır.
- Tüm veritabanı sorguları EF Core ve Dapper üzerinden parametreli olarak çalıştırılır; ham SQL birleştirmesi yapılmaz.
- Etiket şablon kayıtlarında dizin dışına çıkma (path traversal) engellenir.
- Yedek arşivleri SHA-256 özeti ile doğrulanır ve isteğe bağlı olarak AES-256-GCM ile şifrelenir.
- Hassas dosya türleri (`.env`, `*.key`, `*.pem`, `*.lic`, `appsettings.Local.json`) `.gitignore` ile takip dışı bırakılır.
- Gerçek lisans doğrulama mekanizmaları atlatılmaz; test ve sunum için ayrı demo modu kullanılır.
