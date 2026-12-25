# Treadix R11 — Native Automotive UI & Interaction Polish Raporu

**Tarih:** 26 Aralık 2026  
**Geliştirme Dalı:** `feature/r11-native-ui-polish`  
**Hedef Uygulama:** `src/Treadix.Desktop.DevExpress` (.NET 10 LTS, DevExpress WinForms 26.2.3)  
**Tasarım Referansı:** `Treadix-DesignLab.zip` — **B (Automotive Operations)** açık ve koyu tema düzeni

---

## 1. Kapsam ve Korunan Mimari

Bu revizyon yeni bir uygulama yazımı değil, çalışan native DevExpress WinForms uygulamasının kontrollü arayüz ve etkileşim iyileştirmesidir.

**Dokunulmayan ve tamamen korunan alanlar:**
- Tüm iş mantığı (`Treadix.Domain`, `Treadix.Application`, `Treadix.Infrastructure`)
- Stok işlem motoru (`StockEngine`), satış/alış servisleri, cari hesap hesaplamaları
- Veritabanı şeması ve migration dosyaları (PostgreSQL 16 + SQLite)
- DI mimarisi (`Program.cs`), yetkilendirme sistemi (`AuthAndRbacService`), Ollama AI asistanı
- Mevcut WPF alternatifi (`Treadix.Desktop`), tüm birim/entegrasyon testleri (`Treadix.Tests`), kurulum altyapısı (`installer/`)
- WebView / React / Electron kullanılmamıştır; arayüz %100 native DevExpress WinForms olarak kalmıştır.

---

## 2. Yapılan Arayüz ve Etkileşim İyileştirmeleri

### Aşama 1 — Ortak Tema Sistemi, SVG Kütüphanesi ve Buton Etkileşim Sistemi
- **[DevExpressThemeManager.cs](../src/Treadix.Desktop.DevExpress/Services/DevExpressThemeManager.cs):** B (Automotive Operations) açık (`WXI`) ve koyu (`WXI Darkness`) renk tokenları tek merkezde toplandı:
  - Antrasit sol ray (`#192431` / `#111923`), soğuk arduvaz yüzeyler (`#F2F4F7` / `#111820`), kart panelleri (`#FFFFFF` / `#1C2632`)
  - Turuncu ana vurgu (`#BF4319` / `#FF8B5A`), turkuaz ikincil vurgu (`#147E91` / `#4FC5D5`), kontrollü kırmızı hata (`#B33432` / `#FF9290`), yeşil başarı (`#0C754E` / `#66DBAC`)
  - Tablo hover (`#F0F4F8` / `#2B3848`), seçili satır (`#FFF0E9` / `#49332C`) ve klavye odak konturu (`#1572C9` / `#7DBBF7`)
- **[BrandAssetProvider.cs](../src/Treadix.Desktop.DevExpress/Services/BrandAssetProvider.cs):** DesignLab `treadix.svg` simge koleksiyonu (50+ 24x24 monokrom vektör ikon) renk önbellekli (`ConcurrentDictionary`) `SvgImage` üreteci ve yeni otomotiv turuncu Treadix vektör logosu eklendi.
- **[TreadixButtonStyles.cs](../src/Treadix.Desktop.DevExpress/Views/TreadixButtonStyles.cs):** Tekrar kullanılabilir **Premium Button Interaction System** eklendi:
  - **5+1 Anlamsal Varyant:** `Primary`, `Secondary`, `Ghost`, `Danger`, `Icon` (+ alış belgeleri için `Purchase`)
  - **8 Görsel Durum:** Normal, Hover, Pressed, Focused (2px erişilebilir odak konturu), Selected, Disabled, Loading, Success/Error geçici geri bildirimi
  - **Çift Tıklama Koruması:** `TreadixButtonStyles.RunAsync` ile kritik işlemlerde buton `Loading` durumuna alınır, ikinci tıklama engellenir ve `finally` bloğunda güvenle geri yüklenir. Global timer veya ağır özel render motoru kullanılmaz.
- **[GridStyleHelper.cs](../src/Treadix.Desktop.DevExpress/Views/GridStyleHelper.cs):** `EnableAppearanceHotTrackedRow`, seçili satır, odaklı hücre, boş liste mesajı (`CustomDrawEmptyForeground`), sayısal sütunların otomatik sağa hizalanması, kritik stok hücresinin seçili/hover satırda korunması (`ApplyCriticalCellAppearance`), editör odak çerçevesi (`StyleEditor`) ve modal formlar için `Esc` ile güvenli kapatma (`EnableEscapeToClose`) merkezileştirildi.

