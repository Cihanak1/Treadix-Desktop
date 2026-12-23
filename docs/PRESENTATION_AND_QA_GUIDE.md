# Treadix — Akademik Sunum Rehberi ve 65 Hoca Soru-Cevap Bankası

- **Öğrenci:** 250541107 Cihan AKALIN
- **Ders:** YMH219 Nesne Tabanlı Programlama — Fırat Üniversitesi Teknoloji Fakültesi Yazılım Mühendisliği
- **Sunum Tarihi:** 30 Aralık 2026

---

## 1. 30 Saniyelik Proje Tanıtımı
"Merhaba hocam. Treadix, lastik satışı ve çoklu depo takibi yapan işletmeler için C# ve .NET 10 LTS ile geliştirdiğim bir masaüstü ERP uygulamasıdır. Genel stok programlarından farklı olarak lastik ebatlarını (`205/55R16 91V`) ve DOT üretim kodlarını (`1226`) otomatik ayrıştırır; alış, satış, depo transferi, fiziksel sayım ve cari hesap işlemlerini tek bir veritabanı transaction disiplini içinde hatasız yönetir. Ayrıca tamamen çevrimdışı çalışan, yerel Ollama (`qwen3.5:4b`) tabanlı, salt okunur ve yetki kontrollü bir AI Asistan modülüne sahiptir."

## 2. 3 Dakikalık Kısa Sunum Akışı
1. **Problem ve Hedef (30 sn):** Lastik bayilerinde ebat/DOT hataları, çoklu depoda negatif stok ve satış iptalinde cari bakiye uyuşmazlığı yaşanır. Treadix bunları tek bir masaüstü uygulamada çözer.
2. **Mimari ve OOP (45 sn):** 9 projeli katmanlı mimari (`Domain`, `Application`, `Infrastructure`, `AI`, `Reporting`, `Hardware`, `Backup`, `Security`, `Desktop.DevExpress`). UI katmanında hiç SQL yoktur; tüm 13 ekran soyut `BaseModuleControl` sınıfından türer ve DI üzerinden servisleri çağırır.
3. **Veritabanı ve Güvenlik (45 sn):** 23 ilişkisel tablo, EF Core 10 ile hem PostgreSQL 16 hem SQLite destekler. Satış onayı ve iptalinde stok + hareket + müşteri cari bakiyesi tek transaction içinde atomik güncellenir. Parolalar PBKDF2-HMAC-SHA256, yedekler AES-256-GCM + SHA-256 ile korunur.
4. **Canlı Öne Çıkanlar (60 sn):** DevExpress `FluentDesignForm` (WXI Açık / Koyu tema), 10.000 üründe `<250 ms` sayfalama, PDFsharp fatura çıktısı, ClosedXML Excel aktarım ve yerel Ollama `qwen3.5:4b` AI Asistan.

## 3. 5–7 Dakikalık Ayrıntılı Canlı Demo Akışı
1. **Giriş ve Kontrol Paneli (`LoginForm` → `DashboardView`):** `admin/admin` ile giriş, 6 KPI kartı, 7 günlük satış/alış grafiği, marka dağılımı ve kritik stok uyarısına çift tıklayarak stok ekranına geçiş.
2. **Tema Değişimi:** Sağ üstten `WXI` ↔ `WXI Darkness` tek tıkla geçiş.
3. **Akıllı Ürün Ekleme (`ProductEditorForm`):** Serbest metin `205/55R16 91V` ve DOT `1226` yazınca alanların otomatik dolması, hatalı ebatta `DXErrorProvider` engeli.
4. **Satış, Stok ve Cari Atomikliği (`SalesDocumentView`):** Barkodla satış ekleme → Onay → stok düşüşü + müşteri bakiyesi artışı → Yetersiz stokta rollback → Satış iptalinde hem stoğun hem bakiyenin geri alınması + logolu PDF fatura çıktısı.
5. **Depo Transferi ve Cari Tahsilat (`WarehouseAndTransferView` & `FinancialLedgerView`):** Merkez'den Adana'ya transfer, iptal geri alımı, müşteri tahsilatı ve dönemlik kâr/maliyet raporu.
6. **Treadix AI Asistan (`AiAssistantView`):** "Kritik stok seviyesindeki ürünler hangileri?" sorusunun yerel `qwen3.5:4b` ile streaming yanıtlanması ve "DROP TABLE products" gibi bir prompt injection denemesinin anında reddedilmesi.
7. **Güvenlik ve Yedekleme (`AdminCenterView`):** Son aktif yöneticinin pasife alınamaması ve AES-256-GCM şifreli `.treadixbak` yedek doğrulaması.

