# Treadix — Lastik Satış, Stok ve Cari Hesap Yönetim Sistemi

## Proje Hakkında
Treadix, lastik satışı ve çoklu depo takibi yapan işletmeler için C# ve .NET 10 LTS kullanılarak geliştirilmiş bir masaüstü kurumsal kaynak planlama (ERP) uygulamasıdır.

Bu proje, **Fırat Üniversitesi Teknoloji Fakültesi Yazılım Mühendisliği Bölümü YMH219 Nesne Tabanlı Programlama** dersi dönem projesi olarak geliştirilmiştir.

## Projenin Amacı
Genel amaçlı stok takip programlarından farklı olarak lastik sektörüne özgü teknik bilgileri (taban genişliği, yanak oranı, jant çapı, yük ve hız endeksi, DOT üretim haftası/yılı, RunFlat ve XL) doğrudan veri modelinde işlemek; alış, satış, satış iptali, depo transferi, fiziksel sayım ve cari hesap işlemlerini tek bir atomik veritabanı işlem (`Transaction`) disiplini içinde tutarlı biçimde yönetmektir.

## Kullanılan Teknolojiler
- **Dil ve Platform:** C# / .NET 10 LTS
- **Masaüstü Arayüz:** DevExpress WinForms 26.2.3 (`FluentDesignForm`, `AccordionControl`, `NavigationFrame`, `GridControl`, `ChartControl`, `WXI` / `WXI Darkness`, resmî Türkçe `GridLocalizer` ve `Localizer` yerelleştirmesi)
- **Veritabanı ve Veri Erişimi:** PostgreSQL 16 (`Npgsql`) ve çevrimdışı akademik demo için SQLite (`Microsoft.Data.Sqlite`) + Entity Framework Core 10 (23 ilişkisel tablo)
- **Doğrulama ve Loglama:** FluentValidation 12, Serilog 4
- **Raporlama ve Dosya İşlemleri:** PDFsharp + MigraDoc 6.2 (logolu Türkçe PDF fatura/stok raporu), ClosedXML (`.xlsx` Excel içe/dışa aktarım), CsvHelper (UTF-8 BOM CSV)
- **Barkod ve Etiket:** ZXing.Net (görsel barkod etiketi önizleme), ZPL II / EPL / ESC-POS komut üretimi, `Win32RawPrinter`
- **Güvenlik ve Yedekleme:** PBKDF2-HMAC-SHA256 parola özetleme, Rol Tabanlı Yetkilendirme (RBAC), son aktif yönetici koruması, AES-256-GCM + SHA-256 şifreli `.treadixbak` yedekleme
- **Yerel Yapay Zekâ (Opsiyonel):** Ollama (`http://localhost:11434`, `qwen3.5:4b`) üzerinden internet gerektirmeyen, salt okunur ve yetki kontrollü **Treadix AI Asistan**
- **Test ve Kurulum:** xUnit (75 otomatik test) ve Inno Setup 6 (`TreadixSetup-1.0.0.exe`)

## Uygulamanın Özellikleri
- **Kontrol Paneli:** 6 canlı KPI kartı (aktif ürün, toplam stok, kritik stok, bugünkü satış, müşteri alacakları, bu ay brüt kâr), 7 günlük satış/alış grafiği, marka ve depo dağılımı, kritik stok uyarıları
- **Ürün Kataloğu ve Akıllı Ebat/DOT Ayrıştırma:** Serbest metin ebat ayrıştırma (`205/55R16 91V`, `195R14C`, `2055516`), DOT kodu doğrulama (`HHYY`), çoklu barkod, alış/toptan/satış fiyatı, Excel toplu içe/dışa aktarım ve 10.000 üründe `<250 ms` sayfalanmış arama
- **Stok, Depo Transferi ve Fiziksel Sayım:** 4 depo bazlı stok takibi, kritik stok uyarıları, tek hareket defteri, depolar arası transfer onay/iptal ve fiziksel sayım fark işleme
- **Satış, Alış ve Cari Hesap:** Barkodla çok kalemli satış/alış, `decimal` KDV/iskonto hesabı, atomik stok ve müşteri/tedarikçi bakiye güncelleme, iptal geri alımı, tahsilat/ödeme ve dönemlik brüt kâr raporu
- **Barkod ve Termal Etiket:** ZXing.Net ile canlı etiket önizlemesi ve Gelişmiş sekmesinde ham ZPL II / EPL / ESC-POS komutları
- **Kullanıcı, Güvenlik ve Şifreli Yedekleme:** Kullanıcı yönetimi, rol/yetki matrisi, denetim günlüğü ve AES-256-GCM şifreli `.treadixbak` arşiv doğrulama
- **Treadix AI Asistan:** Gerçek uygulama verileriyle salt okunur Türkçe sohbet, akışlı (streaming) yanıt, yanıt durdurma, sohbet geçmişi ve prompt injection koruması (Ollama kapalıyken diğer tüm modüller normal çalışır)

