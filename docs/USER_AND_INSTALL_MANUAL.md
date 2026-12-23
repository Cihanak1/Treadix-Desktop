# Treadix — Kurulum ve Kullanım Kılavuzu

## 1. Sistem Gereksinimleri ve Bağımlılıklar
- **İşletim Sistemi:** Windows 10 veya Windows 11 (64-bit)
- **Çalışma Zamanı:** .NET 10 Desktop Runtime (x64)
- **Veritabanı (Opsiyonel):**
  - *Akademik Demo Modu (Varsayılan):* Ek kurulum gerekmez; yerel SQLite (`%LOCALAPPDATA%\Treadix\data\treadix_academic_demo_v2.db`) ilk açılışta otomatik oluşturulur ve 120 ürün, 12 marka, 4 depo, 30 müşteri, 15 tedarikçi, 260 satış, 85 alış, 32 transfer ve 16 fiziksel sayım kaydıyla doldurulur.
  - *Kurumsal / Üretim Modu:* PostgreSQL 16 (Ayarlar ekranından bağlantı adresi girilerek geçilebilir).
- **Yerel Yapay Zekâ (Opsiyonel — Treadix AI Asistan için):**
  - [Ollama](https://ollama.com/) Windows kurulumu (`http://localhost:11434`)
  - Önerilen yerel model: `qwen3.5:4b` (`ollama pull qwen3.5:4b`)
  - *Not:* Ollama kurulu veya açık değilse Treadix'in diğer tüm modülleri normal şekilde çalışmaya devam eder.
- **DevExpress 26.2.3 Notu:** Uygulama DevExpress WinForms 26.2.3 bileşenleriyle derlenmiştir. Değerlendirme sürümü bilgi penceresi açılışta onaylandığında tüm ekranlar aktif olur; ticari dağıtım için geçerli DevExpress lisansı gereklidir.

## 2. Kurulum, İlk Açılış ve Kaldırma
### A. Gerçek Windows Kurulum Paketi (`TreadixSetup-1.0.0.exe` — Önerilen)
1. `02_Kurulum\TreadixSetup-1.0.0.exe` (Inno Setup 6 ile derlenmiş gerçek kurulum yürütülebilir dosyası) dosyasını çalıştırın.
2. Türkçe kurulum sihirbazında hedef dizini (varsayılan: `%LOCALAPPDATA%\TreadixApp`) ve Masaüstü kısayolu seçeneğini onaylayarak kurulumu tamamlayın. (Yönetici izni gerektirmez — `PrivilegesRequired=lowest`.)
3. Kurulum sonunda veya Başlat Menüsü / Masaüstü kısayolundan **Treadix ERP** uygulamasını başlatın.
4. Açılan `LoginForm` ekranında akademik demo hesabı (`admin` / `admin`) ile giriş yapın; 120 ürünlü akademik demo veritabanı otomatik hazırlanır.
5. **Kaldırma:** Windows **Ayarlar → Uygulamalar → Treadix ERP 1.0.0 → Kaldır** veya `%LOCALAPPDATA%\TreadixApp\unins000.exe` üzerinden temiz kaldırma yapılır.

### B. Taşınabilir (Portable) Çalıştırma
1. `01_Uygulama\` klasörünü bilgisayarınızda istediğiniz bir dizine kopyalayın.
2. `Treadix.Desktop.DevExpress.exe` (doğrudan uygulama çalıştırıcısı) dosyasına çift tıklayın.
3. Giriş ekranında akademik demo bilgileri (`admin` / `admin`) ile giriş yapın.

### C. Kaynak Koddan Derleme
```powershell
dotnet restore Treadix.slnx
dotnet build Treadix.slnx -c Release
dotnet test Treadix.slnx -c Release
dotnet run --project src/Treadix.Desktop.DevExpress/Treadix.Desktop.DevExpress.csproj -c Release
```
*(Kurulum paketini kaynak koddan yeniden derlemek için Inno Setup 6 kurulu ortamda `ISCC.exe installer\TreadixSetup.iss` çalıştırılır.)*

## 3. Temel Modüller ve Kısayollar
- **Klavye Kısayolları:** `F5` (Yenile), `Ctrl+K` / `Ctrl+F` (Global Arama), `Ctrl+N` (Yeni Kayıt), `Ctrl+E` (Düzenle), `Ctrl+P` (PDF / Yazdır).
- **Tema Değiştirme:** Sağ üst araç çubuğundaki `Koyu Tema` / `Açık Tema` butonuyla WXI ve WXI Darkness arasında geçiş yapılır; tercih otomatik kaydedilir.
- **Görsel Ekran Görüntüsü Yakalama (QA Modu):**
  ```powershell
  .\Treadix.Desktop.DevExpress.exe --qa-capture ".\EkranGoruntuleri"
  ```
  *(Açılış bilgi penceresi onaylandıktan sonra tüm ana ekranların ve düzenleme diyaloglarının açık ve koyu tema görüntülerini otomatik kaydeder.)*
