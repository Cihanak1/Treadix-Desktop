# Treadix — Proje Durumu (Milestone 03 Doğrulandı)

- **Son Güncelleme:** 20.12.2026
- **Kapsam:** Fırat Üniversitesi Yazılım Mühendisliği 2. sınıf dersi akademik masaüstü projesi (Hedef arayüz: DevExpress WinForms, .NET 10 LTS, 0 TL bütçe)
- **GitHub Deposu:** `https://github.com/Cihanak1/Treadix-Desktop` (Private — tüm commit geçmişi Türkçe)
- **DevExpress Durumu:** Bilgisayarda kurulu değil ve geçerli kullanım izni bekleniyor. 30 günlük deneme sürümünün teknik olarak çalışması ile akademik lisans izni birbirinden ayrı değerlendirilmektedir; ücretli üyelik satın alınmamıştır.
- **PostgreSQL Durumu:** Makinede aktif PostgreSQL servisi kurulu değil; EF Core `Npgsql` yapılandırması hazır, izole testler ve demo sunum ortamı SQLite üzerinde doğrulanmıştır.
- **Derleme Durumu:** `Debug` ve `Release` hatasız (0 Uyarı, 0 Hata)
- **Test Durumu:** **44 / 44 xUnit testi başarılı** (10.000 sentetik ürünlü performans testi + transaction rollback + belge CRUD + cari hesap + hatalı Excel aktarım testleri dahil)

## Ağırlıklı İlerleme Tablosu

| Çalışma Alanı | Ağırlık | Tamamlanma | Ağırlıklı Puan |
|---|---:|---:|---:|
| 1. Kaynak kurtarma, analiz ve Türkçe dokümantasyon | %5 | %100 | %5,0 |
| 2. Domain modelleri, ayrıştırıcılar ve finansal kurallar | %10 | %95 | %9,5 |
| 3. Veritabanı, EF Core/Dapper, başlatıcı ve akademik demo verisi | %15 | %95 | %14,25 |
| 4. UI'dan bağımsız tam CRUD, belge, filtreleme, cari hesap, RBAC ve aktarım servisleri | %20 | %95 | %19,0 |
| 5. Güvenlik, lisans ve güncelleme protokolleri | %8 | %90 | %7,2 |
| 6. Donanım, PDF, Excel/CSV ve yedekleme motorları | %12 | %85 | %10,2 |
| 7. Nihai DevExpress WinForms arayüzü (`Treadix.Desktop.DevExpress`) | %20 | %0 *(kurulum/izin bekleniyor)* | %0,0 |
| 8. Otomatik testler, 10K performans ölçümleri ve sunum hazırlığı | %10 | %75 | %7,5 |
| **TOPLAM AĞIRLIKLI TAMAMLANMA** | **%100** | — | **%72,65** *(UI hariç çekirdek: %90,8)* |
