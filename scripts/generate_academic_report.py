import os
from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml.ns import qn

TEMPLATE_PATH = r"C:\Users\cihan\Downloads\NTP-Rapor Dosyası.docx"
DIAGRAMS_DIR = r"C:\Users\cihan\Desktop\Treadix-CSharp\docs\diagrams"
ASSETS_DIR = r"C:\Users\cihan\Desktop\Treadix-CSharp\assets"
OUT_DIR = r"C:\Users\cihan\Desktop\Treadix-CSharp\docs\report"
OUT_DOCX = os.path.join(OUT_DIR, "Treadix_Akademik_Proje_Raporu.docx")
OUT_PDF = os.path.join(OUT_DIR, "Treadix_Akademik_Proje_Raporu.pdf")

os.makedirs(OUT_DIR, exist_ok=True)


def replace_text_in_paragraph(p, old, new):
    if old in p.text:
        for run in p.runs:
            if old in run.text:
                run.text = run.text.replace(old, new)
        if old in p.text:
            p.text = p.text.replace(old, new)


def add_h1(doc, text, page_break=True):
    if page_break:
        doc.add_page_break()
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(6)
    p.paragraph_format.space_after = Pt(8)
    r = p.add_run(text)
    r.bold = True
    r.font.name = "Segoe UI"
    r.font.size = Pt(15)
    r.font.color.rgb = RGBColor(13, 122, 95)
    return p


def add_h2(doc, text):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(10)
    p.paragraph_format.space_after = Pt(4)
    r = p.add_run(text)
    r.bold = True
    r.font.name = "Segoe UI"
    r.font.size = Pt(12)
    r.font.color.rgb = RGBColor(30, 41, 59)
    return p


def add_body(doc, text):
    p = doc.add_paragraph(text)
    p.paragraph_format.space_after = Pt(6)
    p.paragraph_format.line_spacing = 1.15
    for r in p.runs:
        r.font.name = "Segoe UI"
        r.font.size = Pt(10.5)
    return p


def add_bullet(doc, bold_prefix, text):
    p = doc.add_paragraph()
    p.paragraph_format.left_indent = Inches(0.28)
    p.paragraph_format.space_after = Pt(3.5)
    r0 = p.add_run("• ")
    r0.bold = True
    r0.font.name = "Segoe UI"
    r0.font.size = Pt(10.2)
    r0.font.color.rgb = RGBColor(13, 122, 95)
    r1 = p.add_run(bold_prefix)
    r1.bold = True
    r1.font.name = "Segoe UI"
    r1.font.size = Pt(10.2)
    r2 = p.add_run(text)
    r2.font.name = "Segoe UI"
    r2.font.size = Pt(10.2)
    return p


def add_code(doc, code_text):
    p = doc.add_paragraph()
    p.paragraph_format.left_indent = Inches(0.25)
    p.paragraph_format.space_before = Pt(4)
    p.paragraph_format.space_after = Pt(6)
    r = p.add_run(code_text)
    r.font.name = "Consolas"
    r.font.size = Pt(8.8)
    r.font.color.rgb = RGBColor(15, 23, 42)
    return p


def add_figure(doc, img_path, caption, width_in=6.1):
    if not os.path.exists(img_path):
        add_body(doc, f"[Görsel bulunamadı: {img_path}]")
        return
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_before = Pt(6)
    p.paragraph_format.space_after = Pt(3)
    run = p.add_run()
    run.add_picture(img_path, width=Inches(width_in))

    cap = doc.add_paragraph(caption)
    cap.alignment = WD_ALIGN_PARAGRAPH.CENTER
    cap.paragraph_format.space_after = Pt(10)
    for r in cap.runs:
        r.italic = True
        r.font.name = "Segoe UI"
        r.font.size = Pt(9.2)
        r.font.color.rgb = RGBColor(71, 85, 105)


