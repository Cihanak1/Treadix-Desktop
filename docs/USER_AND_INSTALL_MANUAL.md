# Treadix — Kurulum ve Kullanım Kılavuzu

## 1. Sistem Gereksinimleri ve Bağımlılıklar
- **İşletim Sistemi:** Windows 10 veya Windows 11 (64-bit)
- **Çalışma Zamanı:** .NET 10 Desktop Runtime (x64)
- **Veritabanı (Opsiyonel):**
  - *Akademik Demo Modu (Varsayılan):* Ek kurulum gerekmez; yerel SQLite (`%LOCALAPPDATA%\Treadix\data\treadix_demo.db`) otomatik oluşturulur.
  - *Kurumsal / Üretim Modu:* PostgreSQL 16 (Ayarlar ekranından bağlantı adresi girilerek geçilebilir).
- **Yerel Yapay Zekâ (Opsiyonel — Treadix AI Asistan için):**
  - [Ollama](https://ollama.com/) Windows kurulumu (`http://localhost:11434`)
  - Önerilen yerel model: `qwen3.5:4b` (`ollama pull qwen3.5:4b`)
  - *Not:* Ollama kurulu veya açık değilse Treadix'in diğer tüm modülleri normal şekilde çalışmaya devam eder.
- **DevExpress 26.2.3 Notu:** Uygulama DevExpress WinForms 26.2.3 bileşenleriyle derlenmiştir. Değerlendirme sürümü bilgi penceresi açılışta onaylandığında tüm ekranlar aktif olur.

## 2. Kurulum ve Çalıştırma
### A. Taşınabilir (Portable) Çalıştırma
1. `01_Uygulama\` klasörünü bilgisayarınızda istediğiniz bir dizine kopyalayın.
2. `Treadix.Desktop.DevExpress.exe` dosyasına çift tıklayın.
3. Giriş ekranında akademik demo bilgileri (`admin` / `admin`) ile giriş yapın.

### B. Kurulum ve Kaldırma Betiği (Windows)
- Kurulum için `02_Kurulum\Install-Treadix.ps1` betiğini PowerShell ile çalıştırın (`%LOCALAPPDATA%\TreadixApp` dizinine kurar ve Masaüstü kısayolu oluşturur).
- Kaldırmak için `02_Kurulum\Uninstall-Treadix.ps1` betiğini çalıştırın.
- Inno Setup kurulu bir makinede `.exe` kurulum paketi üretmek için `02_Kurulum\TreadixSetup.iss` dosyası hazırdır.

### C. Kaynak Koddan Derleme
```powershell
dotnet restore Treadix.slnx
dotnet build Treadix.slnx -c Release
dotnet test Treadix.slnx -c Release
dotnet run --project src/Treadix.Desktop.DevExpress/Treadix.Desktop.DevExpress.csproj -c Release
```

## 3. Temel Modüller ve Kısayollar
- **Klavye Kısayolları:** `F5` (Yenile), `Ctrl+K` / `Ctrl+F` (Global Arama), `Ctrl+N` (Yeni Kayıt), `Ctrl+E` (Düzenle), `Ctrl+P` (PDF / Yazdır).
- **Tema Değiştirme:** Sağ üst araç çubuğundaki `Koyu Tema` / `Açık Tema` butonuyla WXI ve WXI Darkness arasında geçiş yapılır; tercih otomatik kaydedilir.
- **Görsel Ekran Görüntüsü Yakalama (QA Modu):**
  ```powershell
  .\Treadix.Desktop.DevExpress.exe --qa-capture ".\EkranGoruntuleri"
  ```
  *(Açılış bilgi penceresi onaylandıktan sonra tüm 13 ekranın açık ve koyu tema görüntülerini otomatik kaydeder.)*
