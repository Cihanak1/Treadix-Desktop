# Treadix — DevExpress WinForms Çalışma Rehberi (Bölüm A)

Bu rehber, 30 Aralık 2026 tarihindeki YMH219 Nesne Tabanlı Programlama sunumu öncesinde Treadix projesinde **gerçekten kullanılan** DevExpress WinForms 26.2.3 bileşenlerini, standart WinForms karşılıklarını, gerçek kaynak kod kesitlerini ve hocanın sorabileceği soruları çalışmak için hazırlanmıştır.

> **Önemli Dürüstlük Notu:** Bu rehberde yalnızca `src/Treadix.Desktop.DevExpress` projesinde gerçekten kullanılan bileşenler "kullanıldı" olarak anlatılır. Projede kullanılmayan bileşenler (örneğin `SearchLookUpEdit` veya `.Designer.cs` tasarım dosyaları) açıkça belirtilir.

---

## 1. Ana Pencere ve Navigasyon Bileşenleri

### 1.1. `FluentDesignForm` ve `FluentDesignFormControl`
- **Ne işe yarar?** Modern Windows 10/11 tarzında, daraltılabilir sol menüye ve entegre üst başlık çubuğuna sahip ana uygulama penceresi sunar.
- **Neden kullanıldı?** Ticari ERP uygulamalarında sol navigasyon + sağ içerik alanı düzenini tek bir kararlı kabuk içinde yönetmek ve DPI ölçeklendirmesini düzgün sağlamak için.
- **Hangi formda kullanıldı?** `src/Treadix.Desktop.DevExpress/MainShellForm.cs` (`public sealed class MainShellForm : FluentDesignForm`)
- **Standart WinForms karşılığı:** `System.Windows.Forms.Form` + manuel `SplitContainer` / `Panel` yerleşimi.
- **Gerçek kod kesiti (`MainShellForm.cs:12, 68-73`):**
```csharp
public sealed class MainShellForm : FluentDesignForm
{
    // ...
    var fluentControl = new FluentDesignFormControl
    {
        Dock = DockStyle.Top,
        Height = 42,
        FluentDesignForm = this
    };
}
```
- **Hoca sorusu & cevabı:** *"Normal `Form` yerine neden `FluentDesignForm` kullandın?"* — Sol menü (`AccordionControl`) ile üst başlık çubuğunu (`FluentDesignFormControl`) yerel olarak bütünleştirdiği, menü daraltma davranışını hazır sunduğu ve WXI temasıyla tam uyumlu çalıştığı için.

### 1.2. `AccordionControl`
- **Ne işe yarar?** Gruplanmış, ikonlu, açılıp kapanabilir ve daraltılabilir sol navigasyon menüsü oluşturur.
- **Neden kullanıldı?** 13 modülü 5 mantıksal grup altında (`GENEL`, `STOK VE ÜRÜN`, `OPERASYON VE FİNANS`, `YAPAY ZEKÂ`, `SİSTEM`) düzenli göstermek için.
- **Hangi formda kullanıldı?** `src/Treadix.Desktop.DevExpress/MainShellForm.cs` (`_accordion`)
- **Standart WinForms karşılığı:** `TreeView` veya özel `Panel` + `Button` listesi.
- **Gerçek kod kesiti (`MainShellForm.cs:77-91`):**
```csharp
_accordion = new AccordionControl
{
    Dock = DockStyle.Left,
    Width = 236,
    AllowItemSelection = true,
    ShowFilterControl = ShowFilterControl.Never,
    OptionsMinimizing = { AllowMinimizeMode = DefaultBoolean.True, State = AccordionControlState.Normal }
};
_accordion.ElementClick += OnAccordionElementClick;
```
- **Hoca sorusu & cevabı:** *"Menüden bir öğeye tıklandığında hangi ekrana gidileceğini nasıl anlıyorsun?"* — Her `AccordionControlElement` öğesinin `Tag` özelliğine modül anahtarı (`"dashboard"`, `"products"`, `"sales"` vb.) atanır; `ElementClick` olayında bu anahtar okunarak `NavigateToModuleAsync(key)` çağrılır.

