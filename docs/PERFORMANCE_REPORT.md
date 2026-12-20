# Treadix — Performans Ölçüm Raporu

**Test Ortamı:** Windows x64, .NET 10.0.12, Release derleme, izole SQLite bellek içi veritabanı (10.000 ürün + 10.000 barkod + 10.000 stok = 30.000 satır)

| Ölçüm | Hedef | Ölçülen Değer (C# .NET 10) | Durum |
|---|---|---|---|
| 10.000 ürün + barkod + stok toplu yükleme | Referans | **3.935 ms** | Ölçüldü |
| 10.006 ürün içinde ilk sayfa yükleme (50 satır) | < 250 ms | **149 ms** | Başarılı |
| Lastik ebadı araması (`205/55R16`, 51 eşleşme) | < 100 ms | **58 ms** | Başarılı |
| Birebir barkod sorgusu (`8695000007777`) | < 100 ms | **66 ms** | Başarılı |
| Referans WPF soğuk açılış + demo DB hazırlığı | < 3.500 ms | **3.111 ms** | Ölçüldü |
| Referans WPF bellek kullanımı (Working Set) | < 220 MB | **190,3 MB** | Ölçüldü |
| Ticari belge PDF üretimi (`PDFsharp + MigraDoc`) | < 500 ms | **404 ms** | Başarılı |
| Şifreli `.treadixbak` arşiv yazma ve doğrulama | < 250 ms | **90 ms** | Başarılı |

*PostgreSQL ve DevExpress WinForms ekran ölçümleri kurulum tamamlandığında bu tabloya eklenecektir.*
