# Treadix — İç Çalışma Yapısı ve Mimari Çalışma Rehberi (Bölüm B)

Bu rehber, Treadix uygulamasının `Program.Main` başlangıcından veritabanına, satış/stok transaction bütünlüğünden PDF üretimine ve yerel Ollama yapay zekâ akışına kadar tüm iç çalışma mekanizmasını **gerçek dosya yolları, sınıf/metot adları ve satır satır anlaşılır C# kod kesitleriyle** açıklar.

---

## 1. Uygulamanın Başlangıcı (`Program.cs`)
- **Dosya:** `src/Treadix.Desktop.DevExpress/Program.cs` (`Main`, `ConfigureServices`)
- **Ne olur?** Uygulama açıldığında sırasıyla şu 6 adım çalışır:
  1. `DevExpressTurkishLocalizer.Install()` → Türkçe kültür (`tr-TR`) ve DevExpress yerleşik kontrol çevirileri yüklenir.
  2. `BonusSkins.Register()` + `WindowsFormsSettings.SetDPIAware()` → WXI teması ve yüksek DPI desteği açılır.
  3. `Serilog` günlük log dosyası (`%LOCALAPPDATA%\Treadix\logs\treadix-dx-.log`) hazırlanır.
  4. `ConfigureServices(...)` ile tüm servisler ve ekranlar Microsoft DI konteynerine kaydedilir.
  5. Demo modu açıksa `AcademicDemoSeeder.SeedRichAcademicDatasetAsync()` çalışarak 120 ürünlü veritabanını (henüz yoksa) oluşturur.
  6. `LoginForm` açılır; giriş başarılıysa `AppSessionContext.SetSession(...)` çağrılır ve `MainShellForm` başlatılır.

```csharp
// Program.cs (özet)
DevExpressTurkishLocalizer.Install();
ApplicationConfiguration.Initialize();
BonusSkins.Register();
var services = new ServiceCollection();
ConfigureServices(services, config, preferences);
using var provider = services.BuildServiceProvider();
provider.GetRequiredService<DevExpressThemeManager>().ApplySavedTheme();
```

---

## 2. Giriş ve Kimlik Doğrulama
- **Dosyalar:** `Views/Auth/LoginForm.cs`, `Treadix.Infrastructure/Services/AuthAndRbacService.cs`, `Treadix.Security/PasswordHasher.cs`
- **Nasıl çalışır?**
  - Kullanıcı adı ve parola `AuthAndRbacService.LoginAsync(username, password)` metoduna gider.
  - Veritabanından kullanıcı ve bağlı rol/izinleri çekilir.
  - `PasswordHasher.VerifyPassword(password, user.PasswordHash, user.PasswordSalt)` ile **PBKDF2-HMAC-SHA256** (100.000 iterasyon) ve sabit zamanlı karşılaştırma (`CryptographicOperations.FixedTimeEquals`) yapılır.
  - Doğruysa kullanıcının tüm izin kodları bir `HashSet<string>` içinde `UserSessionDto` nesnesiyle döner ve `AppSessionContext` içinde saklanır.

---

## 3. Ana Pencere ve Modüller Arası Navigasyon
- **Dosya:** `src/Treadix.Desktop.DevExpress/MainShellForm.cs` (`RegisterDefaultModuleFactories`, `NavigateToModuleAsync`)
- **Nasıl çalışır?**
  - 13 modülün oluşturucu fonksiyonları `_moduleFactories` sözlüğüne kaydedilir.
  - Kullanıcı sol menüden bir modüle tıkladığında `NavigateToModuleAsync(key)` çalışır.
  - Modül daha önce açılmadıysa DI konteynerinden üretilir, `NavigationFrame` içine yeni bir `NavigationPage` olarak eklenir ve `_loadedModules` önbelleğine alınır.
  - Üst başlık (`_lblModuleTitle`), alt başlık (`_lblModuleSubtitle`) ve alt durum çubuğu güncellenir; ardından `await entry.Control.RefreshDataAsync()` çağrılır.

---

## 4. Katmanlı Mimari (9 Proje)
| Katman | Proje | Sorumluluk |
|---|---|---|
| Alan Çekirdeği | `Treadix.Domain` | 23 varlık sınıfı, enumlar, `FinancialCalculator`, `TireSizeParser`, `DotCodeParser`, 19 olay. Dış bağımlılığı yok. |
| Uygulama | `Treadix.Application` | DTO kayıtları (`PagedResult<T>`, `UserSessionDto`) ve FluentValidation kuralları. |
| Altyapı | `Treadix.Infrastructure` | `TreadixDbContext` (EF Core 10), `StockEngine`, `DocumentWorkflowService`, `DashboardService`, `FinancialLedgerService`, `AuthAndRbacService`. |
| Yapay Zekâ | `Treadix.AI` | `IAiAssistantService`, `OllamaAiAssistantService`, `TreadixDataContextProvider`, `ChatHistoryRepository`. |
| Raporlama | `Treadix.Reporting` | `PdfDocumentGenerator` (PDFsharp/MigraDoc), `TabularExportImportService` (ClosedXML/CsvHelper). |
| Donanım | `Treadix.Hardware` | `LabelDesignerEngine` (ZPL/EPL/ESC-POS), `BarcodeHardwareService` (ZXing.Net), `Win32RawPrinter`. |
| Güvenlik & Yedek | `Treadix.Security`, `Treadix.Backup` | `PasswordHasher` (PBKDF2), `BackupArchiveService` (AES-256-GCM + SHA-256). |
| Sunum (UI) | `Treadix.Desktop.DevExpress` | DevExpress WinForms 26.2.3 ekranları. SQL veya iş kuralı barındırmaz. |