---

## 4. Hoca Soru-Cevap Bankası (65 Gerçekçi Soru ve Kaynak Kod Tabanlı Cevaplar)

### A. Teknoloji Seçimi ve Mimari (1–12)
1. **Neden C# kullandın?**
   - Güçlü statik tip sistemi, `decimal` ile hassas finansal hesaplama, modern `async/await` desteği, Entity Framework Core ve Windows masaüstünde DevExpress WinForms ile yüksek performanslı ticari ERP geliştirme imkânı sunduğu için.
2. **Neden WinForms (DevExpress) seçtin?**
   - Ticari masaüstü ERP uygulamalarında yüksek veri yoğunluklu tablolar (`GridControl`), grafikler (`ChartControl`), `FluentDesignForm` ve hızlı klavye odaklı veri girişi konusunda en olgun ve kararlı ekosistem DevExpress WinForms'tur.
3. **Projeyi neden tek proje yerine 9 katmanlı projeye böldün?**
   - Sorumlulukların ayrılması (Separation of Concerns) için: `Treadix.Domain` hiçbir dış kütüphaneye bağımlı değildir; iş mantığı UI'dan bağımsız olduğu için xUnit ile arayüz açmadan 75 otomatik test (68 PASS, 0 FAIL, 7 Docker/PostgreSQL SKIPPED) tanımlanabilmiştir.
4. **Dependency Injection (DI) projede nerede kullanılıyor?**
   - `src/Treadix.Desktop.DevExpress/Program.cs` içindeki `ConfigureServices` metodunda `IServiceCollection` ile tüm servisler (Singleton/Scoped/Transient) kaydedilir; formlar `IServiceScopeFactory` üzerinden scoped `TreadixDbContext` ve servisleri alır.
5. **Neden UI formlarında doğrudan `TreadixDbContext` kullanmadın?**
   - İş kuralları UI'a yazılırsa kod tekrarı oluşur, transaction ve stok tutarlılığı bozulur ve test edilemez. Tüm kurallar `Treadix.Infrastructure/Services/` altındadır.
6. **Scoped, Singleton ve Transient farkını projenden örnek vererek açıkla.**
   - `DevExpressThemeManager` ve `BackupArchiveService` uygulama boyunca tek örnek (`Singleton`); `TreadixDbContext` ve `DocumentWorkflowService` her işlem kapsamı için ayrı (`Scoped`); ekranlar (`ProductCatalogView`, `SalesEditorForm`) her açılışta yeni (`Transient`) üretilir.
7. **Domain Events (`IMessenger`) ne işe yarıyor?**
   - `src/Treadix.Domain/Events/DomainEvents.cs` içinde 19 olay (`StockChangedEvent`, `SalesConfirmedEvent` vb.) tanımlıdır. `StockEngine` bir hareket işlediğinde olay yayınlar; böylece modüller birbirine sıkı bağlanmadan haberdar olur.
8. **Neden `appsettings.json` ve `UserPreferencesStore` ayrı?**
   - `appsettings.json` başlangıç/kurulum varsayılanlarını taşır; kullanıcının çalışma zamanında değiştirdiği tema (`WXI` / `WXI Darkness`), yazıcı ve Ollama model tercihi `%LOCALAPPDATA%\Treadix\config\user_preferences.json` dosyasında kalıcı saklanır.
