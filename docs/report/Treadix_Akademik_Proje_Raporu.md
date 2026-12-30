**FIRAT ÜNİVERSİTESİ**

**TEKNOLOJİ FAKÜLTESİ**

Yazılım Mühendisliği Bölümü

**YMH219 – NESNE TABANLI PROGRAMLAMA**

Dersi Proje Uygulaması ve Dokümantasyonu

**TREADIX**

**Lastik Satış, Stok ve Cari Hesap Yönetim Sistemi**

(Sürüm 1.2.1 — Nihai Akademik Teslim Raporu)

**Geliştiren**

**250541107 Cihan AKALIN**

2. Sınıf

**Proje Yürütücüleri**

**Dr. Öğr. Üyesi V. Cem BAYDOĞAN**

**Arş. Gör. Beyzanur DURMUŞ**

**ARALIK – 2026**

## ÖNSÖZ VE TEŞEKKÜR

Hayatım boyunca ve bu çalışma süresince desteklerini esirgemeyen ailem ve arkadaşlarıma, YMH219 Nesne Tabanlı Programlama dersi boyunca yol gösterici geri bildirimleriyle projemin olgunlaşmasına katkı sağlayan proje yürütücülerim Dr. Öğr. Üyesi V. Cem BAYDOĞAN ve Arş. Gör. Beyzanur DURMUŞ hocalarıma teşekkür ederim. Bu projeyi gerçekleştirme aşamasında yararlandığım her kaynağı, kütüphaneyi ve yapay zekâ destekli geliştirme araçlarını Kaynaklar kısmında dürüst biçimde bildirdiğimi taahhüt ederim.

**Cihan AKALIN
250541107 — Elazığ, Aralık 2026**

## İÇİNDEKİLER

- 1. GİRİŞ
  - 1.1. Projenin Tanıtılması
  - 1.2. Projenin Amacı
  - 1.3. Projenin Kapsamı ve Güncel Durum Özeti
  - 1.4. Kullanılan Teknolojiler
- 2. PROJE PLANI
  - 2.1. Sistemin Kullanıcıları ve Rol Yapısı (RBAC)
  - 2.2. Gantt İş Akış Diyagramı
  - 2.3. İşlevsel ve İşlevsel Olmayan İhtiyaçlar
  - 2.4. UML Diyagramları
- 3. PROJENİN GERÇEKLEŞTİRİLMESİ
  - 3.1. Nesne Tabanlı Programlama İlkelerinin Projede Uygulanması
  - 3.2. Modüllerin ve Tüm Formların Tasarımı (Güncel v1.2.1 Ekran Görüntüleri)
    - 3.2.1. Giriş Ekranı (LoginForm)
    - 3.2.2. Ana Ekran, Sol Navigasyon ve Kontrol Paneli (MainShellForm & DashboardView)
    - 3.2.3. Koyu Tema Görünümü (WXI Darkness)
    - 3.2.4. Geniş Ekran Kontrol Paneli (1920×1080)
    - 3.2.5. Ürün Kataloğu (ProductCatalogView)
    - 3.2.6. Yeni Ürün Ekleme ve Düzenleme (ProductEditorForm)
    - 3.2.7. Stok Yönetimi (StockManagementView)
    - 3.2.8. Depolar ve Transfer Yönetimi (WarehouseAndTransferView)
    - 3.2.9. Fiziksel Stok Sayımı (InventoryCountView)
    - 3.2.10. Satış Belgeleri (SalesDocumentView)
    - 3.2.11. Satış Belgesi Oluşturma ve Açılır Ürün Listesi (SalesEditorForm)
    - 3.2.12. Satın Alma Belgeleri (PurchaseDocumentView)
    - 3.2.13. Satın Alma Belgesi Oluşturma (PurchaseEditorForm)
    - 3.2.14. Cari Hesap ve Finans (FinancialLedgerView — R13 Sonrası)
    - 3.2.15. Ana Veri Yönetimi (MasterDataView)
    - 3.2.16. Yapay Zekâ Asistanı (AiAssistantView)
    - 3.2.17. Barkod ve Termal Etiket Yönetimi (HardwareAndLabelView)
    - 3.2.18. Kullanıcı, Yetki, Yedekleme ve Ayarlar (AdminCenterView & SettingsView)
  - 3.3. Veritabanı Tasarımı ve ER Diyagramı
  - 3.4. Çıktılar, PDF Fatura Örneği, Otomatik Testler ve Performans Ölçümleri
- 4. PROJEDE ÖNGÖRÜLEN EKSİKLİKLER
  - 4.1. Planlanan Modüllerin Tamamlanma Durumu ve Ortam Bağımlı Doğrulamalar
  - 4.2. Gelecekte Eklenebilecek Özellikler
- 5. PROJE TESLİMİ
  - 5.1. Kaynak Kod, GitHub Deposu ve Sürüm Eşleşmesi
  - 5.2. Kurulum Paketi (TreadixSetup-1.2.1.exe) ve Kurulum Adımları
- 6. SONUÇ
- 7. KAYNAKLAR

# 1. GİRİŞ

## 1.1. Projenin Tanıtılması

Treadix, lastik satışı ve çoklu depo işletmeciliği yapan otomotiv firmalarının günlük operasyonlarını tek bir Windows masaüstü uygulamasından yönetebilmesi için C# ve .NET 10 LTS teknolojileriyle geliştirilen kurumsal bir stok, ticari belge ve cari hesap yönetim sistemidir. Uygulamanın ana kullanıcı arayüzü DevExpress WinForms 26.2.3 bileşenleriyle tamamen yerli (native) olarak geliştirilmiştir.