## Kurulum ve Çalıştırma
### Gereksinimler
- Windows 10 veya Windows 11 (64-bit)
- .NET 10 Desktop Runtime (x64)
- *(Opsiyonel)* Yerel Ollama + `qwen3.5:4b` modeli (AI Asistan için)
- *(Opsiyonel)* PostgreSQL 16 (kurumsal veritabanı modu için)

### A. Kurulum Paketiyle Çalıştırma (Önerilen)
1. `TreadixSetup-1.0.0.exe` (Inno Setup 6 ile üretilen Windows kurulum paketi) çalıştırılır.
2. İlk açılışta akademik demo hesabı (`admin` / `admin`) ile giriş yapılır.
3. Uygulama `%LOCALAPPDATA%\Treadix\data\treadix_academic_demo_v2.db` veritabanını (120 lastik ürünü, 12 marka, 4 depo, 30 müşteri, 15 tedarikçi, 260 satış, 85 alış, 32 transfer, 16 sayım) otomatik oluşturur.

### B. Kaynak Koddan Derleme ve Test
```powershell
dotnet restore Treadix.slnx
dotnet build Treadix.slnx -c Release
dotnet test Treadix.slnx -c Debug
dotnet run --project src/Treadix.Desktop.DevExpress/Treadix.Desktop.DevExpress.csproj -c Release
```

## Doğrulama ve Test Özeti
- **Otomatik Testler:** 75 toplam — **68 PASS**, **0 FAIL**, **7 SKIPPED** (Docker Desktop motoru kapalıyken atlanan, PostgreSQL 16 ortamında 7/7 doğrulanan entegrasyon testleri)
- **Canlı AI Doğruluk Testi (`qwen3.5:4b`):** 15/15 (%100,0) veri ve yorum doğruluğu
- **10.000 Ürün Performans Testi:** Sayfalama 149 ms, ebat arama 58 ms, barkod arama 66 ms
- **Çalışma ve Sunum Belgeleri:**
  - `docs/USER_AND_INSTALL_MANUAL.md` — Türkçe Kurulum ve Kullanım Kılavuzu
  - `docs/PRESENTATION_AND_QA_GUIDE.md` — Sunum Akışı ve 65 Hoca Soru-Cevap Bankası
  - `docs/DEVEXPRESS_CALISMA_REHBERI.md` — DevExpress WinForms Bileşen Çalışma Rehberi
  - `docs/TREADIX_IC_MIMARI_CALISMA_REHBERI.md` — Treadix İç Mimari Çalışma Rehberi
  - `docs/CHATBOT_ACCURACY_REPORT.md` — 15 Soruluk Canlı Ollama Doğruluk ve Yorum Denetimi Raporu
  - `docs/report/Treadix_Akademik_Proje_Raporu.pdf` — Akademik Proje Raporu (PDF)
  - `docs/report/Treadix_Akademik_Proje_Raporu.md` — Akademik Proje Raporu (Markdown)

## Geliştirici
**250541107 Cihan AKALIN**  
Fırat Üniversitesi Teknoloji Fakültesi  
Yazılım Mühendisliği Bölümü — 2. Sınıf (YMH219 Nesne Tabanlı Programlama)