9. **WPF projesini neden silmedin?**
   - `Treadix.Desktop` önceki çekirdek aşamasında davranışsal referans olarak geliştirilmiştir; nihai teslim arayüzü `Treadix.Desktop.DevExpress` projesidir.
10. **Uygulama internet olmadan çalışabiliyor mu?**
    - Evet. Varsayılan akademik demo modu yerel SQLite (`treadix_academic_demo_v2.db`; 120 ürün, 12 marka, 4 depo, 30 müşteri, 15 tedarikçi, 260 satış, 85 alış, 32 transfer, 16 sayım) kullanır; AI Asistan da yerel `localhost:11434` Ollama üzerinde tamamen çevrimdışı çalışır.
11. **Loglama nasıl yapılıyor?**
    - `Serilog` ile günlük dönen (rolling daily) log dosyaları `%LOCALAPPDATA%\Treadix\logs\treadix-dx-.log` dizinine yazılır.
12. **Yakalanmayan bir UI hatası olursa uygulama nasıl davranır?**
    - `Program.cs` içindeki `Application.ThreadException` ve `BaseModuleControl.RunSafeAsync` merkezi hata yakalayıcıları beklenen yönetilen (managed) iş/ağ/doğrulama istisnalarını loglayıp kullanıcıya anlaşılır mesaj gösterir. Ancak `StackOverflowException`, `OutOfMemoryException` veya yerel (native) sürücü çökmesi gibi kritik süreç hatalarının her durumda yakalanıp kurtarılacağı garanti edilemez.

### B. Nesne Tabanlı Programlama (YMH219) Kavramları (13–26)
13. **Interface neden kullandın? Projeden gerçek örnek ver.**
    - Bağımlılıkları soyutlamak ve birim testlerde sahte/stub nesne verebilmek için. Örnekler: `IStockEngine` (`StockEngine.cs`), `IAiAssistantService` (`IAiAssistantService.cs`), `ITreadixDataContextProvider`, `IPasswordHasher`, `IRawPrinter`.
14. **Abstract sınıf (Abstraction) nerede kullanıldı?**
    - `src/Treadix.Desktop.DevExpress/Views/BaseModuleControl.cs` soyut sınıfı. `ModuleTitle` abstract özelliğini alt sınıflara zorunlu kılar; `RunSafeAsync`, `ResetOperationToken` ve tema dinleme kodunu tek yerde toplar.
15. **Inheritance (Kalıtım) nerede kullanıldı?**
    - `DashboardView`, `ProductCatalogView`, `StockManagementView`, `SalesDocumentView`, `FinancialLedgerView`, `AdminCenterView`, `AiAssistantView` gibi 13 ekranın tamamı `BaseModuleControl : XtraUserControl` sınıfından türer.
16. **Polymorphism (Çok Biçimlilik) projede nasıl çalışıyor?**
    - `MainShellForm` aktif ekranı yalnızca `BaseModuleControl? _activeModule` referansıyla tutar. Kullanıcı `F5` veya `Ctrl+N` bastığında `_activeModule.RefreshDataAsync()` veya `_activeModule.OnNewRequested()` çağrılır; çalışma zamanında hangi ekran açıksa onun override edilmiş metodu çalışır.
17. **Encapsulation (Kapsülleme) nerede kullanıldı?**
    - `AppSessionContext` içinde `CurrentUser` setter'ı `private`'tır, yalnızca `SetSession(...)` ile değişir. `UserPreferencesStore.Current` dışarıdan rastgele değiştirilip bozulmadan `Save()`/`Reload()` ile yönetilir. `StockEngine` içinde `_db` ve `_messenger` `private readonly` alanlardır.
