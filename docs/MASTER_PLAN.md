# Treadix — Master Geliştirme ve Nihai Teslim Planı

- **Proje:** Treadix — Lastik Satış, Stok ve Cari Hesap Yönetim Sistemi
- **Ders:** YMH219 Nesne Tabanlı Programlama (Fırat Üniversitesi, Teknoloji Fakültesi, Yazılım Mühendisliği)
- **Geliştirici:** 250541107 Cihan Akalın
- **Sunum Tarihi:** 30 Aralık 2026
- **Referans Çekirdek:** `HEAD 8af72db` / Tag `v0.5.0-cekirdek-kararli` (40 commit, 58 otomatik test)
- **Hedef Teknoloji:** .NET 10 LTS, DevExpress WinForms 26.2.3 (WXI / WXI Darkness), PostgreSQL 16 + SQLite Demo, PDFsharp + MigraDoc, ClosedXML, Ollama (`qwen3.5:4b`)

## Milestone Yol Haritası

| Aşama | Kapsam | Temel Çıktılar |
|---|---|---|
| **06B** | Ana Pencere ve Tasarım Sistemi | `Treadix.Desktop.DevExpress` projesi, `FluentDesignForm`, `AccordionControl`, `NavigationFrame`, WXI / WXI Darkness tema geçişi ve kalıcı kayıt, Treadix SVG/PNG logo, üst işlem alanı, bildirimler (`AlertControl`), durum çubuğu, global arama, klavye kısayolları |
| **07** | Ürün, Stok ve Depo Yönetimi | `ProductCatalogView`, `ProductEditorForm` (ebat/DOT canlı ayrıştırma, çoklu barkod, Excel içe/dışa aktar), `StockManagementView` (kritik stok renklendirme, hızlı düzeltme, stok hareket raporu, PDF), `WarehouseAndTransferView`, `InventoryCountView`, `MasterDataView` (6 modül) |
| **08** | Satış, Alış ve Finans | `SalesDocumentView` & `SalesEditorForm` (barkodla ürün ekleme, indirim/KDV, stok kontrolü, atomik onay/iptal, PDF), `PurchaseDocumentView` & `PurchaseEditorForm`, `FinancialLedgerView` (cari bakiye, tahsilat, ödeme, ekstre, PDF/Excel) |
| **09** | Dashboard ve Raporlama | `DashboardView` (`ChartControl` ile 7 günlük satış/alış, marka satış dağılımı, stok dağılımı; KPI kartları, kritik stok, en çok satanlar, son işlemler), logolu ve sayfa numaralı PDF rapor geliştirmeleri |
| **10** | Kullanıcı, Güvenlik ve Ayarlar | `LoginForm`, `AdminCenterView` (kullanıcı/rol/izin matrisi, şifre değiştirme/sıfırlama, son admin koruması, audit log, şifreli `.treadixbak` yedekleme/geri yükleme), `HardwareAndLabelView`, `SettingsView` (DB, tema, yazıcı, barkod, AI ayarları), `AboutForm` |
| **10B** | Treadix AI Asistan | `Treadix.AI` kütüphanesi (`IAiAssistantService`, `OllamaAiAssistantService`, `ChatMessage`, `ChatConversation`, `ChatContext`, `AiAssistantSettings`, `ChatHistoryRepository`, salt okunur `TreadixDataContextProvider`), streaming + iptal + RBAC + prompt injection koruması + `AiAssistantView` |
| **11** | Görsel Kalite ve Testler | Gerçek uygulamada tüm ekranların açık/koyu tema, boş/dolu veri, hata ve boyutlandırma doğrulaması + ekran görüntüleri; mevcut 58 testin korunması + yeni UI/AI/rapor/güvenlik testleri; Debug & Release derleme kontrolü |
| **Akademik** | UML/ER Diyagramları, Rapor, Sunum | 5 UML diyagramı + ER + Gantt (gerçek koddan, Mermaid/PlantUML + yüksek çözünürlüklü PNG), `NTP-Rapor Dosyası.docx` şablonuyla DOCX + PDF akademik rapor, 60+ soru-cevaplı sunum ve OOP rehberi |
| **12** | Paketleme ve Nihai Teslim | Release build, portable uygulama, kurulum paketi, kaynak kod paketi, kullanım/kurulum kılavuzları, masaüstünde `Treadix-Teslim/` + ZIP arşivi, secret taraması, GitHub senkronizasyonu |