def add_table(doc, headers, rows):
    from docx.oxml import OxmlElement
    tbl = doc.add_table(rows=1 + len(rows), cols=len(headers))
    tblPr = tbl._tbl.tblPr
    borders = OxmlElement('w:tblBorders')
    for edge in ('top', 'left', 'bottom', 'right', 'insideH', 'insideV'):
        el = OxmlElement(f'w:{edge}')
        el.set(qn('w:val'), 'single')
        el.set(qn('w:sz'), '4')
        el.set(qn('w:space'), '0')
        el.set(qn('w:color'), 'CBD5E1')
        borders.append(el)
    tblPr.append(borders)
    for i, h in enumerate(headers):
        cell = tbl.rows[0].cells[i]
        shading = OxmlElement('w:shd')
        shading.set(qn('w:fill'), 'ECFDF5')
        cell._tc.get_or_add_tcPr().append(shading)
        cell.text = h
        for p in cell.paragraphs:
            for r in p.runs:
                r.bold = True
                r.font.name = "Segoe UI"
                r.font.size = Pt(9.2)
    for r_idx, row in enumerate(rows):
        for c_idx, val in enumerate(row):
            cell = tbl.rows[r_idx + 1].cells[c_idx]
            cell.text = str(val)
            for p in cell.paragraphs:
                for r in p.runs:
                    r.font.name = "Segoe UI"
                    r.font.size = Pt(9.0)
    doc.add_paragraph()


