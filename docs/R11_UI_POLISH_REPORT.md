# Treadix R11 / R11.1 — Native Automotive UI & Interaction Polish Raporu

**Tarih:** 26 Aralık 2026  
**Geliştirme Dalı:** `feature/r11-native-ui-polish`  
**Hedef Uygulama:** `src/Treadix.Desktop.DevExpress` (.NET 10 LTS, DevExpress WinForms 26.2.3)  
**Tasarım Referansı:** `Treadix-DesignLab.zip` — **B (Automotive Operations)** açık ve koyu tema düzeni

---

## 1. Kapsam ve Korunan Mimari

Bu revizyon çalışan native DevExpress WinForms uygulamasının kontrollü arayüz ve etkileşim sertleştirmesidir. Tüm iş mantığı (`Domain`, `Application`, `Infrastructure`), stok motoru, satış/alış/cari hesaplamaları, veritabanı şeması, migration dosyaları, DI, RBAC, Ollama AI, WPF sürümü ve kurulum altyapısı korunmuştur. WebView / React / Electron kullanılmamıştır.

---

## 2. R11 & R11.1 Sertleştirme Özeti

### 1. Ortak Kayıt Kilidi (`SalesEditorForm` & `PurchaseEditorForm`)
- `Kaydet ve Onayla` ve `Taslak Kaydet` aynı `_isSaving` ortak işlem kilidini kullanır (`ExecuteLockedSaveAsync`).
- Kayıt sırasında alternatif kayıt butonu, `Vazgeç` butonu, `Esc` tuşu (`GridStyleHelper.EnableEscapeToClose(this, () => !_isSaving)`) ve pencere `X` / `Alt+F4` kapatması (`OnFormClosing`) güvenli biçimde engellenir; işlem bitince `finally` bloğunda temizlenir.

### 2. `TreadixButtonStyles.RunAsync` Sonuç Ayrımı & Nesil Sayacı
- `ButtonActionOutcome` (`Success`, `Error`, `Cancelled`, `NoOperation`) ayrımı eklendi.
- Kullanıcı dosya/onay diyaloğunu iptal ettiğinde (`Cancelled`) veya doğrulama hatası/boş işlem olduğunda (`NoOperation`) sahte yeşil başarı geri bildirimi gösterilmez.
- İşlem öncesi `wasEnabled` saklanır; önceden `Disabled` olan buton işlem sonunda yanlışlıkla etkinleştirilmez.
- `FeedbackGeneration` sayacı ile eski zamanlayıcının yeni bir geri bildirim durumunu (örn. `Error`) silmesi engellendi.
- Koyu temada (`WXI Darkness`) `Disabled` ve `Loading` buton metinleri için yüksek kontrastlı renk tokenları (`DisabledBtnFg=#BAC8D8`, `LoadingBtnFg=#E0ECF8`) ve keskin çizim desteği eklendi.

### 3. Gerçek RBAC Yetki Denetimi (`DashboardView`, `AppSessionContext`, `AiAssistantView`)
- Projede tanımlı gerçek izin anahtarları (`Admin.*`, `Stock.*`, `Warehouse.*`, `Sales.*`, `Purchase.*`) doğrulandı.
- `AppSessionContext`: oturum yokken varsayılan `Admin` rolü kaldırıldı (`RoleName = "Guest"`, `IsAuthenticated = false`, tüm `HasPermission` çağrıları `false`).
- `AiAssistantView`: oturum yokken `Admin.*` yedek nesnesi üretme hatası kaldırıldı; oturumsuz istekler doğrudan reddedilir.
- `DashboardView`: yetkisiz kullanıcıda finansal KPI'lar (`Günlük satış`, `Açık alacaklar`, `Brüt kâr`), finansal grafikler (`Satış ve Alış Trendi`, `Marka Dağılımı`), yetkisiz belge satırları ve ilgili hızlı işlem butonları kısıtlanır.

### 4. 1366x768 ve Koyu Tema Görsel Sertleştirme
- Trend grafiğinde tüm 7 gün tarih etiketleri (`AutoGrid = false`, `AllowHide = false`) 1366x768'de eksiksiz görünür.
- Depo stokları grafiğinde hem depo isimleri hem adetler birlikte görünür.
- 6 KPI kartı satır yüksekliği `114px` ile kesilmeden yerleşir.
- Koyu tema kritik stok (`#FFB2B0` / `#58222A`) ve kâr (`#6EE7B7`) kontrastı yükseltildi.
- `MainShellForm` sol menüsünde aktif sayfa için B tasarımına uygun sol kenar 3px otomotiv turuncu vurgu şeridi (`OnAccordionCustomDrawElement`) eklendi.
- Üst arama kutusu (`_txtGlobalSearch`) açılışta `EditValue = null` ile placeholder metnini (`Ürün, barkod veya belge ara (Ctrl+K)...`) gösterir.

### 5. Font & GDI Kaynak Hijyeni
- `DevExpressThemeManager` içindeki tüm fontlar her çağrıda `new Font(...)` üreten property'lerden tekil `static readonly Font` örneklerine dönüştürüldü.
- `BrandAssetProvider.CreateAppIcon()` tekil önbellekli hale getirilerek her diyalog açılışında HICON sızıntısı önlendi.
- `RowCellStyle`, `TreadixButtonStyles.ApplyCurrentPalette` ve `CustomDrawEmptyForeground` içindeki `new Font(...)` tahsisleri kaldırıldı.
- `MainShellForm.Dispose` içinde `ThemeChanged` ve `SessionChanged` abonelikleri temizlenir.

---

## 3. DPI ve Çözünürlük Notu

- `1366x768` ve `1920x1080` çözünürlükleri gerçek native uygulamada Açık (`WXI`) ve Koyu (`WXI Darkness`) temalarda doğrulanmıştır.
- Test makinesi tek Windows ölçekleme oturumunda (`%100`) çalıştığından gerçek `%125` / `%150` sistem ölçeklemesi manuel ortam doğrulaması gerektirir; sentetik değer uydurulmamıştır.
