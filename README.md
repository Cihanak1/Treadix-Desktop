# Treadix

## Proje Hakkında
Treadix, lastik satışı ve çoklu depo takibi yapan işletmeler için C# ve .NET 10 LTS ile geliştirilen bir masaüstü stok ve operasyon yönetim uygulamasıdır.

Bu proje, Fırat Üniversitesi Yazılım Mühendisliği 2. sınıf dersi kapsamında akademik amaçla geliştirilmektedir. Daha önce C++ ve Qt 6 ile geliştirilen sürüm referans alınarak sıfırdan, daha düzenli ve test edilebilir bir C# mimarisiyle yeniden yazılmaktadır.

## Projenin Amacı
Genel stok takip programlarından farklı olarak lastik sektörüne özgü bilgileri (taban genişliği, yanak oranı, jant çapı, yük ve hız endeksi, DOT üretim haftası ve yılı, RunFlat, XL, TL/TT) doğrudan veri modelinde tutmak; alış, satış, depo transferi ve fiziksel sayım işlemlerini tek bir stok hareket defteri üzerinden hatasız yönetmektir.

## Kullanılan Teknolojiler
- **Dil ve Platform:** C# / .NET 10 LTS
- **Arayüz:** Nihai teslim hedefi **DevExpress WinForms** (kurulum aşamasında); şu an davranışsal referans ve test amaçlı çalışan **WPF** arayüzü bulunmaktadır
- **Veritabanı ve Veri Erişimi:** PostgreSQL (`Npgsql`), Entity Framework Core 10, Dapper, izole demo ve testler için SQLite (`Microsoft.Data.Sqlite`)
- **Doğrulama ve Loglama:** FluentValidation, Serilog
- **Raporlama ve Dosya İşlemleri:** PDFsharp + MigraDoc (PDF), ClosedXML (Excel `.xlsx`), CsvHelper (UTF-8 BOM CSV)
- **Barkod ve Yazıcı:** ZXing.Net, `System.IO.Ports`, Windows Print Spooler (`winspool.drv` / `LibraryImport`)
- **Test:** xUnit

## Uygulamanın Özellikleri
Mevcut aşamada çekirdek servisleri geliştirilen ve otomatik testlerle doğrulanan özellikler:

- **Lastik ve Ürün Yönetimi:** Ebat ayrıştırma (`205/55R16 91V`, `195R14C`, `2055516`), DOT kodu doğrulama (`HHYY`), çoklu barkod, alış/toptan/satış fiyatı ve KDV hesaplama, sayfalanmış arama ve filtreleme
- **Ana Veri Yönetimi:** Marka, mevsim, desen, depo, tedarikçi ve müşteri kayıtları için ekleme, güncelleme, silme ve doğrulama
- **Stok ve Operasyon İş Akışları:** Satın alma, satış, satış iptali, depolar arası transfer ve fiziksel sayım işlemlerinin transaction içinde stoklara yansıtılması ve hareket geçmişi kaydı
- **Kontrol Paneli:** Ürün, stok, kritik stok uyarısı, son 7 günlük alış/satış özeti ve son işlemler
- **Toplu Veri İçe/Dışa Aktarma:** Excel (`.xlsx`) dosyasından toplu ürün ekleme, hızlı stok güncelleme, Excel ve Türkçe uyumlu CSV dışa aktarma
- **PDF ve Etiket Çıktısı:** MigraDoc/PDFsharp ile ticari belge PDF üretimi, ZPL II / EPL / ESC-POS termal etiket komut üretimi ve Windows ham yazıcı gönderimi
- **Kullanıcı ve Yetki Yönetimi:** PBKDF2-HMAC-SHA256 parola doğrulama, rol ve izin matrisi, işlem geçmişi (audit log)
- **Yedekleme:** SHA-256 doğrulamalı ve isteğe bağlı AES-256-GCM şifreli `.treadixbak` arşiv oluşturma ve geri yükleme

## Ekran Görüntüleri
Aşağıdaki ekran görüntüsü, geçici referans olarak kullanılan çalışan WPF uygulamasından alınmıştır (1366x800, Açık Tema). DevExpress WinForms arayüzü kurulum sonrası tamamlandığında yeni ekran görüntüleri buraya eklenecektir.

![Treadix Kontrol Paneli](assets/screenshot_dashboard_light.png)

## Kurulum ve Çalıştırma
Gereksinimler:
- Windows 10 veya Windows 11 (x64)
- .NET 10 SDK

Derleme ve test komutları:
```powershell
dotnet restore Treadix.slnx
dotnet build Treadix.slnx -c Release
dotnet test Treadix.slnx -c Release
```

Geçici referans WPF arayüzünü çalıştırmak için:
```powershell
dotnet run --project src/Treadix.Desktop/Treadix.Desktop.csproj -c Release
```

## Veritabanı Kurulumu
Uygulama iki çalışma modunu destekler:
- **Demo / Test Modu (Varsayılan):** `appsettings.json` içinde `"demoMode": true` olduğunda yerel `%LOCALAPPDATA%\Treadix\data\treadix_demo.db` SQLite veritabanı otomatik oluşturulur ve örnek lastik verileri yüklenir.
- **PostgreSQL Modu:** `appsettings.json` dosyasında `"demoMode": false`, `"provider": "postgresql"` ve yerel PostgreSQL bağlantı adresi tanımlandığında 21 tabloluk şema EF Core üzerinden hazırlanır.

## Geliştirme Durumu
- Çekirdek katmanlar (Domain, Application, Infrastructure, Security, Hardware, Reporting, Backup) ve 38 adet otomatik xUnit testi (10.000 sentetik ürünlü arama testi dahil) çalışır durumdadır.
- **DevExpress WinForms Arayüzü:** Ders kapsamında zorunlu tutulan DevExpress WinForms arayüzü henüz geliştirilmemiştir; yerel DevExpress kurulumu tamamlandıktan sonra `Treadix.Desktop.DevExpress` projesi olarak eklenecektir. Mevcut WPF projesi o zamana kadar yalnızca davranışsal referans olarak korunmaktadır.
- Ayrıntılı ilerleme bilgisi `docs/PROJECT_STATUS.md` ve `docs/DEVEXPRESS_MIGRATION_PLAN.md` dosyalarında takip edilmektedir.

## Geliştirici
**Cihan Akalın**  
Fırat Üniversitesi  
Yazılım Mühendisliği 2. Sınıf