---

## 5. OOP İlkeleri (Sınıf, Interface, Abstract, Kapsülleme, Kalıtım, Çok Biçimlilik)
- **Soyutlama (Abstraction):** `Views/BaseModuleControl.cs` (`abstract class BaseModuleControl`) tüm ekranlar için ortak sözleşmeyi (`abstract string ModuleTitle`) tanımlar.
- **Kalıtım (Inheritance):** 13 ekranın tamamı (`DashboardView`, `ProductCatalogView`, `SalesDocumentView` vb.) `BaseModuleControl`'den türer ve `RunSafeAsync`, `ScopeFactory`, `Session` özelliklerini miras alır.
- **Çok Biçimlilik (Polymorphism):** `MainShellForm`, aktif ekranı yalnızca `BaseModuleControl? _activeModule` olarak bilir. `F5` basıldığında `_activeModule.RefreshDataAsync()` çağrılır; o an hangi ekran açıksa onun `override` ettiği metot çalışır.
- **Arayüz (Interface):** `IStockEngine`, `IAiAssistantService`, `ITreadixDataContextProvider`, `IPasswordHasher` sayesinde servisler birbirine somut sınıflarla değil sözleşmelerle bağlanır; birim testlerde sahte (mock/stub) nesne verilebilir.
- **Kapsülleme (Encapsulation):** `AppSessionContext.CurrentUser` dışarıdan doğrudan atanamaz (`private set`), yalnızca `SetSession(...)` ve `Clear()` metotlarıyla değiştirilir.

---

## 6. Dependency Injection (Bağımlılık Enjeksiyonu)
- **Dosya:** `Program.cs:126-200`
- **Ömürler (Lifetimes):**
  - `Singleton`: Uygulama boyunca tek örnek (`DevExpressThemeManager`, `UserPreferencesStore`, `AppSessionContext`, `BackupArchiveService`).
  - `Scoped`: Her işlem kapsamı için yeni örnek (`TreadixDbContext`, `StockEngine`, `DocumentWorkflowService`). UI ekranları her veritabanı işleminde `using var scope = ScopeFactory.CreateScope();` açarak bellek sızıntısını ve eşzamanlı `DbContext` çakışmasını önler.
  - `Transient`: Her istendiğinde yeni örnek (ekranlar ve formlar).

---

## 7. EF Core, `TreadixDbContext`, SQLite ve PostgreSQL 16
- **Dosya:** `src/Treadix.Infrastructure/Database/TreadixDbContext.cs`
- **Nasıl çalışır?** 23 `DbSet<T>` ve `OnModelCreating` içindeki Fluent API tanımları (bileşik `UNIQUE` indeksler, `FOREIGN KEY RESTRICT`, `NUMERIC(15,4)`) tek bir `DbContext` sınıfında toplanmıştır.
- `Program.cs:133-149` içinde `DemoMode == true` ise `UseSqlite(...)`, `DemoMode == false` ve PostgreSQL seçiliyse `UseNpgsql(...)` bağlanır. İş mantığı servisleri veritabanının SQLite mı PostgreSQL mi olduğunu bilmeden aynı LINQ sorgularını çalıştırır.

---

## 8. Ürün Ekleme İşleminin UI'dan Veritabanına Yolculuğu
1. `ProductEditorForm` içinde kullanıcı serbest metin `205/55R16 91V` yazar → `TireSizeParser.TryParse(...)` genişlik (`205`), yanak (`55`), jant (`16`), yük (`91`), hız (`V`) alanlarını otomatik doldurur.
2. `DotCodeParser.TryParse("1226")` hafta (`12`) ve yılı (`2026`) doğrular.
3. "Kaydet"e basıldığında `ProductCatalogService.CreateAsync(...)` çağrılır (`src/Treadix.Infrastructure/Services/ProductCatalogService.cs`).
4. Önce `ProductValidator` (FluentValidation) çalışır; ardından SKU ve barkod benzersizliği kontrol edilir, `products` ve `product_barcodes` kayıtları eklenir; açılış stoğu girildiyse `IStockEngine.ApplyMovementAsync(...)` ile ilk stok kaydedilir.

---