### Aşama 2 — MainShellForm ve DashboardView
- **[MainShellForm.cs](../src/Treadix.Desktop.DevExpress/MainShellForm.cs):** Mevcut `FluentDesignForm` + `AccordionControl` + `NavigationFrame` mimarisi korunarak:
  - Kalıcı antrasit sol ray, üstte TREADIX vektör marka alanı, altta kullanıcı avatarı/rol profil alanı
  - 3 ana navigasyon grubu: `OPERASYON`, `TİCARİ İŞLEMLER`, `YÖNETİM VE ARAÇLAR`
  - Aktif sayfa turuncu ikon vurgusu, açılır/daraltılabilir sol menü düğmesi
  - Üst çubukta `Ctrl+K` genel arama, Demo/PostgreSQL durum etiketi, kritik stok sayaçlı `Uyarı (N)` düğmesi, tek tıkla tema değiştirme (`WXI` / `WXI Darkness`)
  - Native alt durum çubuğu (veri kaynağı, aktif modül, aktif ürün sayısı, klavye kısayolları `F1/F2/F3/Ctrl+K/F5`, canlı saat)
- **[DashboardView.cs](../src/Treadix.Desktop.DevExpress/Views/Dashboard/DashboardView.cs):**
  - Hızlı işlem çubuğu (`Yeni Satış F2`, `Yeni Alış F3`, `Lastik Ekle F4`, `Transfer`, `Sayım`, `Asistana Sor F6`)
  - 6 gerçek veri tabanlı ve yetki kontrollü KPI kartı: **Toplam lastik**, **Stok değeri** (gerçek alış maliyeti toplamı), **Kritik stok**, **Günlük satış**, **Açık alacaklar**, **Brüt kâr**
  - 3 yan yana grafik: **Satış ve Alış Trendi (Son 7 Gün)**, **Marka Dağılımı (Doughnut)**, **Depo Stokları (Yatay Bar)**
  - 2 iş listesi: **Kritik Stok · Acil Tedarik** (`! X · Kritik` rozetli) ve **Son Ticari İşlemler** (gerçek satış ve alış belgeleri kronolojik)

### Aşama 3, 4 ve 5 — Modül Ekranları ve Diyaloglar
- **Ürün Kataloğu & Editör:** [ProductCatalogView.cs](../src/Treadix.Desktop.DevExpress/Views/Products/ProductCatalogView.cs), [ProductEditorForm.cs](../src/Treadix.Desktop.DevExpress/Views/Products/ProductEditorForm.cs)
- **Ticari Belgeler, Depo, Sayım, Finans:** [SalesDocumentView.cs](../src/Treadix.Desktop.DevExpress/Views/Sales/SalesDocumentView.cs), [SalesEditorForm.cs](../src/Treadix.Desktop.DevExpress/Views/Sales/SalesEditorForm.cs), [PurchaseDocumentView.cs](../src/Treadix.Desktop.DevExpress/Views/Purchases/PurchaseDocumentView.cs), [PurchaseEditorForm.cs](../src/Treadix.Desktop.DevExpress/Views/Purchases/PurchaseEditorForm.cs), [WarehouseAndTransferView.cs](../src/Treadix.Desktop.DevExpress/Views/Warehouse/WarehouseAndTransferView.cs), [InventoryCountView.cs](../src/Treadix.Desktop.DevExpress/Views/Warehouse/InventoryCountView.cs), [FinancialLedgerView.cs](../src/Treadix.Desktop.DevExpress/Views/Finance/FinancialLedgerView.cs)
- **AI Asistan, Yönetim, Ayarlar, Giriş:** [AiAssistantView.cs](../src/Treadix.Desktop.DevExpress/Views/Ai/AiAssistantView.cs), [AdminCenterView.cs](../src/Treadix.Desktop.DevExpress/Views/Admin/AdminCenterView.cs), [SettingsView.cs](../src/Treadix.Desktop.DevExpress/Views/Settings/SettingsView.cs), [LoginForm.cs](../src/Treadix.Desktop.DevExpress/Views/Auth/LoginForm.cs)

---

## 3. Gerçek Native Ekran Görüntüleri (Önce / Sonra)

Tüm ekran görüntüleri gerçek `Treadix.Desktop.DevExpress.exe` (Release) ikilisinden `--qa-capture` ile doğrudan yakalanmıştır (tarayıcı prototipi kullanılmamıştır):
- **Önce (Baseline):** `docs/screenshots_R11_polish/before/` (37 PNG — Light & Dark, 1366x768, 1920x1080 ve modal diyaloglar)
- **Sonra (R11 Polish):** `docs/screenshots_R11_polish/after/` (37 PNG — Light & Dark, 1366x768, 1920x1080 ve modal diyaloglar)

---

## 4. DPI ve Çözünürlük Doğrulaması

- **Doğrulanan çözünürlükler:** `1366x768` (tüm 13 modül, Light + Dark) ve `1920x1080` (`15_dashboard_1920x1080_light.png`).
- **DPI Ölçekleme:** Uygulama `PerMonitorV2` ve `AutoScaleMode.Dpi` ile derlenmektedir; `DevExpressThemeManager.DpiScale` yardımcı metodu eklidir.
- **Sınırlama Notu:** Test makinesinde Windows oturumu tek ölçekleme faktöründe (%100) çalıştığından gerçek `%125` ve `%150` Windows sistem ölçeklemesi ile `1440x900` fiziksel monitör geçişi manuel ortam doğrulaması gerektirir; sentetik değer uydurulmamıştır.
