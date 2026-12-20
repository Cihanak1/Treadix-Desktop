# Treadix — Proje Durumu (Milestone 04 Doğrulandı)

- **Son Güncelleme:** 20.12.2026
- **Kapsam:** Fırat Üniversitesi Yazılım Mühendisliği 2. sınıf dersi akademik masaüstü projesi (Hedef arayüz: DevExpress WinForms, .NET 10 LTS, 0 TL bütçe)
- **GitHub Deposu:** `https://github.com/Cihanak1/Treadix-Desktop` (Private — tüm commit geçmişi Türkçe)
- **DevExpress Hazırlık Durumu:** Kurulum/izin bekleniyor. Tüm ekran envanteri, grid kolonları, doğrulama kuralları, kısayollar ve servis bağlantı planı `docs/DEVEXPRESS_UI_BLUEPRINT.md` içinde tamamlandı.
- **PostgreSQL Test Ortamı Durumu (Somut Engel Belgelendi):**
  - Sistemde kurulu PostgreSQL servisi yok; referans `Treadix2` staging içindeki taşınabilir PostgreSQL 18.4'te `share/postgres.bki` eksik; Docker 29.8.1 kurulu ancak Docker Desktop motoru şu an çalışmıyor.
  - İzole `scripts/docker-compose.test.yml` (sadece `127.0.0.1:5439`, `tmpfs`) ve gerçek `PostgreSqlRealIntegrationTests` (21+ tablo, `NUMERIC(15,4)`, `UNIQUE`, `TIMESTAMPTZ`, `Serializable` eş zamanlı satış testi) hazırlandı; Docker Desktop başlatıldığında tek komutla doğrulanabilir.
- **Derleme Durumu:** `Debug` ve `Release` **0 Uyarı, 0 Hata**
- **Test Durumu:** **51 / 51 xUnit testi başarılı** (0 başarısız, 0 atlanan)

## Ağırlıklı İlerleme Tablosu

| Çalışma Alanı | Ağırlık | Tamamlanma | Ağırlıklı Puan |
|---|---:|---:|---:|
| 1. Kaynak kurtarma, 29 özellik matrisi, DevExpress planı ve sunum senaryoları | %5 | %100 | %5,0 |
| 2. Domain modelleri, ayrıştırıcılar ve finansal kurallar | %10 | %98 | %9,8 |
| 3. Veritabanı, EF Core/Npgsql/SQLite, başlatıcı ve akademik demo verisi | %15 | %95 | %14,25 |
| 4. UI'dan bağımsız tüm CRUD, belge, cari, tahsilat/ödeme, kâr/maliyet, RBAC ve aktarım servisleri | %20 | %98 | %19,6 |
| 5. Güvenlik, lisans, bütünlük ve regresyon korumaları | %8 | %95 | %7,6 |
| 6. Donanım, PDF (ticari + stok), Excel/CSV ve şifreli yedekleme motorları | %12 | %92 | %11,04 |
| 7. Nihai DevExpress WinForms arayüzü (`Treadix.Desktop.DevExpress`) | %20 | %0 *(kurulum/izin bekleniyor)* | %0,0 |
| 8. Otomatik testler (51 test), 10K performans ölçümleri ve sunum hazırlığı | %10 | %90 | %9,0 |
| **TOPLAM AĞIRLIKLI TAMAMLANMA** | **%100** | — | **%76,29** *(UI hariç çekirdek: **%95,4**)* |