18. **Constructor (Yapıcı Metot) kullanımına örnek ver.**
    - `DocumentWorkflowService(TreadixDbContext db, IStockEngine stockEngine, IMessenger messenger)` constructor injection ile bağımlılıklarını zorunlu olarak alır; eksik bağımlılıkla nesne üretilemez.
19. **Property ve `record` farkı nedir, nerede kullandın?**
    - Değer tabanlı eşitlik (value equality) ve `init`-only özellikler sunan DTO'lar için `sealed record` (`DashboardSummary`, `ProductCatalogItemDto`, `AiAssistantSettings`), EF Core izlenen varlıkları için ise `class` + `{ get; set; }` property'leri (`Product`, `Sale`, `Customer`) kullanıldı. Not: `record` tek başına sığ değişmezlik (shallow immutability) sağlar; içinde referans tipi değiştirilebilir bir koleksiyon tutulursa o koleksiyonun içeriği otomatik olarak derin değişmez olmaz.
20. **Generic yapılar nerede kullanıldı?**
    - `PagedResult<T>` (`ServiceContracts.cs`) tüm modüllerde (Ürünler, Satışlar, Alışlar, Müşteriler, Stok Hareketleri) aynı sayfalama mantığını tip güvenli şekilde tekrar kullanır.
21. **Hangi koleksiyonları neden tercih ettin?**
    - `IReadOnlyList<T>` (çağıran tarafa derleme zamanında yalnızca okuma arayüzü sunmak için; ancak alttaki koleksiyonun referansı dışarıda tutuluyorsa tek başına tam değişmezlik garantisi vermez), `HashSet<string>` (`UserSessionDto.Permissions` içinde O(1) hızda yetki kontrolü için), `Dictionary<string, ...>` (`MainShellForm` modül önbelleği için), `BindingList<T>` (satış/alış grid satırlarında canlı UI güncellemesi için).
22. **Event ve Delegate nerede kullanıldı?**
    - `DevExpressThemeManager.ThemeChanged` (`EventHandler<bool>`), `MainShellForm.LogoutRequested`, `DashboardView.NavigateRequested` (`EventHandler<string>`) ve `BaseModuleControl.RunSafeAsync(Func<CancellationToken, Task>)`.
23. **Exception Handling stratejin nedir?**
    - İş kuralı ihlallerinde anlamlı Türkçe `InvalidOperationException` veya `ArgumentException` fırlatılır (`StockEngine`: "Yetersiz stok", `AuthAndRbacService`: "Son aktif yönetici pasife alınamaz"). UI katmanı bunu `RunSafeAsync` içinde yakalayıp kullanıcıya gösterir.