## 9. Satış Onayı, İptali, Transaction ve Rollback
- **Dosya:** `src/Treadix.Infrastructure/Services/DocumentWorkflowService.cs` (`ConfirmSaleAsync`, `CancelSaleAsync`)
- **Dosya:** `src/Treadix.Infrastructure/Services/StockEngine.cs` (`ApplyMovementAsync`)
- **Satış Onayı Adımları (`ConfirmSaleAsync`):**
  1. `await using var tx = await _db.Database.BeginTransactionAsync(ct);` ile işlem başlatılır.
  2. Her satış kalemi için `_stockEngine.ApplyMovementAsync(..., -item.Quantity, allowNegative: false)` çağrılır.
  3. Eğer 2. kalemde stok yetersizse `StockEngine` `InvalidOperationException` fırlatır → `tx.CommitAsync()` çalışmaz → `tx` kapanırken 1. kalemden düşülen stok da dahil **her şey geri alınır (rollback)**.
  4. Tüm kalemler yeterliyse `sale.Status = DocumentStatus.Confirmed` yapılır, müşterinin `Balance` alanına satış genel toplamı eklenir ve `await tx.CommitAsync(ct)` ile tüm değişiklikler tek hamlede kalıcı hale gelir.
- **Satış İptali (`CancelSaleAsync`):** Aynı transaction disiplini içinde her kalem için `StockMovementType.Return` (+miktar) eklenir, müşteri bakiyesinden satış tutarı düşülür ve durum `Cancelled` olur.

```csharp
// StockEngine.cs (negatif stok engeli)
var newQty = stock.Quantity + quantityDelta;
if (!allowNegative && newQty < 0)
    throw new InvalidOperationException($"Yetersiz stok! Mevcut: {stock.Quantity}, İstenen: {Math.Abs(quantityDelta)}");
stock.Quantity = newQty;
```

---

## 10. Cari Hesap Hesaplamaları
- **Dosya:** `src/Treadix.Domain/Finance/FinancialCalculator.cs` ve `src/Treadix.Infrastructure/Services/FinancialLedgerService.cs`
- Tüm para hesaplarında ikili yuvarlama hatasını önlemek için `double` değil `decimal` ve `MidpointRounding.AwayFromZero` kullanılır.
- Müşteri tahsilatı (`RecordCustomerPaymentAsync`) müşteri bakiyesini düşürür; tedarikçi ödemesi (`RecordSupplierPaymentAsync`) tedarikçi bakiyesini düşürür; brüt kâr raporu onaylı satışların net gelirinden alış maliyetini çıkararak hesaplanır.

---

## 11. PDF Oluşturma
- **Dosya:** `src/Treadix.Reporting/Pdf/PdfDocumentGenerator.cs`
- `PDFsharp + MigraDoc 6.2` kullanılır. Özel `WindowsSystemFontResolver` sınıfı Windows `Fonts` klasöründeki `segoeui.ttf` dosyasını çözdüğü için Türkçe karakterler (`ğüşıöçĞÜŞİÖÇ`) ve `₺` simgesi bozulmadan basılır. Üstte yeşil `TX` amblemi, altta `Sayfa X / Y` bilgisi yer alır.

---

## 12. Chatbot Veri Erişimi, Ollama API ve Streaming
- **Dosyalar:** `Treadix.AI/Services/TreadixDataContextProvider.cs`, `Treadix.AI/Services/OllamaAiAssistantService.cs`, `Views/Ai/AiAssistantView.cs`
- **Akış:**
  1. `TreadixDataContextProvider.BuildAuthorizedReadOnlyContextAsync(...)` önce bilinen prompt injection / yazma kalıplarını (`DROP TABLE`, `şifreleri ver`, `bakiyeyi sıfırla`) reddeder.
  2. Kullanıcının `UserSessionDto` yetkilerine (`Stock.*`, `Sales.*`) göre yalnızca izinli **salt okunur** servislerden (`DashboardService`, `ProductCatalogService`, `FinancialLedgerService`) gerçek verileri çeker.
  3. `OllamaAiAssistantService.StreamReplyAsync(...)`, bu gerçek verileri sistem yönergesine ekleyip yerel `http://localhost:11434/api/chat` adresine `stream = true` ile POST atar.
  4. Gelen NDJSON satırlarını `IAsyncEnumerable<string>` ile kelime kelime `AiAssistantView` ekranına aktarır; kullanıcı "Durdur"a basarsa `CancellationToken` akışı anında keser.

---

## 13. Rol Tabanlı Yetkilendirme (RBAC) ve Şifreli Yedekleme
- **RBAC (`AuthAndRbacService.cs`):** `roles`, `permissions` ve `role_permissions` tablolarıyla çalışır. `SetUserActiveStatusAsync` son aktif `Admin` kullanıcısının pasife alınmasını engeller.
- **Şifreli Yedekleme (`Treadix.Backup/BackupArchiveService.cs`):** Veriyi ZIP içine alır, `manifest.json` içine SHA-256 özetini yazar ve parola girildiyse **AES-256-GCM** (PBKDF2 anahtar türetme + rastgele 12-byte nonce + doğrulama etiketi) ile şifreleyerek `.treadixbak` dosyası üretir. Dosya dışarıdan değiştirilirse doğrulama etiketi uyuşmaz ve geri yükleme reddedilir.