def build_docx():
    doc = Document(TEMPLATE_PATH)

    # 1. Kapak ve Önsöz metinlerini güncelle (Fırat Üniversitesi logosu ve kapak düzeni korunur)
    for p in doc.paragraphs:
        replace_text_in_paragraph(p, "E-Sağlık Danışmanı", "Treadix – Lastik Satış, Stok ve Cari Hesap Yönetim Sistemi")
        replace_text_in_paragraph(p, "195541099 Ahmet ARSLAN", "250541107 Cihan AKALIN")
        replace_text_in_paragraph(p, "Ahmet ARSLAN", "Cihan AKALIN")

    # Şablondaki taslak yönerge tablosunu kaldır (gerçek içerikle değiştirilecek)
    for tbl in list(doc.tables):
        tbl._element.getparent().remove(tbl._element)

    # ── 1. GİRİŞ ──────────────────────────────────────────────────────────
    add_h1(doc, "1. GİRİŞ", page_break=False)

    add_h2(doc, "1.1. Projenin Tanıtılması")
    add_body(doc,
        "Treadix, lastik satışı ve çoklu depo takibi yapan işletmeler için C# programlama dili ve .NET 10 LTS platformu "
        "kullanılarak geliştirilmiş bir masaüstü kurumsal kaynak planlama (ERP) uygulamasıdır. Genel amaçlı stok takip "
        "programlarından farklı olarak lastik sektörüne özgü teknik parametreleri (taban genişliği, yanak oranı, jant çapı, "
        "yük ve hız endeksi, DOT üretim haftası/yılı, RunFlat ve XL özellikleri) doğrudan veri modelinde ve doğrulama "
        "katmanında işler.")

    add_h2(doc, "1.2. Projenin Amacı")
    add_body(doc,
        "Lastik bayileri ve toptancılarında stokların Excel tabloları veya defter üzerinden takip edilmesi; hatalı ebat "
        "girişlerine, negatif stoklara, satış iptalinde cari bakiyenin güncellenmemesine ve depolar arası miktar uyuşmazlıklarına "
        "yol açmaktadır. Treadix projesinin amacı, tüm alış, satış, depo transferi, fiziksel sayım ve cari hesap süreçlerini "
        "tek bir atomik veritabanı işlem (transaction) disiplini altında toplayarak veri tutarlılığını garanti altına almaktır.")

    add_h2(doc, "1.3. Projenin Kapsamı")
    add_body(doc,
        "Proje; ürün kataloğu ve akıllı ebat/DOT ayrıştırma, çoklu barkod, depo bazlı stok takibi, depolar arası transfer, "
        "fiziksel stok sayımı, çok kalemli satış ve satın alma belgeleri, müşteri/tedarikçi cari hesap ve tahsilat/ödeme takibi, "
        "canlı kontrol paneli (Dashboard), PDF ve Excel raporlama, ZPL II / EPL / ESC-POS termal etiket üretimi, rol tabanlı "
        "yetkilendirme (RBAC), AES-256-GCM şifreli yedekleme ve yerel Ollama (qwen3.5:4b) tabanlı salt okunur Treadix AI Asistan "
        "modüllerini kapsamaktadır.")

    add_h2(doc, "1.4. Kullanılan Teknolojiler")
    add_table(doc, ["Katman / Alan", "Teknoloji / Kütüphane", "Kullanım Amacı"], [
        ["Programlama Dili ve Platform", "C# / .NET 10 LTS", "Tip güvenliği, async/await, yüksek performans ve uzun süreli destek"],
        ["Masaüstü Arayüz", "DevExpress WinForms 26.2.3", "FluentDesignForm, AccordionControl, GridControl, ChartControl, WXI / WXI Darkness"],
        ["Veritabanı ve ORM", "PostgreSQL 16 (Npgsql) & SQLite + EF Core 10", "23 tabloluk ilişkisel şema, ACID transaction, çevrimdışı akademik demo modu"],
        ["Doğrulama ve Loglama", "FluentValidation 12 & Serilog 4", "Kural tabanlı form doğrulama ve günlük dosya bazlı hata/işlem kayıtları"],
        ["Raporlama ve Aktarım", "PDFsharp + MigraDoc 6.2, ClosedXML, CsvHelper", "Logolu/sayfa numaralı Türkçe PDF belgeleri, Excel toplu içe/dışa aktarım"],
        ["Donanım ve Güvenlik", "ZXing.Net, Win32RawPrinter, PBKDF2, AES-256-GCM", "Barkod, ZPL II termal etiket, parola özetleme ve şifreli .treadixbak yedek"],
        ["Yerel Yapay Zekâ", "Ollama (qwen3.5:4b, localhost:11434)", "İnternet gerektirmeyen, salt okunur ve yetki kontrollü Türkçe AI Asistan"],
        ["Otomatik Test", "xUnit 2.9.3", "73 otomatik test (çekirdek, güvenlik, 10K performans, AI, PostgreSQL 16)"]
    ])

    # ── 2. PROJE PLANI ────────────────────────────────────────────────────
    add_h1(doc, "2. PROJE PLANI")

    add_h2(doc, "2.1. Sistemin Kullanıcıları")
    add_bullet(doc, "Sistem Yöneticisi (Admin): ", "Tüm modüllere tam erişim (Admin.*); kullanıcı oluşturma, rol/izin matrisi yönetimi, şifre sıfırlama, audit log inceleme ve şifreli yedekleme işlemlerini yürütür.")
    add_bullet(doc, "Depo / Şube Yöneticisi (Manager): ", "Ürün kataloğu, stok giriş/çıkışı, depolar arası transfer, fiziksel sayım, satın alma ve raporlama işlemlerini yönetir.")
    add_bullet(doc, "Operasyon Kullanıcısı (User): ", "Günlük barkodlu satış oluşturma, stok sorgulama ve yetkisi dahilinde Treadix AI Asistan üzerinden bilgi sorgulama yapar.")

    add_h2(doc, "2.2. Gantt İş Akış Diyagramı")
    add_body(doc,
        "Aşağıdaki Gantt diyagramı, Git depo geçmişi (Cihanak1/Treadix-Desktop) ve akademik takvim esas alınarak "
        "gerçekleşen geliştirme aşamaları ile 30 Aralık 2026 sunum tarihine kadar planlanan son kontrol sürecini ayrı ayrı göstermektedir.")
    add_figure(doc, os.path.join(DIAGRAMS_DIR, "07_Gantt_Is_Akis_Diyagrami.png"),
               "Şekil 2.1: Treadix Gantt İş Akış Diyagramı (Gerçekleşen ve Planlanan Aşamalar)")

    add_h2(doc, "2.3. İşlevsel İhtiyaçlar")
    add_bullet(doc, "Ürün ve Lastik Ebat Yönetimi: ", "Serbest metin ebat ayrıştırma (205/55R16 91V), DOT doğrulama (1226), çoklu barkod, alış/toptan/satış fiyatı ve Excel toplu aktarım.")
    add_bullet(doc, "Stok ve Depo Yönetimi: ", "Çoklu depo stok takibi, kritik stok uyarıları (<4 kırmızı), depolar arası transfer, fiziksel sayım ve tek hareket defteri.")
    add_bullet(doc, "Satış, Alış ve Cari Hesap: ", "Barkodla kalem ekleme, decimal KDV/iskonto hesabı, atomik stok ve cari bakiye güncelleme, iptal geri alımı, tahsilat ve ödeme.")
    add_bullet(doc, "Kontrol Paneli ve Raporlama: ", "Canlı KPI göstergeleri, 7 günlük satış/alış grafiği, marka dağılımı, logolu PDF fatura/stok raporu ve Excel dışa aktarım.")
    add_bullet(doc, "Güvenlik ve Yerel AI Asistan: ", "PBKDF2 parola saklama, RBAC yetki kontrolü, son aktif yönetici koruması, AES-256-GCM yedekleme ve salt okunur Ollama AI sohbet asistanı.")

    add_h2(doc, "2.4. İşlevsel Olmayan İhtiyaçlar")
    add_bullet(doc, "Performans: ", "10.000+ ürün içeren katalogda sayfalanmış arama 250 ms altında çalışır (ölçülen: sayfalama 149 ms, ebat arama 58 ms, barkod arama 66 ms).")
    add_bullet(doc, "Veri Bütünlüğü ve Güvenlik: ", "Parasal hesaplamalarda yalnızca decimal kullanılır; tüm veritabanı sorguları parametrelidir; negatif stok transaction içinde engellenir.")
    add_bullet(doc, "Çevrimdışı Çalışabilirlik ve Arayüz: ", "Uygulama ve yerel Ollama modeli internet bağlantısı olmadan çalışır; WXI / WXI Darkness açık/koyu tema ve 1366x768 – 1920x1080 çözünürlük desteklenir.")

    add_h2(doc, "2.5. UML Diyagramları")
    add_body(doc, "Projenin gerçek kaynak kodundan ve servis etkileşimlerinden üretilen beş zorunlu UML diyagramı ile katmanlı sistem mimarisi aşağıda sunulmuştur.")
    add_figure(doc, os.path.join(DIAGRAMS_DIR, "01_UML_Class_Diagram.png"), "Şekil 2.2: UML Sınıf Diyagramı (Class Diagram)")
    add_figure(doc, os.path.join(DIAGRAMS_DIR, "02_UML_UseCase_Diagram.png"), "Şekil 2.3: UML Kullanım Durumu Diyagramı (Use Case Diagram)")
    add_figure(doc, os.path.join(DIAGRAMS_DIR, "03_UML_Activity_Diagram.png"), "Şekil 2.4: UML Aktivite Diyagramı (Satış Onayı ve Atomik Rollback)")
    add_figure(doc, os.path.join(DIAGRAMS_DIR, "04_UML_Sequence_Diagram.png"), "Şekil 2.5: UML Sıralama Diyagramı (Sequence Diagram)")
    add_figure(doc, os.path.join(DIAGRAMS_DIR, "05_UML_Communication_Diagram.png"), "Şekil 2.6: UML Etkileşim / İletişim Diyagramı (Treadix AI Asistan)")
    add_figure(doc, os.path.join(DIAGRAMS_DIR, "08_Sistem_Mimarisi.png"), "Şekil 2.7: Katmanlı Sistem Mimarisi")

    # ── 3. PROJE GERÇEKLEŞTİRİLMESİ ──────────────────────────────────────
    add_h1(doc, "3. PROJE GERÇEKLEŞTİRİLMESİ")

    add_h2(doc, "3.1. Modüllerin, Formların ve Nesne Tabanlı Programlama Yapısının Tasarımı")
    add_body(doc,
        "Treadix.Desktop.DevExpress arayüz katmanı, iş mantığından tamamen ayrılmış olarak FluentDesignForm, AccordionControl "
        "ve NavigationFrame mimarisi üzerinde 13 modül ekranı ve 1 giriş formu (LoginForm) olarak geliştirilmiştir. Tüm ekranlar "
        "soyut BaseModuleControl sınıfından türetilerek ortak tema, DI kapsamı (IServiceScopeFactory), güvenli asenkron çalışma "
        "ve kısayol yönetimini kalıtım ve çok biçimlilik yoluyla devralır.")

    add_table(doc, ["Ekran / Form", "DevExpress Bileşenleri", "Bağlı Servisler ve Temel İşlevler"], [
        ["LoginForm", "XtraForm, TextEdit, SimpleButton", "AuthAndRbacService — PBKDF2 parola doğrulama ve oturum başlatma"],
        ["MainShellForm", "FluentDesignForm, AccordionControl, NavigationFrame, AlertControl", "Sol navigasyon, global arama (Ctrl+K), WXI/Darkness tema geçişi, canlı durum çubuğu"],
        ["DashboardView", "ChartControl, GridControl, XtraTabControl", "DashboardService — 6 KPI, 7 günlük satış/alış grafiği, marka dağılımı, kritik stoklar"],
        ["ProductCatalogView & ProductEditorForm", "GridControl, LayoutControl, LookUpEdit, SpinEdit, DXErrorProvider", "ProductCatalogService, TireSizeParser, DotCodeParser, ClosedXML Excel içe/dışa aktarım"],
        ["StockManagementView", "GridControl (koşullu renk), XtraTabControl", "IStockEngine, StockMovementReportService, PdfDocumentGenerator"],
        ["WarehouseAndTransferView & InventoryCountView", "GridControl, LookUpEdit, XtraTabControl", "Depo CRUD, transfer onay/iptal geri alımı ve fiziksel sayım fark işleme"],
        ["SalesDocumentView & SalesEditorForm", "GridControl, LookUpEdit, SpinEdit", "Barkodla satış kalemi ekleme, stok kontrolü, atomik onay/iptal, PDF fatura"],
        ["PurchaseDocumentView & PurchaseEditorForm", "GridControl, LookUpEdit, SpinEdit", "Tedarikçi alış belgesi, maliyet hesabı, stok girişi ve iptal geri alımı"],
        ["FinancialLedgerView", "GridControl, DateEdit, XtraTabControl", "FinancialLedgerService — Müşteri tahsilat, tedarikçi ödeme, brüt kâr/marj, PDF/Excel ekstre"],
        ["MasterDataView (6 Modül)", "XtraTabControl, GridControl, LayoutControl", "MasterDataService — Marka, Mevsim, Desen, Depo, Tedarikçi, Müşteri CRUD"],
        ["HardwareAndLabelView", "LookUpEdit, ComboBoxEdit, MemoEdit", "LabelDesignerEngine (ZPL II/EPL/ESC-POS) ve Win32RawPrinter"],
        ["AdminCenterView", "XtraTabControl, CheckedListBoxControl, GridControl", "AuthAndRbacService (son admin korumalı), AuditLog, BackupArchiveService (.treadixbak)"],
        ["SettingsView", "LayoutControl, ComboBoxEdit, CheckEdit", "UserPreferencesStore — Tema, DB, yazıcı, barkod, Ollama AI ayarları ve Hakkında"],
        ["AiAssistantView", "SplitContainerControl, RichTextBox, MemoEdit, ComboBoxEdit", "IAiAssistantService (Ollama streaming), ChatHistoryRepository, RBAC salt okunur bağlam"]
    ])

    add_body(doc,
        "Aşağıda gerçek DevExpress WinForms 26.2.3 (WXI Açık ve WXI Darkness Koyu) uygulamasından alınan nihai ekran görüntüleri yer almaktadır:")
    after_dir = r"C:\Users\cihan\Desktop\Treadix-CSharp\docs\screenshots_AFTER"
    screenshots_to_embed = [
        ("01_login_light.png", "Şekil 3.1: Treadix Giriş Ekranı (LoginForm — WXI Açık Tema)", 4.0),
        ("02_dashboard_light.png", "Şekil 3.2: Kontrol Paneli — Canlı KPI, 7 Günlük Trend ve Marka Dağılımı (WXI Açık Tema)", 6.0),
        ("02_dashboard_dark.png", "Şekil 3.3: Kontrol Paneli — Koyu Tema Doğrulaması (WXI Darkness)", 6.0),
        ("03_products_light.png", "Şekil 3.4: Ürün Kataloğu — 120 Ürün, Akıllı Filtreleme ve Depo Stok Detay Paneli", 6.0),
        ("04_stock_light.png", "Şekil 3.5: Stok Yönetimi — Depo Bazlı Stok ve Kritik Seviye Renklendirmesi", 6.0),
        ("05_warehouses_light.png", "Şekil 3.6: Depo ve Transfer Yönetimi", 6.0),
        ("06_inventory_light.png", "Şekil 3.7: Fiziksel Stok Sayımı Ekranı", 6.0),
        ("07_sales_light.png", "Şekil 3.8: Satış İşlemleri — Özet Bandı, Belge Listesi ve Seçili Satış Kalemleri", 6.0),
        ("08_purchases_light.png", "Şekil 3.9: Alış İşlemleri ve Maliyet Özeti", 6.0),
    ]
    for fname, cap, w in screenshots_to_embed:
        fpath = os.path.join(after_dir, fname)
        if os.path.exists(fpath):
            add_figure(doc, fpath, cap, width_in=w)

    add_h2(doc, "3.1.1. Nesne Tabanlı Programlama (YMH219) Kavramlarının Projede Kullanımı")
    add_table(doc, ["OOP Kavramı", "Gerçek Dosya ve Sınıf", "Kullanım Amacı"], [
        ["Abstraction & Inheritance", "Views/BaseModuleControl.cs", "Tüm 13 modül ekranının türediği soyut temel sınıf; ortak yaşam döngüsü ve hata yönetimi"],
        ["Polymorphism", "ProductCatalogView.RefreshDataAsync(), SalesDocumentView.OnNewRequested()", "MainShellForm'un aktif modülü somut tipini bilmeden BaseModuleControl üzerinden yenilemesi"],
        ["Interface", "IStockEngine, IAiAssistantService, ITreadixDataContextProvider, IPasswordHasher", "Bağımlılıkları soyutlayarak test edilebilirlik (mock/stub) ve modülerlik sağlama"],
        ["Encapsulation", "Product, Customer, AppSessionContext, UserPreferencesStore", "Alan doğrulama, özel (private) durum koruması ve yalnızca kontrollü metotlarla güncelleme"],
        ["Generic & Collections", "PagedResult<T>, IReadOnlyList<T>, Dictionary<string, ...>, HashSet<string>", "Tip güvenli sayfalama, hızlı anahtar araması ve izin kümesi kontrolü"],
        ["Event & Delegate", "DevExpressThemeManager.ThemeChanged, MainShellForm.LogoutRequested, IMessenger", "Tema değişimi, oturum kapatma ve 19 domain olayının gevşek bağlı (decoupled) bildirimi"],
        ["Exception Handling", "BaseModuleControl.RunSafeAsync, StockEngine (InvalidOperationException)", "Yetersiz stok, doğrulama ve ağ hatalarının kullanıcıya kontrollü ve güvenli iletimi"],
        ["Async / Await & Streaming", "OllamaAiAssistantService.StreamReplyAsync (IAsyncEnumerable<string>)", "Veritabanı ve yerel AI yanıtlarında arayüz donmasını tamamen engelleme"],
        ["Dependency Injection", "Program.cs (IServiceCollection, IServiceScopeFactory)", "Servis ömürlerinin (Singleton/Scoped/Transient) merkezi konteynerden yönetilmesi"]
    ])

    add_h2(doc, "3.1.2. Treadix AI Asistan Mimarisi ve Veri Güvenliği")
    add_body(doc,
        "Treadix AI Asistan, arayüzden tamamen bağımsız Treadix.AI sınıf kütüphanesi olarak tasarlanmıştır. Yerel makinede "
        "çalışan Ollama servisi (http://localhost:11434) ve qwen3.5:4b modeli üzerinden ücretli bulut API bağımlılığı olmadan "
        "streaming yanıt üretir. Veri güvenliği için TreadixDataContextProvider sınıfı şu kuralları zorunlu kılar: "
        "(1) LLM tarafından üretilen hiçbir SQL sorgusu çalıştırılmaz; (2) Stok, fiyat, satış, kullanıcı veya cari bakiye "
        "değişikliğine izin verilmez; (3) Kullanıcının rol ve yetkileri (Stock.*, Sales.*) yapay zekâ sorgularında da uygulanır; "
        "(4) Parola özetleri, tuz değerleri ve bağlantı dizeleri modele asla gönderilmez; (5) Prompt injection ve yazma girişimleri "
        "otomatik engellenir; (6) Finansal hesaplamalar modele değil deterministik FinancialLedgerService ve DashboardService "
        "servislerine yaptırılır. Ollama kapalı olduğunda Treadix'in diğer tüm modülleri kesintisiz çalışmaya devam eder.")
    add_body(doc,
        "Gerçek yerel qwen3.5:4b modeli üzerinde yürütülen 15 soruluk doğruluk testinde (kritik stok, günlük/aylık satış, "
        "brüt kâr, müşteri borçları, depo dağılımı, ebat sorgusu, olmayan ebat halüsinasyon testi ve kullanım kılavuzu) "
        "15/15 (%100,0) doğruluk ve 2,52 saniye ortalama yanıt süresi (en hızlı 1,70 sn, en yavaş 5,52 sn) elde edilmiştir.")

    add_h2(doc, "3.2. Veritabanı Tasarımı (ER Diyagramı)")
    add_body(doc,
        "Treadix veritabanı 23 ilişkisel tablodan oluşmaktadır. Tüm tablolar Entity Framework Core 10 Fluent API ile "
        "TreadixDbContext içinde tanımlanmıştır; hem PostgreSQL 16 (NUMERIC(15,4), TIMESTAMPTZ, UNIQUE ve FOREIGN KEY RESTRICT) "
        "hem de çevrimdışı akademik demo için SQLite üzerinde aynı şema ile çalışır.")
    add_figure(doc, os.path.join(DIAGRAMS_DIR, "06_ER_Genel_Mimari.png"), "Şekil 3.2: Genel Veritabanı ER Mimarisi (23 Tablo)")
    add_figure(doc, os.path.join(DIAGRAMS_DIR, "06b_ER_Stok_ve_Operasyonlar.png"), "Şekil 3.3: Ürün, Stok, Satış ve Hareket Defteri Ayrıntılı ER Diyagramı")

    add_h2(doc, "3.3. Çıktılar ve Raporlar")
    add_body(doc,
        "Uygulama; PDFsharp + MigraDoc 6.2 kullanarak Treadix amblemi, Türkçe karakter destekli Segoe UI yazı tipi, belge "
        "tarihi, tablo başlıkları, finansal ara toplam/iskonto/KDV/genel toplam alanları ve 'Sayfa X / Y' alt bilgisi içeren "
        "ticari fatura ve depo stok PDF raporları üretir. Ayrıca ClosedXML ile .xlsx Excel ürün kataloğu ve cari hesap ekstresi "
        "dışa/içe aktarımı, CsvHelper ile UTF-8 BOM destekli CSV aktarımı desteklenir.")
    add_figure(doc, os.path.join(OUT_DIR, "sample_invoice_preview.png"),
               "Şekil 3.4: Treadix PDFsharp + MigraDoc Gerçek Satış Faturası PDF Çıktı Örneği", width_in=5.2)

    # ── 4. PROJEDE ÖNGÖRÜLEN EKSİKLİKLER ─────────────────────────────────
    add_h1(doc, "4. PROJEDE ÖNGÖRÜLEN EKSİKLİKLER")

    add_h2(doc, "4.1. Planlanan Ancak Eksik Kalan veya Ortam Bağımlı Kalan Noktalar")
    add_bullet(doc, "Fiziksel Donanım Testleri: ", "ZPL II / EPL / ESC-POS etiket komut üretimi ve Win32 ham yazıcı arayüzü kodlanıp test edilmiş olmakla birlikte, fiziksel termal barkod yazıcı ve USB/COM barkod okuyucu cihazı üzerinde canlı donanım testi cihaz erişimine bağlıdır.")
    add_bullet(doc, "DevExpress Dağıtım Lisansı: ", "Proje, yerel kurulu DevExpress 26.2.3 değerlendirme sürümü ile derlenmektedir; ticari dağıtım için geçerli bir DevExpress lisansı gerekmektedir (akademik sunum geliştiricinin kendi bilgisayarında yapılmaktadır).")
    add_bullet(doc, "Otomatik MSI/Inno Setup Derleyici: ", "Geliştirme makinesinde Inno Setup (iscc) kurulu olmadığı için kurulum betiği (.iss) hazırlanmış, buna ek olarak doğrudan çalışabilen Windows Portable paket ve PowerShell kurulum/kaldırma (Setup/Uninstall) sihirbazı üretilmiştir.")

    add_h2(doc, "4.2. Projeye Eklenebilecek Modüller")
    add_bullet(doc, "E-Fatura / E-Arşiv Entegrasyonu: ", "GİB veya özel entegratör API'leri üzerinden doğrudan e-belge gönderimi.")
    add_bullet(doc, "Lastik Otel (Mevsimlik Emanet) Takibi: ", "Müşterilerin yazlık/kışlık lastiklerinin raf ve plaka bazlı emanet takibi.")
    add_bullet(doc, "Mobil El Terminali Uygulaması: ", "Depo içi hızlı barkod sayımı ve sevkiyat doğrulaması için companion mobil uygulama.")

    # ── 5. PROJE TESLİM ──────────────────────────────────────────────────
    add_h1(doc, "5. PROJE TESLİM VE KURULUM")
    add_body(doc,
        "Proje; kaynak kodları, Release derlemesi, taşınabilir (portable) uygulama klasörü, Windows kurulum/kaldırma betikleri, "
        "Inno Setup kaynak dosyası (TreadixSetup.iss), UML/ER diyagramları, test raporları, kullanım kılavuzu ve sunum rehberi "
        "ile birlikte Masaüstü üzerindeki 'Treadix-Teslim' klasöründe ve tek parça ZIP arşivinde teslim edilmektedir.")
    add_bullet(doc, "Adım 1 — Kurulum: ", "'02_Kurulum\\Install-Treadix.ps1' (veya '01_Uygulama\\Treadix.Desktop.DevExpress.exe') çalıştırılır. .NET 10 Desktop Runtime yüklü bir Windows 10/11 bilgisayarda ek veritabanı kurulumu gerekmeden demo modu otomatik başlar.")
    add_bullet(doc, "Adım 2 — Giriş: ", "Açılan giriş ekranında akademik demo hesabı (admin / admin) ile oturum açılır. Uygulama %LOCALAPPDATA%\\Treadix\\data\\treadix_demo.db dosyasını ve örnek 6 lastik, 3 depo, 3 müşteri, 3 tedarikçi ve ticari belgeleri otomatik oluşturur.")
    add_bullet(doc, "Adım 3 — Yerel AI Asistan (Opsiyonel): ", "Yerel Ollama servisi çalışıyor ve qwen3.5:4b modeli yüklü ise 'Treadix AI Asistan' modülü internet bağlantısı olmadan canlı Türkçe cevap üretir.")

    # ── 6. SONUÇ ──────────────────────────────────────────────────────────
    add_h1(doc, "6. SONUÇ")
    add_body(doc,
        "Treadix projesi kapsamında, gerçek bir ticari lastik ve çoklu depo işletmesinin ihtiyaç duyduğu stok, alış, satış, "
        "transfer, fiziksel sayım, cari hesap, raporlama, güvenlik ve yerel yapay zekâ destekli sorgulama süreçleri katmanlı "
        "bir C# / .NET 10 mimarisiyle eksiksiz olarak hayata geçirilmiştir. Otomatik test paketinde 66 test (55 çekirdek/servis, "
        "10 AI güvenlik/mock ve 1 gerçek yerel Ollama qwen3.5:4b canlı testi) sıfır hata ile geçmiş; PostgreSQL 16 Docker "
        "entegrasyon testleri ise daha önceki aşamada 7/7 doğrulanmış ve ortam kapalıyken dürüstçe atlanan (SKIPPED) olarak raporlanmıştır.")
    add_body(doc,
        "Bu geliştirme süreci boyunca nesne tabanlı programlama ilkelerinin (soyutlama, kalıtım, çok biçimlilik, kapsülleme, "
        "arayüzler ve bağımlılık enjeksiyonu) büyük ölçekli bir masaüstü projesinde kod sürdürülebilirliğini ve test edilebilirliğini "
        "nasıl doğrudan artırdığı uygulamalı olarak deneyimlenmiştir.")

    # ── 7. KAYNAKLAR ──────────────────────────────────────────────────────
    add_h1(doc, "7. KAYNAKLAR")
    refs = [
        "Microsoft Learn — .NET 10 ve C# Dokümantasyonu: https://learn.microsoft.com/dotnet/",
        "Microsoft Learn — Entity Framework Core 10 Dokümantasyonu: https://learn.microsoft.com/ef/core/",
        "DevExpress WinForms 26.2 Resmi Dokümantasyonu: https://docs.devexpress.com/WindowsForms/",
        "PostgreSQL 16 Resmi Dokümantasyonu: https://www.postgresql.org/docs/16/",
        "PDFsharp & MigraDoc 6.2 Resmi Dokümantasyonu: https://docs.pdfsharp.net/",
        "ClosedXML Resmi Deposu: https://github.com/ClosedXML/ClosedXML",
        "FluentValidation Resmi Dokümantasyonu: https://docs.fluentvalidation.net/",
        "Ollama Yerel LLM Çalışma Ortamı ve REST API Dokümantasyonu: https://ollama.com/",
        "xUnit.net Test Çerçevesi Dokümantasyonu: https://xunit.net/",
        "Treadix Proje Deposu (Cihan Akalın): https://github.com/Cihanak1/Treadix-Desktop",
        "Not: Geliştirme, test otomasyonu, diyagram üretimi ve dokümantasyon düzenleme süreçlerinde yapay zekâ tabanlı kodlama asistanı desteğinden yararlanılmış; tüm mimari kararlar, kod derlemeleri ve test doğrulamaları yerel geliştirme ortamında bizzat kontrol edilmiştir."
    ]
    for i, ref in enumerate(refs, 1):
        add_body(doc, f"[{i}] {ref}")

    doc.save(OUT_DOCX)
    print("DOCX saved:", OUT_DOCX)


def convert_to_pdf():
    import win32com.client
    word = win32com.client.DispatchEx("Word.Application")
    word.Visible = False
    try:
        doc = word.Documents.Open(os.path.abspath(OUT_DOCX))
        doc.SaveAs(os.path.abspath(OUT_PDF), FileFormat=17)  # wdFormatPDF = 17
        doc.Close(False)
        print("PDF saved:", OUT_PDF)
    finally:
        word.Quit()


if __name__ == "__main__":
    build_docx()
    convert_to_pdf()