### 1.3. `NavigationFrame` ve `NavigationPage`
- **Ne işe yarar?** Çok sayıda ekranı sekme başlığı göstermeden tek bir içerik alanında barındırır ve aralarında geçiş yapar.
- **Neden kullanıldı?** 13 modülü ilk açılışta değil, yalnızca tıklandığında (lazy loading) oluşturup `_loadedModules` sözlüğünde önbelleğe almak için.
- **Hangi formda kullanıldı?** `src/Treadix.Desktop.DevExpress/MainShellForm.cs` (`_navigationFrame`)
- **Standart WinForms karşılığı:** Gizli sekmeli `TabControl` veya `Panel.Controls.Clear()` + `Add()`.
- **Gerçek kod kesiti (`MainShellForm.cs:412-422`):**
```csharp
if (!_loadedModules.TryGetValue(key, out var entry))
{
    var control = factory(_serviceProvider);
    var page = new NavigationPage { Caption = control.ModuleTitle };
    page.Controls.Add(control);
    _navigationFrame.Pages.Add(page);
    entry = (page, control);
    _loadedModules[key] = entry;
}
_navigationFrame.SelectedPage = entry.Page;
```
- **Hoca sorusu & cevabı:** *"Her modül tıklamasında ekran yeniden mi oluşturuluyor?"* — Hayır, `_loadedModules` sözlüğünde tutulur; ilk tıklamada üretilir, sonraki geçişlerde mevcut `NavigationPage` öne getirilir ve `RefreshDataAsync()` ile verisi güncellenir.

---

## 2. Form ve Modül Temel Sınıfları

### 2.1. `XtraForm`
- **Ne işe yarar?** DevExpress tema motoruna (`WXI` / `WXI Darkness`) ve yüksek DPI ölçeklendirmesine tam uyumlu pencere sınıfıdır.
- **Neden kullanıldı?** Giriş ekranı ve tüm modal veri giriş diyaloglarının ana pencereyle aynı açık/koyu tema dilini paylaşması için.
- **Hangi formlarda kullanıldı?** `LoginForm`, `ProductEditorForm`, `SalesEditorForm`, `PurchaseEditorForm`, ayrıca `AdminCenterView` / `FinancialLedgerView` / `WarehouseAndTransferView` içindeki modal diyaloglar.
- **Standart WinForms karşılığı:** `System.Windows.Forms.Form`.
- **Gerçek kod kesiti (`Views/Products/ProductEditorForm.cs:14`):**
```csharp
public sealed class ProductEditorForm : XtraForm
```