## 1.2. Projenin Amacı

Lastik sektöründe ürünler yalnızca barkodla değil; genişlik, yanak yüksekliği, jant çapı, yük/hız endeksi (ör. 205/55R16 91V) ve üretim haftasını gösteren DOT kodu (ör. 1226) gibi teknik ölçülerle takip edilir. Treadix'in amacı; çoklu depo stok takibi, atomik (transaction korumalı) satış/alış/transfer/sayım iş akışları, müşteri/tedarikçi cari hesapları, brüt kâr marjı raporlaması, termal barkod etiketi üretimi ve rol tabanlı erişim kontrolüyle (RBAC) güvenli yerel yapay zekâ asistanını tek çatı altında toplamaktır.

## 1.3. Projenin Kapsamı ve Güncel Durum Özeti

| Proje Özelliği | Güncel Doğrulanmış Değer (v1.2.1) |
| --- | --- |
| Sürüm Numarası | 1.2.1 (Assembly / Setup eşleşmiş) |
| GitHub Deposu & Geçmiş | https://github.com/Cihanak1/Treadix-Desktop — 112 commit (HEAD: 3cdf875) |
| Solution Yapısı | 10 kaynak projesi (76 C# dosyası) + 1 test projesi (Treadix.Tests) |
| Kullanıcı Arayüzü | DevExpress WinForms 26.2.3 (13 modül, WXI Açık ve WXI Darkness Koyu tema) |
| Veritabanı | EF Core 10 ile 22 tablo — SQLite (Demo/Test) ve PostgreSQL 16 (Kurumsal) |
| Akademik Demo Veri Kümesi | 120 ürün, 12 marka, 4 depo, 30 müşteri, 15 tedarikçi, 260 satış, 85 alış, 32 transfer, 16 sayım |
| Otomatik Test Sonuçları | Toplam 87 xUnit testi: 87 geçti, 0 başarısız, 0 atlandı (7 gerçek PostgreSQL 16 + 2 canlı Ollama dahil) |
| Kurulum Paketi | Inno Setup 6 ile üretilen TreadixSetup-1.2.1.exe (64,52 MB, Türkçe sihirbaz) |

## 1.4. Kullanılan Teknolojiler

- **Programlama Dili ve Platform:** C# 14 / .NET 10 LTS (net10.0-windows).
- **Masaüstü Arayüzü:** DevExpress WinForms 26.2.3 (FluentDesignForm, AccordionControl, NavigationFrame, GridControl, ChartControl, LookUpEdit, LayoutControl, WXI / WXI Darkness).
- **Veri Erişimi ve Veritabanı:** Entity Framework Core 10, SQLite (kurulumsuz akademik demo ve hızlı testler), PostgreSQL 16 (Npgsql) ve FluentValidation.
- **Raporlama, Donanım ve Güvenlik:** PDFsharp + MigraDoc (PDF fatura/ekstre), ClosedXML + CsvHelper (Excel/CSV), ZXing.Net (Code-128 barkod), ZPL II / EPL / ESC-POS etiket motoru, PBKDF2-HMAC-SHA256 (100.000 iterasyon) parola hash, AES-256-GCM şifreli yedekleme ve Serilog günlükleme.
- **Yerel Yapay Zekâ Entegrasyonu:** Yerel Ollama REST API (localhost:11434) üzerinden qwen3.5:4b dil modeli (model tarafımızdan eğitilmemiş, mevcut yerel model RBAC salt-okunur bağlamla entegre edilmiştir).

# 2. PROJE PLANI

## 2.1. Sistemin Kullanıcıları ve Rol Yapısı (RBAC)

- **Yönetici (Admin.*):** Tüm modüllere, kullanıcı/rol matrisine, denetim günlüğüne, AES-256 şifreli yedeklemeye ve finansal kâr analizlerine tam erişir.
- **Satış Temsilcisi (Sales.*):** Satış belgeleri, müşteri carileri ve tahsilat işlemlerini yürütür; alış maliyetlerini (PurchasePrice) ve satın alma verilerini göremez.
- **Depo Görevlisi (Stock.*, Warehouse.*):** Stok takibi, hızlı giriş/çıkış, depolar arası transfer, fiziksel sayım ve barkod etiketleme yapar; ticari kâr ve cari bakiyelere erişemez.
- **Satın Alma Uzmanı (Purchase.*):** Tedarikçi kayıtları ve satın alma belgelerini yönetir; satış cirosu ve müşteri alacaklarına erişemez.

## 2.2. Gantt İş Akış Diyagramı

![Şekil 1: Treadix ERP 14 Haftalık Geliştirme Gantt İş Akış Diyagramı](images/sekil_01.png)

*Şekil 1: Treadix ERP 14 Haftalık Geliştirme Gantt İş Akış Diyagramı*

## 2.3. İşlevsel ve İşlevsel Olmayan İhtiyaçlar

- **İşlevsel İhtiyaçlar (Olmazsa Olmazlar):** Çoklu depo stok takibi, lastik ebat/DOT ayrıştırma, çoklu barkod, satış/alış/transfer/sayım belge iş akışları, müşteri/tedarikçi cari hesapları, dönemlik brüt kâr marjı hesaplama, PDF fatura ve Excel aktarımı, RBAC yetkilendirme.
- **İşlevsel Olmayan İhtiyaçlar:** Tüm parasal alanlarda decimal hassasiyeti, tüm I/O işlemlerinde async/await + CancellationToken, 10.000 üründe milisaniye altı arama performansı, açık/koyu tema ve yüksek DPI uyumu, PBKDF2 parola güvenliği ve kullanıcı dostu Türkçe hata yönetimi.

## 2.4. UML Diyagramları

![Şekil 2: UML Sınıf Diyagramı (Class Diagram — Güncel v1.2.1 Sınıfları)](images/sekil_02.png)

*Şekil 2: UML Sınıf Diyagramı (Class Diagram — Güncel v1.2.1 Sınıfları)*

![Şekil 3: UML Aktivite Diyagramı (Activity Diagram — Satış Onay ve Transaction Akışı)](images/sekil_03.png)

*Şekil 3: UML Aktivite Diyagramı (Activity Diagram — Satış Onay ve Transaction Akışı)*

![Şekil 4: UML Kullanım Senaryosu Diyagramı (Use Case & RBAC)](images/sekil_04.png)

*Şekil 4: UML Kullanım Senaryosu Diyagramı (Use Case & RBAC)*

![Şekil 5: UML Sıralama Diyagramı (Sequence Diagram — Giriş ve PBKDF2 Doğrulama)](images/sekil_05.png)

*Şekil 5: UML Sıralama Diyagramı (Sequence Diagram — Giriş ve PBKDF2 Doğrulama)*

![Şekil 6: UML Etkileşim Diyagramı (Interaction Diagram — Modül Geçişi ve Olaylar)](images/sekil_06.png)

*Şekil 6: UML Etkileşim Diyagramı (Interaction Diagram — Modül Geçişi ve Olaylar)*

# 3. PROJENİN GERÇEKLEŞTİRİLMESİ

## 3.1. Nesne Tabanlı Programlama İlkelerinin Projede Uygulanması

YMH219 Nesne Tabanlı Programlama dersi kapsamında teorik kavramlar doğrudan Treadix mimarisinin çalışan bileşenlerine uygulanmıştır:

- **Sınıf ve Nesne (Class & Object):** Product, Customer, Sale, StockEngine, LoginForm gibi 76 C# dosyasında domain varlıkları ve servisler modellenmiş; çalışma zamanında new ve DI konteyneri üzerinden nesneler üretilmiştir.
- **Constructor (Yapıcı Metot):** Tüm servisler bağımlılıklarını (TreadixDbContext, IStockEngine, IPasswordHasher) constructor üzerinden Dependency Injection ile alır; formlar açılış düzenini constructor'da kurar.
- **Kapsülleme (Encapsulation):** LoginForm.AuthenticatedSession ve SalesEditorForm.CreatedSaleId özellikleri { get; private set; } ile korunmuştur. SalesEditorForm._isSaving kilidi çift tıklamayı, StockEngine negatif stok oluşumunu ve FinancialCalculator geçersiz iskonto/fiyatları engeller.
- **Kalıtım (Inheritance):** Tüm veritabanı varlıkları AuditableEntity soyut sınıfından (Id, CreatedAt, UpdatedAt) kalıtım alır. 13 modül ekranının tamamı BaseModuleControl : XtraUserControl sınıfından türeyerek tema, DPI ve güvenli çalıştırma altyapısını paylaşır.
- **Çok Biçimlilik (Polymorphism):** MainShellForm aktif ekranı BaseModuleControl referansıyla tutar; menüye tıklandığında await entry.Control.RefreshDataAsync() çağrısı çalışma zamanında o an aktif olan modülün kendi override ettiği metodunu çalıştırır.
- **Soyutlama (Abstraction) ve Interface:** IStockEngine, IPasswordHasher, IAiAssistantService, ITreadixDataContextProvider ve IRawPrinter arayüzleriyle somut sınıflardan bağımsız sözleşmeler kurulmuş; BaseModuleControl ve AuditableEntity sınıfları abstract yapılmıştır.
- **Property ve Erişim Belirleyiciler:** public (dış servis arayüzü), private (form alanları ve kilitler), protected (BaseModuleControl.ScopeFactory ve RunSafeOutcomeAsync), internal (Program sınıfı) ve readonly/sealed/const/static anahtar kelimeleri yerinde kullanılmıştır.
- **Event, Delegate ve Lambda:** MainShellForm.LogoutRequested ve DevExpressThemeManager.ThemeChanged olayları, Func/Action delegate'leri ve lambda ifadeleri (=>) sınıflar arasında gevşek bağlı iletişim sağlar.
- **Exception Handling (try-catch-finally):** BaseModuleControl.RunSafeOutcomeAsync ve UserFriendlyErrorMapper tüm istisnaları yakalar; teknik ayrıntıyı Serilog günlüğüne kaydedip kullanıcıya anlaşılır Türkçe mesaj gösterir, finally bloğunda bekleme imlecini sıfırlar.
- **Koleksiyonlar, Generic, LINQ ve Async/Await:** PagedResult<T> generic sayfalama kaydı, BindingList<SaleLineRow> canlı tablo listesi, Dictionary modül önbelleği, HashSet yetki kümesi, EF Core LINQ sorguları (Include/Where/GroupBy) ve tüm I/O işlemlerinde async/await + CancellationToken kullanılmıştır.

**`src/Treadix.Desktop.DevExpress/Views/BaseModuleControl.cs` (Satır 10–30) — Abstract Taban Sınıf, Kalıtım ve Protected Kapsülleme**

```csharp
public abstract class BaseModuleControl : XtraUserControl
{
    protected IServiceScopeFactory ScopeFactory { get; }
    protected AppSessionContext Session { get; }
    protected UiNotificationService Notifications { get; }
    protected DevExpressThemeManager ThemeManager { get; }

    private CancellationTokenSource? _loadCts;

    public abstract string ModuleTitle { get; }
    public virtual string ModuleSubtitle => "Treadix Kurumsal Lastik ve Depo Yönetimi";

    protected BaseModuleControl(
        IServiceScopeFactory scopeFactory,
        AppSessionContext session,
        UiNotificationService notifications,
        DevExpressThemeManager themeManager)
    {
        ScopeFactory = scopeFactory;
        Session = session;
        Notifications = notifications;
```

**`src/Treadix.Infrastructure/Services/DocumentWorkflowService.cs` (Satır 50–72) — Interface (`IStockEngine`), Transaction ve Async/Await**

```csharp
}

public async Task ConfirmSaleAsync(long saleId, long actorUserId, bool allowNegative = false, CancellationToken ct = default)
{
    await using var tx = await _db.Database.BeginTransactionAsync(ct);
    var sale = await _db.Sales.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == saleId, ct)
        ?? throw new InvalidOperationException($"Satış belgesi #{saleId} bulunamadı.");

    if (sale.Status != DocumentStatus.Pending)
        throw new InvalidOperationException("Yalnızca beklemedeki (Pending) satışlar onaylanabilir.");
    if (sale.Items.Count == 0)
        throw new InvalidOperationException("Kalem içermeyen satış belgesi onaylanamaz.");

    foreach (var item in sale.Items)
    {
        await _stockEngine.ApplyMovementAsync(
            item.ProductId, sale.WarehouseId, actorUserId,
            StockMovementType.Sale, -item.Quantity,
            $"Satış #{sale.Id}", saleId: sale.Id, allowNegative: allowNegative, ct: ct);
    }

    sale.Status = DocumentStatus.Confirmed;
    sale.UpdatedAt = DateTimeOffset.UtcNow;
```

**`src/Treadix.Domain/Finance/FinancialCalculator.cs` (Satır 67–87) — Decimal Hassasiyetiyle Brüt Kâr Marjı ve Maliyet Kâr Oranı Ayrımı**

```csharp
/// <summary>
/// Brüt kâr marjı (%): ((Net Satış - Maliyet) / Net Satış) * 100.
/// Net satış sıfır veya negatifse 0 döner.
/// </summary>
public static decimal CalculateGrossMarginPercent(decimal cost, decimal netRevenue)
{
    if (netRevenue <= 0m) return 0m;
    return decimal.Round(((netRevenue - cost) / netRevenue) * 100m, 2, MidpointRounding.AwayFromZero);
}

/// <summary>
/// Maliyet üzerinden kâr oranı / Markup (%): ((Satış Fiyatı - Alış Maliyeti) / Alış Maliyeti) * 100.
/// Alış maliyeti sıfır veya negatifse 0 döner.
/// </summary>
public static decimal CalculateMarkupPercent(decimal cost, decimal salePrice)
{
    if (cost <= 0m) return 0m;
    return decimal.Round(((salePrice - cost) / cost) * 100m, 2, MidpointRounding.AwayFromZero);
}

/// <summary>
```

## 3.2. Modüllerin ve Tüm Formların Tasarımı (Güncel v1.2.1 Ekran Görüntüleri)

Aşağıdaki 18 ekran görüntüsünün tamamı R12 (genel arama çubuğu ve 19 LookUpEdit açılır seçim listesi düzeltmesi) ve R13 (yerel saat dilimi UTC dönüşümü ve %20,04 brüt kâr marjı düzeltmesi) sonrasında güncel v1.2.1 Release DevExpress WinForms uygulamasından alınmıştır.

### 3.2.1. Giriş Ekranı (LoginForm)

![Şekil 7: Giriş Ekranı (LoginForm : XtraForm)](images/sekil_07.png)

*Şekil 7: Giriş Ekranı (LoginForm : XtraForm)*

Kullanıcı doğrulama ve rol yetkilerinin yüklenmesini sağlar. PictureEdit (marka logosu), TextEdit (kullanıcı adı), ButtonEdit (parola gizleme ve Göster/Gizle iç butonu) ve SimpleButton (Giriş Yap) kullanılmıştır. Giriş butonuna basıldığında AuthAndRbacService.LoginAsync üzerinden PBKDF2-HMAC-SHA256 doğrulaması yapılır ve başarılıysa MainShellForm açılır.

### 3.2.2. Ana Ekran, Sol Navigasyon ve Kontrol Paneli (MainShellForm & DashboardView)

![Şekil 8: Ana Ekran, Sol Menü (AccordionControl) ve Kontrol Paneli (DashboardView — Açık Tema)](images/sekil_08.png)

*Şekil 8: Ana Ekran, Sol Menü (AccordionControl) ve Kontrol Paneli (DashboardView — Açık Tema)*

FluentDesignForm tabanlı ana kabukta solda daraltılabilir antrasit AccordionControl menüsü, üstte Ctrl+K genel arama (ButtonEdit), bildirim ve tema butonları, ortada ise NavigationFrame içinde 6 KPI kartı (%20,04 brüt marj dahil), 3 ChartControl grafiği (7 günlük trend, marka donut, depo bar) ve 2 özet tablo yer alır.

### 3.2.3. Koyu Tema Görünümü (WXI Darkness)

![Şekil 9: Kontrol Paneli — WXI Darkness Koyu Tema (1366×768)](images/sekil_09.png)

*Şekil 9: Kontrol Paneli — WXI Darkness Koyu Tema (1366×768)*

DevExpressThemeManager.ToggleTheme() ile uygulama kapanmadan WXI ve WXI Darkness temaları arasında geçiş yapılır. Koyu temada kritik stok uyarıları ve kâr göstergeleri yüksek kontrastla korunur.

### 3.2.4. Geniş Ekran Kontrol Paneli (1920×1080)

![Şekil 10: Kontrol Paneli — 1920×1080 Full HD Yerleşim](images/sekil_10.png)

*Şekil 10: Kontrol Paneli — 1920×1080 Full HD Yerleşim*

TableLayoutPanel yüzdesel yerleşimi ve AutoScaleMode.Dpi sayesinde hem 1366×768 hem 1920×1080 çözünürlüklerde KPI kartları, grafik tarihleri ve depo etiketleri kesilmeden ölçeklenir.

### 3.2.5. Ürün Kataloğu (ProductCatalogView)

![Şekil 11: Ürün Kataloğu (ProductCatalogView — GridControl, LookUpEdit Filtreler ve Sayfalama)](images/sekil_11.png)

*Şekil 11: Ürün Kataloğu (ProductCatalogView — GridControl, LookUpEdit Filtreler ve Sayfalama)*

120 lastik ürününü sayfalı (PagedResult<ProductCatalogItemDto>) olarak GridControl/GridView üzerinde listeler. SKU/ebat/barkod araması, LookUpHelper ile yapılandırılmış Marka/Mevsim filtreleri, kritik stok filtresi ve Excel içe/dışa aktarım sunar.

### 3.2.6. Yeni Ürün Ekleme ve Düzenleme (ProductEditorForm)

![Şekil 12: Yeni Lastik Ürünü Ekleme Diyaloğu (ProductEditorForm : XtraForm)](images/sekil_12.png)

*Şekil 12: Yeni Lastik Ürünü Ekleme Diyaloğu (ProductEditorForm : XtraForm)*

LayoutControl ile hizalanmış formda hızlı ebat ayrıştırıcı (205/55R16 91V), DXErrorProvider ile 4 haneli DOT doğrulaması, SpinEdit fiyat alanları, çoklu barkod MemoEdit alanı ve canlı Brüt Marj / Maliyet Kârı önizlemesi bulunur.

### 3.2.7. Stok Yönetimi (StockManagementView)

![Şekil 13: Stok Yönetimi — Güncel Depo Stokları ve Hareket Geçmişi (XtraTabControl)](images/sekil_13.png)

*Şekil 13: Stok Yönetimi — Güncel Depo Stokları ve Hareket Geçmişi (XtraTabControl)*

İki sekmede depo bazlı güncel stokları ve stok hareket defterini sunar. Hızlı giriş/çıkış işlemleri IStockEngine üzerinden negatif stok korumasıyla yapılır; kritik stok satırları ortak ApplyCriticalCellAppearance ile vurgulanır.

### 3.2.8. Depolar ve Transfer Yönetimi (WarehouseAndTransferView)

![Şekil 14: Depolar Arası Transferler ve Depo Listesi (WarehouseAndTransferView)](images/sekil_14.png)

*Şekil 14: Depolar Arası Transferler ve Depo Listesi (WarehouseAndTransferView)*

Depo tanımları ile depolar arası stok transferlerini yönetir. Transfer onaylandığında aynı veritabanı transaction'ı içinde kaynak depodan çıkış (TransferOut), hedef depoya giriş (TransferIn) yazılır; iptalde ters kayıtla geri alınır.

### 3.2.9. Fiziksel Stok Sayımı (InventoryCountView)

![Şekil 15: Fiziksel Stok Sayımı (InventoryCountView)](images/sekil_15.png)

*Şekil 15: Fiziksel Stok Sayımı (InventoryCountView)*

Seçilen depo için sistem stoğu ile fiziksel sayım miktarını karşılaştırır; sayım onaylandığında oluşan artı/eksi farklar otomatik Adjustment stok hareketiyle eşitlenir.

### 3.2.10. Satış Belgeleri (SalesDocumentView)

![Şekil 16: Satış Belgeleri ve Alt Kalem Detay Görünümü (SalesDocumentView)](images/sekil_16.png)

*Şekil 16: Satış Belgeleri ve Alt Kalem Detay Görünümü (SalesDocumentView)*

Üst tabloda satış belgelerini, alt tabloda seçili belgenin satır kalemlerini gösterir. Belge onaylama, iptal etme, PDF fatura üretme ve günlük/toplam ciro özet şeridi içerir.

### 3.2.11. Satış Belgesi Oluşturma ve Açılır Ürün Listesi (SalesEditorForm)

![Şekil 17: Satış Diyaloğu (SalesEditorForm) — LookUpHelper ile Türkçe Ürün Seçim Listesi (Alış Maliyeti Gizli)](images/sekil_17.png)

*Şekil 17: Satış Diyaloğu (SalesEditorForm) — LookUpHelper ile Türkçe Ürün Seçim Listesi (Alış Maliyeti Gizli)*

Modal satış formunda Müşteri, Depo ve Ürün LookUpEdit kontrolleri LookUpHelper üzerinden yapılandırılmıştır. Alış maliyeti satış ekranında gizlenir; Kaydet/Onayla ve Taslak Kaydet aynı _isSaving kilidini paylaşarak çift kaydı önler.

### 3.2.12. Satın Alma Belgeleri (PurchaseDocumentView)

![Şekil 18: Satın Alma Belgeleri (PurchaseDocumentView)](images/sekil_18.png)

*Şekil 18: Satın Alma Belgeleri (PurchaseDocumentView)*

Tedarikçilerden yapılan lastik alımlarını listeler; bekleyen siparişlerin onaylanmasıyla depo stoklarına otomatik Purchase girişi yapılır, iptalde stok geri çekilir.

### 3.2.13. Satın Alma Belgesi Oluşturma (PurchaseEditorForm)

![Şekil 19: Satın Alma Diyaloğu (PurchaseEditorForm) — Yetkiye Bağlı Alış Maliyeti Gösterimi](images/sekil_19.png)

*Şekil 19: Satın Alma Diyaloğu (PurchaseEditorForm) — Yetkiye Bağlı Alış Maliyeti Gösterimi*

Tedarikçi ve Ürün açılır listeleri Türkçe sütunlarla ve yeterli genişlikle açılır; alış maliyeti yalnızca Purchase.* yetkisi olan kullanıcılara gösterilir.

### 3.2.14. Cari Hesap ve Finans (FinancialLedgerView — R13 Sonrası)

![Şekil 20: Cari Hesap ve Finans — R13 Düzeltmesi Sonrası Kâr/Maliyet Sekmesi (%20,04 Brüt Marj)](images/sekil_20.png)

*Şekil 20: Cari Hesap ve Finans — R13 Düzeltmesi Sonrası Kâr/Maliyet Sekmesi (%20,04 Brüt Marj)*

Müşteri cari hesapları, tedarikçi ödemeleri ve dönemlik kâr/maliyet analizini üç sekmede sunar. R13 düzeltmesiyle DateEdit yerel tarihleri DateRangeHelper ile yarı-açık UTC aralığına çevrilir ve brüt kâr marjı doğru şekilde %20,04 (403.990,41 ₺ / 2.016.100,81 ₺) olarak hesaplanır.

### 3.2.15. Ana Veri Yönetimi (MasterDataView)

![Şekil 21: Ana Veri Yönetimi — 6 Sekmeli CRUD Ekranı (MasterDataView)](images/sekil_21.png)

*Şekil 21: Ana Veri Yönetimi — 6 Sekmeli CRUD Ekranı (MasterDataView)*

Marka, Mevsim, Desen, Depo, Tedarikçi ve Müşteri kayıtlarını FluentValidation doğrulamasıyla tek merkezden yönetir.

### 3.2.16. Yapay Zekâ Asistanı (AiAssistantView)

![Şekil 22: Treadix AI Asistanı — Yerel Ollama (qwen3.5:4b) ve RBAC Salt-Okunur Bağlam](images/sekil_22.png)

*Şekil 22: Treadix AI Asistanı — Yerel Ollama (qwen3.5:4b) ve RBAC Salt-Okunur Bağlam*

SplitContainerControl üzerinde sohbet geçmişi ve streaming yanıt ekranı sunar. Model yerel Ollama üzerinden HTTP ile çalışır; TreadixDataContextProvider yalnızca kullanıcının yetkili olduğu salt-okunur gerçek veriyi bağlama ekler ve SQL/yazma girişimlerini engeller.

### 3.2.17. Barkod ve Termal Etiket Yönetimi (HardwareAndLabelView)

![Şekil 23: Barkod ve Termal Etiket Tasarımı (HardwareAndLabelView)](images/sekil_23.png)

*Şekil 23: Barkod ve Termal Etiket Tasarımı (HardwareAndLabelView)*

ZXing.Net ile Code-128 barkod çizimi, PictureEdit üzerinde canlı etiket önizlemesi ve ZPL II / EPL / ESC-POS ham yazıcı komut üretimi sunar.

### 3.2.18. Kullanıcı, Yetki, Yedekleme ve Ayarlar (AdminCenterView & SettingsView)

![Şekil 24: Yönetim Merkezi — Kullanıcılar, Rol/Yetki Matrisi, Denetim Günlüğü ve AES-256 Yedekleme](images/sekil_24.png)

*Şekil 24: Yönetim Merkezi — Kullanıcılar, Rol/Yetki Matrisi, Denetim Günlüğü ve AES-256 Yedekleme*

AdminCenterView kullanıcı yönetimi, CheckedListBoxControl rol-yetki matrisi, son aktif yönetici koruması, AuditLog günlüğü ve AES-256-GCM şifreli yedekleme (.treadixbak) sunar; SettingsView ise tema, veritabanı modu, yazıcı ve Ollama ayarlarını yönetir.

![Şekil 25: Ayarlar Ekranı (SettingsView — Tema, Veritabanı, Yazıcı ve Ollama Yapılandırması)](images/sekil_25.png)

*Şekil 25: Ayarlar Ekranı (SettingsView — Tema, Veritabanı, Yazıcı ve Ollama Yapılandırması)*

## 3.3. Veritabanı Tasarımı ve ER Diyagramı

TreadixDbContext sınıfı EF Core 10 üzerinden 22 tabloyu yönetir. Tüm ana tablolar long türünde Primary Key (Id) taşır; Foreign Key ilişkileri DeleteBehavior.Restrict ile korunarak geçmiş ticari kaydı bulunan ürün, marka veya kullanıcıların yanlışlıkla silinmesi engellenir. Aynı şema hem SQLite hem PostgreSQL 16 üzerinde çalışır.

![Şekil 26: Treadix ERP Veritabanı Varlık-İlişki (ER) Diyagramı (22 Tablo)](images/sekil_26.png)

*Şekil 26: Treadix ERP Veritabanı Varlık-İlişki (ER) Diyagramı (22 Tablo)*

## 3.4. Çıktılar, PDF Fatura Örneği, Otomatik Testler ve Performans Ölçümleri

Uygulama PDFsharp ve MigraDoc ile Türkçe karakter tam destekli kurumsal satış faturası, satın alma belgesi, depo stok raporu ve cari ekstre PDF çıktıları üretir; ClosedXML ile Excel (.xlsx) aktarımı sağlar. Aşağıda uygulamanın ürettiği gerçek PDF satış faturası örneği yer almaktadır.

![Şekil 27: Uygulama Tarafından Üretilen Gerçek PDF Satış Faturası Çıktısı](images/sekil_27.png)

*Şekil 27: Uygulama Tarafından Üretilen Gerçek PDF Satış Faturası Çıktısı*

| Doğrulama / Performans Ölçümü | Gerçek Ölçüm Sonucu |
| --- | --- |
| Debug & Release Derleme (Treadix.slnx) | 0 Hata (yalnızca beklenen DevExpress DX1000 deneme lisansı uyarısı) |
| Otomatik xUnit Test Paketi (Release) | Toplam 87 test: 87 Geçti, 0 Başarısız, 0 Atlandı (1,01 dk — canlı PG16 & Ollama aktif) |
| PostgreSQL 16 Gerçek Sunucu Testleri | 7 / 7 Geçti (izole Docker postgres:16-alpine — 22 tablo, Serializable concurrency, rollback, yedekleme) |
| Yapay Zekâ Asistanı Doğruluk (qwen3.5:4b) | 15 / 15 Doğruluk (%100,0) · 15 / 15 Yorum Denetimi · Ortalama Yanıt: 3,71 sn (1,34–8,03 sn) |
| İlk Açılış + Pencere Hazır (5× Medyan / p95) | 2.576 ms / 2.635 ms (Release, 120 ürünlü demo veritabanı) |
| Bellek Tüketimi (Working Set / Private Medyan) | 230,7 MB / 93,1 MB |
| Boşta CPU Tüketimi (Medyan) | %0,26 |
| 100 Ardışık Tema Geçişi Stres Testi | 38,7 ms / geçiş · GDI Handle delta = 0 (sıfır sızıntı) |
| 10.000 Sentetik Ürün Arama Testi | Synthetic10KBenchmarkTests — Geçti (hedef gecikme altında) |

# 4. PROJEDE ÖNGÖRÜLEN EKSİKLİKLER

## 4.1. Planlanan Modüllerin Tamamlanma Durumu ve Ortam Bağımlı Doğrulamalar

Proje planında hedeflenen 13 modülün tamamı (Kontrol Paneli, Ürün Kataloğu, Stok, Depo/Transfer, Fiziksel Sayım, Satış, Satın Alma, Cari/Finans, Ana Veri, Barkod/Etiket, Yapay Zekâ Asistanı, Yönetim/Yedekleme ve Ayarlar), Inno Setup kurulum paketi (TreadixSetup-1.2.1.exe), R12 açılır seçim listesi/arama düzeltmeleri ve R13 tarih/brüt kâr marjı düzeltmeleri eksiksiz tamamlanmıştır. Bununla birlikte mevcut geliştirme ortamı nedeniyle dış donanım veya harici servise bağlı aşağıdaki noktalar dürüst biçimde belirtilmektedir:

- **Fiziksel Termal Yazıcı ve Barkod Okuyucu Testi:** Code-128 barkod üretimi, canlı görsel etiket önizlemesi, ZPL II / EPL / ESC-POS komut üretimi ve Win32 ham yazıcı arayüzü kodlanıp birim testleriyle doğrulanmıştır; ancak fiziksel termal etiket yazıcısı üzerinde gerçek kağıt baskı testi fiziksel cihaz erişimine bağlıdır.
- **Fiziksel %125 / %150 Windows DPI Ölçekleme:** Tüm formlarda AutoScaleMode.Dpi ve WindowsFormsSettings.SetDPIAware() aktiftir; ancak oturum ekranı %100 ölçeklemede olduğundan fiziksel %125/%150 ekran testi sistem ölçeği değiştirilerek ayrıca yapılmamıştır.
- **DevExpress Değerlendirme Lisansı:** Uygulama akademik sunum amacıyla yerel DevExpress 26.2.3 değerlendirme sürümüyle derlenmiştir; ticari dağıtım için geçerli bir DevExpress lisansı gereklidir.

## 4.2. Gelecekte Eklenebilecek Özellikler

- **E-Fatura / E-Arşiv Entegrasyonu:** Gelir İdaresi Başkanlığı (GİB) veya özel entegratör servisleri üzerinden doğrudan e-belge gönderimi.
- **Lastik Otel (Mevsimlik Emanet) Modülü:** Müşterilerin yazlık/kışlık lastiklerinin araç plakası, diş derinliği ve raf konumuyla sezonluk takibi.
- **Mobil El Terminali Uygulaması:** Depo içinde kablosuz barkod okutarak anlık fiziksel sayım ve sevkiyat doğrulaması.

# 5. PROJE TESLİMİ

## 5.1. Kaynak Kod, GitHub Deposu ve Sürüm Eşleşmesi

Projenin tüm güncel kaynak kodları, 112 commitlik doğal Türkçe geliştirme geçmişiyle birlikte https://github.com/Cihanak1/Treadix-Desktop deposunda yer almaktadır. Sürüm numaraları Directory.Build.props (1.2.1), Treadix.Desktop.DevExpress.exe (1.2.1.0) ve Inno Setup kurulum dosyası (TreadixSetup-1.2.1.exe) arasında eşitlenmiştir. Şeffaflık notu: Depodaki en son sürüm etiketi v1.2.1-r13-finans-tarih-duzeltmesi (1e54091) olup, bu etiketten hemen sonra main dalında 1 ek düzeltme commiti (3cdf875 — Brüt kâr marjı ile maliyet kâr oranı formüllerinin ayrıştırılması) bulunmaktadır; teslim edilen portable uygulama, TreadixSetup-1.2.1.exe ve kaynak kod arşivi en güncel 3cdf875 durumunu içermektedir.

## 5.2. Kurulum Paketi (TreadixSetup-1.2.1.exe) ve Kurulum Adımları

- **Önkoşul:** Windows 10/11 (x64) ve .NET 10 Desktop Runtime (x64). Kurulum yönetici izni gerektirmez.
- **Adım 1 — Kurulum Sihirbazı:** TreadixSetup-1.2.1.exe (64,52 MB, SHA-256: 2BC2ADF6A6191A90E60CB8FEEE9E2DB2D32EA967814F2D48C508CB8534F409DB) çalıştırılır. Türkçe Inno Setup 6 sihirbazı uygulamayı %LOCALAPPDATA%\TreadixApp dizinine kurar ve isteğe bağlı masaüstü kısayolu oluşturur.
- **Adım 2 — İlk Açılış ve Giriş:** Masaüstündeki Treadix ERP kısayolu ile uygulama açılır. Demo modunda zengin 120 ürünlü SQLite veritabanı otomatik hazırlanır ve LoginForm açılır.
- **Adım 3 — Modül Kullanımı ve Kaldırma:** Giriş sonrasında MainShellForm açılır; sol menüden 13 modülün tamamı kullanılabilir. Kaldırma işlemi Windows Ayarlar -> Uygulamalar -> 'Treadix ERP 1.2.1' üzerinden temizce yapılır.

# 6. SONUÇ

Treadix projesiyle lastik satışı ve çoklu depo yönetiminin gerçek ihtiyaçlarını karşılayan, katmanlı mimariye sahip, transaction korumalı, rol yetkili, PDF/Excel rapor üretebilen ve yerel yapay zekâ destekli bütünleşik bir masaüstü uygulaması geliştirilmiştir.

- **Projenin Artıları:** Tamamen native DevExpress WinForms arayüzü, 10 projeli temiz katmanlı mimari, tek merkezli stok motoru, kuruş sapmasız decimal finans hesapları, canlı PostgreSQL 16 ve Ollama dahil 87/87 geçen otomatik test paketi ve kurulumsuz çalışabilen akademik demo modu.
- **Projenin Sınırlılıkları:** Yalnızca Windows masaüstü platformunu hedeflemesi ve ticari dağıtım için DevExpress lisansı gerektirmesi.
- **Geliştirme Sürecinin Katkısı:** Nesne Tabanlı Programlama ilkelerinin (kapsülleme, kalıtım, çok biçimlilik, soyutlama, arayüzler) küçük konsol örneklerinin ötesinde gerçek bir kurumsal yazılımda nasıl hayat bulduğunu, gerçek kullanıcı testlerinde ortaya çıkan saat dilimi (UTC Offset) ve finansal formül (brüt marj vs markup) hatalarının kök neden analizi ve regresyon testleriyle nasıl kalıcı çözüldüğünü uygulamalı olarak öğrenme fırsatı sağlamıştır.

# 7. KAYNAKLAR

[1] Microsoft .NET 10 ve C# Resmi Dokümantasyonu: https://learn.microsoft.com/dotnet/

[2] Microsoft Entity Framework Core 10 Dokümantasyonu: https://learn.microsoft.com/ef/core/

[3] DevExpress WinForms 26.2 Dokümantasyonu: https://docs.devexpress.com/WindowsForms/

[4] PostgreSQL 16 ve Npgsql Resmi Dokümantasyonu: https://www.postgresql.org/docs/16/ · https://www.npgsql.org/

[5] SQLite Resmi Dokümantasyonu: https://www.sqlite.org/docs.html

[6] PDFsharp ve MigraDoc Dokümantasyonu: https://docs.pdfsharp.net/

[7] ClosedXML (Excel) ve CsvHelper Kütüphaneleri: https://docs.closedxml.io/ · https://joshclose.github.io/CsvHelper/

[8] ZXing.Net Barkod Kütüphanesi: https://github.com/micjahn/ZXing.Net

[9] Ollama Yerel Dil Modeli Sunucusu ve Qwen 3.5: https://ollama.com/

[10] Inno Setup 6 Kurulum Oluşturucu: https://jrsoftware.org/isinfo.php

[11] xUnit.net Test Çerçevesi ve Serilog Günlükleme: https://xunit.net/ · https://serilog.net/

[12] Treadix C# Kaynak Kod Deposu (Geliştirici: Cihan Akalın): https://github.com/Cihanak1/Treadix-Desktop

[13] Yapay Zekâ Desteği Beyanı: Kod gözden geçirme, test otomasyonu, diyagram üretimi ve dokümantasyon düzenleme süreçlerinde yapay zekâ tabanlı yazılım asistanından yararlanılmış; tüm mimari kararlar, iş kuralları ve doğrulamalar geliştirici tarafından kontrol edilip onaylanmıştır.
