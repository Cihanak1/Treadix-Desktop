# Treadix — Proje Durumu (Milestone 05 Doğrulandı — Çekirdek Kapatmaya Hazır)

- **Son Güncelleme:** 20.12.2026
- **Kapsam:** Fırat Üniversitesi Yazılım Mühendisliği 2. sınıf dersi akademik masaüstü projesi (Hedef arayüz: DevExpress WinForms, .NET 10 LTS, 0 TL bütçe)
- **GitHub Deposu:** `https://github.com/Cihanak1/Treadix-Desktop` (Private — tüm commit geçmişi doğal Türkçe)
- **DevExpress Hazırlık Durumu:** Kurulum ve kullanım izni bekleniyor. 11 ekranın tamamı için bileşen listesi, servis bağlantıları, etkileşim akışları, doğrulama kuralları, standart hata mesajları, kısayollar, grid kolonları ve kabul kriterleri `docs/DEVEXPRESS_UI_BLUEPRINT.md` içinde tamamlandı.
- **Gerçek PostgreSQL 16 Doğrulaması:** Docker Desktop (`29.8.1`) ve izole `scripts/docker-compose.test.yml` (`127.0.0.1:5439`, yalnızca localhost, `tmpfs`) üzerinde **7 / 7 PostgreSQL 16 testi** başarıyla geçti; test sonunda yalnızca Treadix test konteyneri temizlendi.
- **Derleme Durumu:** `Debug` ve `Release` **0 Uyarı, 0 Hata**
- **Test Durumu:** Toplam **58 / 58 gerçek test başarılı** (**7 / 7** gerçek PostgreSQL 16 + **51 / 51** SQLite/Birim/Güvenlik/Demo/10K). PostgreSQL kapalıyken **51 Başarılı, 0 Başarısız, 7 Atlanan** (sıfır sahte PASS).
- **Çekirdek Kapanış Kararı:** **Çekirdek geliştirme (UI hariç) kapatılabilir durumdadır.** Bundan sonraki ana aşama, geçerli DevExpress WinForms kurulumu/izni sağlandığında `Treadix.Desktop.DevExpress` arayüzünün geliştirilmesidir.

## Ağırlıklı İlerleme Tablosu

| Çalışma Alanı | Ağırlık | Tamamlanma | Ağırlıklı Puan |
|---|---:|---:|---:|
| 1. Kaynak kurtarma, 29 özellik matrisi, DevExpress 11 ekran planı ve sunum senaryoları | %5 | %100 | %5,0 |
| 2. Domain modelleri, ayrıştırıcılar ve finansal kurallar | %10 | %100 | %10,0 |
| 3. Veritabanı, EF Core/Npgsql/SQLite, gerçek PostgreSQL 16 doğrulaması ve demo verisi | %15 | %100 | %15,0 |
| 4. UI'dan bağımsız tüm CRUD, belge, cari bakiye senkronizasyonu, tahsilat/ödeme, kâr/maliyet, RBAC ve aktarım servisleri | %20 | %100 | %20,0 |
| 5. Güvenlik, lisans, bütünlük ve regresyon korumaları | %8 | %98 | %7,84 |
| 6. Donanım, PDF (ticari + stok), Excel/CSV ve şifreli yedekleme motorları | %12 | %96 | %11,52 |
| 7. Nihai DevExpress WinForms arayüzü (`Treadix.Desktop.DevExpress`) | %20 | %0 *(kurulum/izin bekleniyor)* | %0,0 |
| 8. Otomatik testler (58 test: 7 PG + 51 Çekirdek), 10K performans ölçümleri ve 6 demo senaryosu doğrulaması | %10 | %98 | %9,8 |
| **TOPLAM AĞIRLIKLI TAMAMLANMA** | **%100** | — | **%79,16** *(UI hariç çekirdek: **%98,95**)* |