### 2.2. `XtraUserControl` (Soyut `BaseModuleControl` üzerinden)
- **Ne işe yarar?** Ana pencere içine gömülebilen, tema destekli yeniden kullanılabilir ekran bileşenidir.
- **Neden kullanıldı?** Tüm 13 modül ekranının ortak davranışlarını (`ScopeFactory`, `Session`, `Notifications`, `ThemeManager`, `RunSafeAsync`) tek bir soyut sınıfta (`BaseModuleControl : XtraUserControl`) toplamak için.
- **Hangi dosyalarda kullanıldı?** `src/Treadix.Desktop.DevExpress/Views/BaseModuleControl.cs` ve ondan türeyen 13 ekran (`DashboardView`, `ProductCatalogView`, `SalesDocumentView`, `AiAssistantView` vb.).
- **Standart WinForms karşılığı:** `System.Windows.Forms.UserControl`.
- **Gerçek kod kesiti (`Views/BaseModuleControl.cs`):**
```csharp
public abstract class BaseModuleControl : XtraUserControl
{
    public abstract string ModuleTitle { get; }
    public virtual Task RefreshDataAsync(CancellationToken ct = default) => Task.CompletedTask;
}
```
- **Hoca sorusu & cevabı:** *"Burada hangi OOP ilkeleri birlikte çalışıyor?"* — **Soyutlama (Abstraction)** (`abstract class BaseModuleControl`), **Kalıtım (Inheritance)** (13 ekranın türemesi) ve **Çok Biçimlilik (Polymorphism)** (`MainShellForm`'un aktif ekranı `BaseModuleControl` üzerinden `RefreshDataAsync()` ile yenilemesi).

---

## 3. Veri Tablosu, Grafik ve Yerleşim Bileşenleri

### 3.1. `GridControl` ve `GridView`
- **Ne işe yarar?** Yüksek hacimli verileri sıralama, filtreleme, arama, sağ tık menüsü, özel biçimlendirme ve satır renklendirme ile gösteren ticari veri tablosudur.
- **Neden kullanıldı?** 120+ ürünlü katalogda (ve 10.000 ürün testinde), satış/alış belgelerinde, stok hareketlerinde ve cari hesap ekstrelerinde hızlı ve okunabilir tablo sunmak için.
- **Hangi formlarda kullanıldı?** `DashboardView`, `ProductCatalogView`, `StockManagementView`, `WarehouseAndTransferView`, `InventoryCountView`, `SalesDocumentView`, `SalesEditorForm`, `PurchaseDocumentView`, `PurchaseEditorForm`, `FinancialLedgerView`, `MasterDataView`, `AdminCenterView`.
- **Standart WinForms karşılığı:** `DataGridView`.
- **Gerçek kod kesiti (`Views/GridStyleHelper.cs:15-44`):**
```csharp
public static void ConfigureEnterpriseGrid(GridControl grid, GridView view, bool editable = false)
{
    grid.Dock = DockStyle.Fill;
    grid.MainView = view;
    view.OptionsBehavior.Editable = editable;
    view.OptionsView.EnableAppearanceEvenRow = true;
    view.RowHeight = 32;
    view.OptionsFind.FindNullPrompt = "Tabloda ara...";
    view.DataSourceChanged += (_, _) => LocalizeTurkishCaptions(view);
}
```
- **Hoca sorusu & cevabı:** *"`GridControl` ile `GridView` arasındaki fark nedir?"* — `GridControl` veriyi (`DataSource`) tutan kapsayıcıdır; `GridView` ise o verinin sütun, satır, sıralama, filtre ve renklendirme görünümünü yönetir.

### 3.2. `LayoutControl`
- **Ne işe yarar?** Etiket-giriş kutusu çiftlerini otomatik hizalayan, pencere boyutu ve DPI değiştiğinde kontrollerin üst üste binmesini engelleyen yerleşim yöneticisidir.
- **Neden kullanıldı?** `ProductEditorForm`, `HardwareAndLabelView`, `SettingsView`, `MasterDataView` ve kullanıcı ekleme diyaloglarında düzenli form hizalaması sağlamak için.
- **Standart WinForms karşılığı:** `TableLayoutPanel` veya manuel `Location`/`Size` koordinatları.
- **Gerçek kod kesiti (`Views/Hardware/HardwareAndLabelView.cs:70-77`):**
```csharp
var layout = new LayoutControl { Dock = DockStyle.Fill, Padding = new Padding(10) };
var grp = layout.Root.AddGroup("Etiket ve Yazıcı Ayarları");
grp.AddItem("Lastik Ürünü (SKU)", _cmbProduct);
grp.AddItem("Etiket Boyutu", _cmbLabelSize);
```

### 3.3. `ChartControl`
- **Ne işe yarar?** Çubuk (Bar), çizgi (Line) ve halka/pasta (Doughnut/Pie) gibi veri grafiklerini tema uyumlu çizer.
- **Neden kullanıldı?** Kontrol Paneli'nde son 7 günlük satış/alış trendini ve marka satış / depo stok dağılımını gerçek veritabanı kayıtlarından görselleştirmek için.
- **Hangi formda kullanıldı?** `src/Treadix.Desktop.DevExpress/Views/Dashboard/DashboardView.cs` (`_chartTrend`, `_chartDistribution`).
- **Standart WinForms karşılığı:** `System.Windows.Forms.DataVisualization.Charting.Chart` (eski .NET Framework).
- **Gerçek kod kesiti (`Views/Dashboard/DashboardView.cs:100-103`):**
```csharp
_chartTrend.Dock = DockStyle.Fill;
_chartTrend.BorderOptions.Visibility = DefaultBoolean.False;
_chartTrend.Titles.Add(new ChartTitle { Text = "Son 7 Günlük Satış ve Alış Trendi (₺)" });
```

### 3.4. `XtraTabControl` ve `XtraTabPage`
- **Ne işe yarar?** Bir modül içindeki ilişkili alt görünümleri sekmeler halinde düzenler.
- **Hangi formlarda kullanıldı?** `DashboardView`, `StockManagementView`, `WarehouseAndTransferView`, `FinancialLedgerView`, `MasterDataView` (6 sekme), `HardwareAndLabelView` (Görsel / Gelişmiş), `AdminCenterView` (4 sekme), `SettingsView`.
- **Standart WinForms karşılığı:** `TabControl` / `TabPage`.

---

## 4. Veri Girişi, Doğrulama ve Bildirim Bileşenleri

### 4.1. `LookUpEdit` (ve `SearchLookUpEdit` Notu)
- **Ne işe yarar?** Bir veri listesine (`DataSource`, `DisplayMember`, `ValueMember`) bağlanarak açılır tablo şeklinde seçim yapılmasını sağlar.
- **Hangi formlarda kullanıldı?** `ProductEditorForm` (marka, desen, mevsim, depo), `SalesEditorForm` (müşteri, depo, ürün), `PurchaseEditorForm`, `HardwareAndLabelView`, `AdminCenterView`, `WarehouseAndTransferView`, `InventoryCountView`.
- **Standart WinForms karşılığı:** `ComboBox`.
- **Gerçek kod kesiti (`Views/Sales/SalesEditorForm.cs:57-60`):**
```csharp
_cmbCustomer.Properties.DisplayMember = "Name";
_cmbCustomer.Properties.ValueMember = "Id";
_cmbCustomer.Properties.NullText = "Perakende / Müşteri Seçin...";
```
- **`SearchLookUpEdit` Notu:** Treadix'te `SearchLookUpEdit` **kullanılmamıştır**. Seçim listelerinde hafif ve hızlı olan `LookUpEdit`, büyük ürün katalog aramalarında ise doğrudan `ProductCatalogView` arama kutusu ve `SalesEditorForm` barkod/SKU kutusu tercih edilmiştir.

### 4.2. `TextEdit`, `MemoEdit`, `ButtonEdit`, `ComboBoxEdit`, `CheckEdit`
- **Ne işe yarar?** Tek satır metin (`TextEdit`), çok satır metin (`MemoEdit`), dahili butonlu arama kutusu (`ButtonEdit`), sabit seçenek listesi (`ComboBoxEdit`) ve onay kutusu (`CheckEdit`).
- **Standart WinForms karşılıkları:** `TextBox`, `TextBox(Multiline=true)`, `TextBox+Button`, `ComboBox`, `CheckBox`.
- **Neden kullanıldı?** `NullValuePrompt` (yer tutucu metin), `UseSystemPasswordChar`, tema uyumu ve tutarlı yükseklik desteği için.
- **Örnek kullanım:** `MainShellForm._txtGlobalSearch` (`ButtonEdit`), `AiAssistantView._txtInput` (`MemoEdit`), `LoginForm` (`TextEdit` + şifre göster/gizle).

### 4.3. `SpinEdit`
- **Ne işe yarar?** Sadece sayısal değer girilmesine izin veren, alt/üst sınır (`MinValue`/`MaxValue`), ondalık maske (`n2`) ve doğrudan `decimal` değer sunan sayı giriş kutusudur.
- **Neden kullanıldı?** Fiyat, KDV, iskonto, lastik genişliği/yanak/jant ve satış miktarı alanlarında hatalı metin girişini engellemek ve finansal `decimal` hassasiyetini korumak için.
- **Hangi formlarda kullanıldı?** `ProductEditorForm`, `SalesEditorForm`, `PurchaseEditorForm`, `HardwareAndLabelView`, `SettingsView`.
- **Standart WinForms karşılığı:** `NumericUpDown`.

### 4.4. `DateEdit`
- **Ne işe yarar?** Açılır takvim penceresiyle tarih seçimi yapar ve `tr-TR` kültüründe `dd.MM.yyyy` biçiminde gösterir.
- **Hangi formlarda kullanıldı?** `SalesDocumentView`, `PurchaseDocumentView`, `FinancialLedgerView` (tarih aralığı ve dönemlik kâr filtresi).
- **Standart WinForms karşılığı:** `DateTimePicker`.

### 4.5. `DXErrorProvider`
- **Ne işe yarar?** Doğrulama hatası olan giriş kontrollerinin yanında görsel hata ikonu ve açıklayıcı ipucu (tooltip) gösterir.
- **Hangi formda kullanıldı?** `src/Treadix.Desktop.DevExpress/Views/Products/ProductEditorForm.cs` (`_errorProvider.SetError(_txtQuickSize, ...)`).
- **Standart WinForms karşılığı:** `System.Windows.Forms.ErrorProvider`.

### 4.6. `AlertControl` ve `XtraMessageBox`
- **Ne işe yarar?** `AlertControl` sağ alt köşede kullanıcıyı kesmeyen bildirim kartı (toast) gösterir; `XtraMessageBox` tema uyumlu ve Türkçe butonlu (`Evet`/`Hayır`/`Tamam`) onay/hata penceresidir.
- **Hangi dosyada kullanıldı?** `src/Treadix.Desktop.DevExpress/Services/UiNotificationService.cs`.
- **Standart WinForms karşılığı:** `NotifyIcon` / `MessageBox`.

### 4.7. `PictureEdit`
- **Ne işe yarar?** Bitmap/PNG görselleri kenar oranı korunarak (`PictureSizeMode.Zoom`) görüntüler.
- **Hangi formlarda kullanıldı?** `MainShellForm` ve `LoginForm` (Treadix logosu), `HardwareAndLabelView` (`_picLabelPreview` — ZXing.Net canlı barkod etiketi önizlemesi).
- **Standart WinForms karşılığı:** `PictureBox`.

---

## 5. Tema, SVG İkon, Yerelleştirme, Veri Bağlama ve Event Mekanizmaları

### 5.1. Tema ve SVG İkon Yönetimi
- **Dosyalar:** `Services/DevExpressThemeManager.cs` ve `Services/BrandAssetProvider.cs`.
- **Nasıl çalışır?** `WindowsFormsSettings.TrackWindowsAppMode = DefaultBoolean.False` ayarlanarak Windows işletim sistemi temasının uygulamayı ezmesi engellenir. `UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI, SkinSvgPalette.WXI.Default)` ile açık tema, `SkinSvgPalette.WXI.Darkness` ile koyu tema anında uygulanır ve `ThemeChanged` olayıyla tüm açık ekranlar renklerini günceller.
- **SVG İkonlar:** `BrandAssetProvider.BuildNavigationSvgCollection()` metodu vektörel SVG ikonları üretir; yüksek DPI ekranlarda (%125, %150) bulanıklaşma olmaz.

### 5.2. DevExpress Türkçe Yerelleştirme
- **Dosya:** `Services/DevExpressTurkishLocalizer.cs` (ve `Services/TurkishDisplayLocalizer.cs`).
- **Nasıl çalışır?** `Program.Main` başlangıcında `CultureInfo("tr-TR")` atanır; ayrıca DevExpress'in resmî `GridLocalizer.Active` ve `Localizer.Active` sınıfları alt sınıflanarak `GridControl` sağ tık menüleri, Filtre Düzenleyici, Tarih Seçici ve `XtraMessageBox` butonları tamamen Türkçeleştirilir.

### 5.3. Veri Bağlama (Data Binding)
- **Salt okunur listelerde:** Servislerden dönen DTO listeleri doğrudan `_grid.DataSource = list;` şeklinde bağlanır (`ProductCatalogView`, `SalesDocumentView` vb.).
- **Canlı düzenlenen tablolarda:** `SalesEditorForm` ve `PurchaseEditorForm` içinde `BindingList<SaleLineRow>` kullanılır; yeni kalem eklendiğinde veya miktar değiştiğinde `GridControl` anında güncellenir.

### 5.4. Event (Olay) Kullanımı
- `AccordionControl.ElementClick` → Modül değiştirme
- `TextEdit.KeyDown` (Enter) → Barkod okutup satış satırı ekleme veya global arama
- `LookUpEdit.EditValueChanged` → Marka seçilince desenleri dinamik filtreleme (`ProductEditorForm`)
- `GridView.FocusedRowChanged` → Üst tabloda belge seçilince alt detay tablosunun güncellenmesi
- `DevExpressThemeManager.ThemeChanged` → Açık/koyu tema geçişinde tüm modüllerin kendi renklerini yenilemesi

### 5.5. Visual Studio Designer Kullanımı Hakkında Dürüst Not
- Treadix'te formlar sürükle-bırak `.Designer.cs` dosyaları yerine **kod tabanlı (programmatic / code-first)** C# sınıfları olarak yazılmıştır.
- **Neden?** (1) Tekrarlanabilir, temiz ve Git farkları (diff) kolay incelenebilir kod üretmek; (2) `GridStyleHelper` ve `DevExpressThemeManager` ile tüm 13 ekranda tek merkezden tutarlı font, boşluk ve tema standartları uygulamak; (3) DevExpress 26.2.3 bileşenlerinin .NET 10 WinForms üzerinde sürükle-bırak tasarımcı uyuşmazlığı riskini ortadan kaldırmak.