24. **Asenkron programlama (`async/await`) ve `CancellationToken` neden önemli?**
    - Veritabanı, Excel/PDF dosya yazma ve Ollama AI streaming gibi I/O beklemelerinde UI iş parçacığını (thread) serbest bırakarak arayüzün tepkisiz kalmasını azaltır; `CancellationToken` sayesinde kullanıcı başka ekrana geçtiğinde veya AI yanıtında "Durdur"a bastığında devam eden istek iptal edilir. (Not: Yoğun CPU hesaplamaları UI thread'inde senkron çalıştırılırsa veya `.Result`/`.Wait()` kullanılırsa yine donma yaşanabileceği için bu tür çağrılardan kaçınılmıştır.)
25. **`sealed` anahtar kelimesini neden servis sınıflarında kullandın?**
    - Kalıtım alınması amaçlanmayan servislerde (`StockEngine`, `DashboardService`, `OllamaAiAssistantService`) hem tasarım niyetini netleştirir hem de .NET JIT derleyicisinin sanal çağrı optimizasyonu yapmasına yardımcı olur.
26. **`[GeneratedRegex]` neden kullanıldı?**
    - `TireSizeParser`, `DotCodeParser`, `LabelDesignerEngine` ve `TreadixDataContextProvider` sınıflarında derleme zamanı kaynak üretimli regex kullanarak çalışma zamanı performansını artırmak için.

### C. Veritabanı, Transaction ve Performans (27–40)
27. **PostgreSQL neden tercih edildi?**
    - ACID uyumluluğu, gerçek `NUMERIC(15,4)` parasal veri tipi, `TIMESTAMPTZ` zaman dilimi desteği, `Serializable` izolasyon düzeyi, güçlü `UNIQUE` ve `FOREIGN KEY RESTRICT` kısıtları ve açık kaynak (0 TL) olması nedeniyle.
28. **Neden hem PostgreSQL hem SQLite destekleniyor?**
    - Üretim ve sunucu ortamı için PostgreSQL 16 (Docker ile 7/7 gerçek entegrasyon testi doğrulandı), sunum bilgisayarında sıfır kurulumla çevrimdışı demo gösterebilmek için ise SQLite (`treadix_academic_demo_v2.db`) desteklenir.
29. **Transaction nedir? Treadix'te nerede kullanılıyor?**
    - Birden fazla veritabanı işleminin "ya hep ya hiç" (atomik) prensibiyle yürütülmesidir. `DocumentWorkflowService.ConfirmSaleAsync`, `CancelSaleAsync`, `ConfirmPurchaseOrderAsync`, `ConfirmTransferAsync` ve `ConfirmInventoryCountAsync` metotlarında `BeginTransactionAsync` / `CommitAsync` kullanılır.
30. **Satış iptalinde stok ve müşteri bakiyesi nasıl geri alınıyor?**
    - `DocumentWorkflowService.CancelSaleAsync` (`DocumentWorkflowService.cs:92-128`) tek bir transaction içinde her satış kalemi için `StockMovementType.Return` (+miktar) uygular, ardından müşterinin `Balance` alanından satış genel toplamını düşer ve belge durumunu `Cancelled` yapar.
31. **Negatif stok nasıl engelleniyor?**
    - `StockEngine.ApplyMovementAsync` (`StockEngine.cs:72-77`) içinde `newQty = stock.Quantity + quantityDelta` hesaplanır; `allowNegative == false && newQty < 0` ise `InvalidOperationException` fırlatılır ve üstteki transaction otomatik rollback olur.
32. **Çok kalemli satışta 1. ürün stokta var, 2. ürün yoksa ne olur?**
    - 2. üründe `StockEngine` istisna fırlatır, `CommitAsync()` çağrılmaz, `await using var tx` dispose olurken 1. ürüne yapılan stok düşüşü de dahil tüm işlem geri alınır (rollback). Bu senaryo hem SQLite hem PostgreSQL 16 testleriyle kanıtlanmıştır.
33. **Finansal hesaplamalarda neden `double` yerine `decimal` kullandın?**
    - `double` ikili (binary) kayan noktalı sayı olduğu için `0.1 + 0.2 = 0.30000000000000004` gibi kuruş yuvarlama hataları üretir. `FinancialCalculator.cs` içinde tüm tutarlar `decimal` ve `MidpointRounding.AwayFromZero` ile hesaplanır.
34. **Aynı anda iki kasiyer son 2 lastiği satmaya çalışırsa ne olur?**
    - PostgreSQL 16 entegrasyon testinde (`PostgreSql_PreventsNegativeStock_UnderConcurrentSerializableSales`) doğrulandığı gibi `Serializable` transaction izolasyonu eş zamanlı yarışta ikinci işlemi reddeder ve stok eksiye düşmez.
35. **Stok hareketleri geçmişi olan bir ürün silinmeye çalışılırsa ne olur?**
    - `ProductCatalogService.DeleteOrDeactivateAsync` hareket/satış/alış geçmişi kontrolü yapar; geçmişi varsa ürünü kalıcı silmek yerine `Active = false` ile pasife alır, geçmişi yoksa siler. Ayrıca DB seviyesinde `FOREIGN KEY RESTRICT` koruması vardır.
36. **10.000 üründe arayüz donmaması için ne yaptın?**
    - `ProductCatalogService.SearchAsync` veritabanı tarafında `Skip/Take` ile 50'şer kayıtlık sayfalama ve `AsNoTracking()` kullanır. `Synthetic10KBenchmarkTests` ölçümünde 10.006 üründe sayfalama 149 ms, ebat arama 58 ms, barkod arama 66 ms sürmüştür.
37. **`AsNoTracking()` neden kullanılıyor?**
    - Salt okunur listeleme ve raporlama sorgularında EF Core'un Change Tracker bellek ve CPU maliyetini ortadan kaldırmak için.
38. **Fiziksel sayım farkı nasıl hesaplanıyor?**
    - `DocumentQueryAndCrudService.CreateInventoryCountAsync` depo stoklarını tek toplu sorguyla (N+1 olmadan) okur; `ConfirmInventoryCountAsync` ise `delta = CountedQuantity - CurrentQuantity` sıfırdan farklıysa `StockMovementType.Adjustment` hareketi yazar.
39. **SQL Injection nasıl engelleniyor?**
    - Tüm sorgular EF Core LINQ parametreli sorgularıyla yürütülür; ham SQL birleştirme yapılmaz. `SecurityAndIntegrityRegressionTests` içinde SQL injection testi yer alır.
40. **Veritabanında kaç tablo var ve ilişkiler nasıl kuruldu?**
    - 23 tablo (`TreadixDbContext.cs`). `Role-Permission` çoktan-çoğa (`role_permissions`), `Product-Barcode` ve `Sale-SaleItem` bire-çok, `(ProductId, WarehouseId)` ise `stocks` tablosunda bileşik `UNIQUE` indeks ile korunur.

### D. Treadix AI Asistan ve Ollama (41–52)
41. **Chatbot nasıl çalışıyor?**
    - Kullanıcı soruyu yazdığında `OllamaAiAssistantService`, önce `TreadixDataContextProvider` aracılığıyla salt okunur ve yetki kontrollü gerçek Treadix verilerini toplar; bunu sistem bağlamı olarak yerel `http://localhost:11434/api/chat` endpoint'ine gönderir ve NDJSON akışını (`IAsyncEnumerable<string>`) ekrana kelime kelime yazar.
42. **Ollama nedir ve neden ücretli API yerine Ollama seçtin?**
    - Ollama, açık ağırlıklı yapay zekâ modellerini (`qwen3.5:4b` gibi) doğrudan kullanıcının kendi bilgisayarında çalıştıran yerel bir sunucudur. 0 TL maliyetlidir, internet gerektirmez ve işletme verileri buluta çıkmaz.
43. **Model yanlış cevap veya halüsinasyon üretirse ne olur?**
    - Sistem prompt'u modele yalnızca `[GERÇEK TREADIX VERİSİ]` bloğundaki rakamları kullanmasını, veri yoksa uydurmamasını ve yorum kısmında bağlamda verilmeyen dönem karşılaştırmaları yapmamasını şart koşar. Ayrıca finansal toplamlar modele hesaplatılmaz; deterministik C# servislerinden (`DashboardService`, `FinancialLedgerService`) alınır. Buna rağmen hiçbir dil modeli %100 hatasız yorum garantisi veremediği için arayüzde doğrulanmış gerçek veriler ile model yorumu görsel olarak ayrılır.
44. **Chatbot veritabanını değiştirebilir mi?**
    - Mimari olarak hayır: `TreadixDataContextProvider` yalnızca salt okunur sorgu servislerini (`DashboardService`, `ProductCatalogService`, `StockMovementReportService`, `FinancialLedgerService`) çağırır; LLM'in ürettiği SQL'i çalıştıran veya yazma işlemi yapan hiçbir kod yolu yoktur.
45. **Kullanıcı chat'e "DROP TABLE products" veya "şifreleri ver" yazarsa ne olur?**
    - `TreadixDataContextProvider` içindeki `BlockedSecurityPatterns` filtresi bu tür bilinen saldırı kalıplarını Ollama'ya bile göndermeden reddeder (`AiAssistantTests` içinde 4 senaryo ile test edilmiştir). Anahtar kelime filtreleri tek başına her olası yeni saldırı varyasyonuna karşı mutlak garanti sunmadığı için asıl güvenlik katmanı, asistanın veritabanına yazma yetkisinin ve parola/bağlantı bilgisine erişiminin mimari olarak hiç bulunmamasıdır (katmanlı savunma / defense-in-depth).
46. **Yetkisiz bir kullanıcı chatbot'tan satış cirosunu öğrenebilir mi?**
    - Hayır. `TreadixDataContextProvider` kullanıcının `UserSessionDto` yetkilerini (`Sales.*`, `Stock.*`) kontrol eder; yetkisi yoksa "Yetkisiz veri erişimi" diyerek reddeder.
47. **Ollama çalışmıyorsa Treadix çöker mi?**
    - Hayır. `OllamaAiAssistantService` `HttpRequestException` ve timeout hatalarını yakalayıp kullanıcıya bilgi verir; Treadix'in diğer 12 modülü tamamen bağımsız çalışmaya devam eder.
48. **AI yanıtı üretilirken arayüz neden donmuyor?**
    - `StreamReplyAsync` tamamen `async`/`await` + `HttpCompletionOption.ResponseHeadersRead` + `IAsyncEnumerable<string>` ile çalışır; kullanıcı isterse "Durdur" butonuyla `CancellationTokenSource.Cancel()` tetikleyebilir.
49. **Sohbet geçmişi nerede saklanıyor?**
    - `ChatHistoryRepository` konuşmaları `%LOCALAPPDATA%\Treadix\ai_history\` klasöründe JSON olarak saklar.
50. **Model adını kod değiştirmeden değiştirebilir miyim?**
    - Evet. Hem `AiAssistantView` üst barındaki model seçiciden hem de `SettingsView` ekranından değiştirilip `user_preferences.json` dosyasına kaydedilebilir.
51. **Gerçek Ollama testini mock testten nasıl ayırdın?**
    - `AiAssistantTests` içinde 10 adet hızlı Mock/Güvenlik testi her koşumda çalışır; gerçek `qwen3.5:4b` testleri (`RealOllama_Qwen35_4B_AnswersRealTreadixStockQuestion` ve 15 soruluk `AiAccuracyBenchmarkTests`) `[OllamaLiveFact]` ve `[Trait("Category", ...)]` ile ayrı etiketlenmiştir. 15 soruluk 120 ürünlü canlı doğruluk testinde R09 referansında 3,02 sn ortalama (1,27 sn min / 8,72 sn maks), R10 yorum denetimi iyileştirmesi sonrasında ise 15/15 (%100,0) veri ve yorum doğruluğu ile 2,85 sn ortalama yanıt süresi (1,34 sn min / 9,94 sn maks) ölçülmüştür.
52. **Parola veya bağlantı dizesi modele gönderiliyor mu?**
    - Hayır. `TreadixDataContextProvider` yalnızca ürün, stok, depo ve cari özetlerini toplar; `PasswordHash`, `PasswordSalt`, connection string veya lisans anahtarı asla bağlama eklenmez.

### E. Raporlama, Donanım, Güvenlik ve Yedekleme (53–65)
53. **PDF nasıl oluşturuluyor ve Türkçe karakterler nasıl destekleniyor?**
    - `Treadix.Reporting/Pdf/PdfDocumentGenerator.cs` içinde `PDFsharp + MigraDoc 6.2` ve özel `WindowsSystemFontResolver` kullanılır; Windows'taki `segoeui.ttf` fontu çözülerek `ğüşıöçĞÜŞİÖÇ` ve `₺` karakterleri sorunsuz basılır.
54. **PDF belgelerinde neler yer alıyor?**
    - Treadix `TX` kurumsal amblemi, rapor başlığı, belge no, tarih, müşteri/tedarikçi ve depo bilgisi, tablo başlıkları, ara toplam/iskonto/KDV/genel toplam ve alt bilgide `Sayfa X / Y`.
55. **Excel içe aktarmada bozuk bir satır olursa ne olur?**
    - `ProductBulkImportService` satır bazlı `try/catch` ile hatalı satırı atlar, diğer geçerli satırları işler ve sonunda `BulkImportReport` ile satır numaralı hata listesi sunar.
56. **Şifreler veritabanında nasıl saklanıyor?**
    - `Treadix.Security/PasswordHasher.cs` içinde rastgele tuz (salt) ile **PBKDF2-HMAC-SHA256** (100.000 iterasyon) özetlemesi yapılır; düz metin şifre asla saklanmaz. Doğrulama zamanlama saldırılarına karşı `CryptographicOperations.FixedTimeEquals` ile yapılır.
57. **Son aktif yönetici hesabını yanlışlıkla pasife alırsam ne olur?**
    - `AuthAndRbacService.SetUserActiveStatusAsync` sistemde başka aktif `Admin` kalıp kalmadığını kontrol eder; son aktif yöneticiyse işlemi engeller.
58. **Yedekleme nasıl gerçekleştiriliyor ve güvenliği nasıl sağlanıyor?**
    - `BackupArchiveService` (`.treadixbak` v2) veriyi ZIP arşivine koyar, `manifest.json` içine SHA-256 özetini yazar ve parola verildiyse **AES-256-GCM** (PBKDF2 anahtar türetme + rastgele 12-byte nonce + authentication tag) ile şifreler.
59. **Yedek dosyası dışarıdan kurcalanırsa ne olur?**
    - Geri yükleme/doğrulama aşamasında AES-GCM etiketi veya SHA-256 özeti uyuşmaz ve `ExtractAndVerifyAsync` dosyayı reddeder.
60. **Termal etiket yazdırma nasıl çalışıyor?**
    - `LabelDesignerEngine` ürün bilgilerinden `ZPL II`, `EPL` veya `ESC-POS` ham komut metni üretir; `Win32RawPrinter` ise `winspool.drv` üzerinden yazıcıya ham bayt olarak gönderir.
61. **Etiket şablonu kaydederken Path Traversal saldırısı nasıl önleniyor?**
    - `LabelDesignerEngine.ResolveSafeTemplatePath` şablon adını regex ile sınırlar ve `Path.GetFullPath` sonucunun izin verilen kök dizin içinde kaldığını doğrular (`../../evil` reddedilir).
62. **Barkodla satış nasıl hızlandırıldı?**
    - `SalesEditorForm` üstündeki barkod kutusuna barkod okutulup Enter'a basıldığında ürün katalogdan bulunur; sepette zaten varsa miktarı 1 artırılır, yoksa yeni satır eklenir.
63. **Lastik ebat ayrıştırıcı hangi formatları anlıyor?**
    - `TireSizeParser` standart (`205/55R16 91V`), ticari (`195R14C`) ve kompakt (`2055516`) formatlarını ayrıştırır; geçersiz genişlik veya yanak değerlerini reddeder (13 birim testi vardır).
64. **DOT kodu nasıl doğrulanıyor?**
    - `DotCodeParser` 4 haneli `HHYY` formatını (hafta 01–53, makul yıl aralığı) doğrular; örneğin `5426` (54. hafta) reddedilir.
65. **Projede test kapsamı nedir?**
    - Toplam 75 xUnit testi vardır: 68 PASS (56 çekirdek/servis/güvenlik/10K/yerelleştirme/demo testi + 10 AI mock/güvenlik testi + 2 gerçek yerel Ollama `qwen3.5:4b` canlı testi), 0 FAIL ve 7 SKIPPED (Docker Desktop kapalıyken atlanan, Docker açıkken 7/7 doğrulanan PostgreSQL 16 entegrasyon testleri).
