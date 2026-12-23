import os
from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml.ns import qn

TEMPLATE_PATH = r"C:\Users\cihan\Downloads\NTP-Rapor Dosyası.docx"
DIAGRAMS_DIR = r"C:\Users\cihan\Desktop\Treadix-CSharp\docs\diagrams"
R09_SHOTS_DIR = r"C:\Users\cihan\Desktop\Treadix-CSharp\docs\screenshots_R09"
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
    p.paragraph_format.space_before = Pt(4)
    p.paragraph_format.space_after = Pt(8)
    p.paragraph_format.keep_with_next = True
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
    p.paragraph_format.keep_with_next = True
    r = p.add_run(text)
    r.bold = True
    r.font.name = "Segoe UI"
    r.font.size = Pt(12)
    r.font.color.rgb = RGBColor(30, 41, 59)
    return p


def add_body(doc, text):
    p = doc.add_paragraph(text)
    p.paragraph_format.space_after = Pt(5.5)
    p.paragraph_format.line_spacing = 1.15
    for r in p.runs:
        r.font.name = "Segoe UI"
        r.font.size = Pt(10.2)
    return p


def add_bullet(doc, bold_prefix, text):
    p = doc.add_paragraph()
    p.paragraph_format.left_indent = Inches(0.26)
    p.paragraph_format.space_after = Pt(3.5)
    r0 = p.add_run("• ")
    r0.bold = True
    r0.font.name = "Segoe UI"
    r0.font.size = Pt(10.0)
    r0.font.color.rgb = RGBColor(13, 122, 95)
    r1 = p.add_run(bold_prefix)
    r1.bold = True
    r1.font.name = "Segoe UI"
    r1.font.size = Pt(10.0)
    r2 = p.add_run(text)
    r2.font.name = "Segoe UI"
    r2.font.size = Pt(10.0)
    return p


class FigureCounter:
    def __init__(self):
        self._counts = {}

    def next_label(self, chapter: int, title: str) -> str:
        n = self._counts.get(chapter, 0) + 1
        self._counts[chapter] = n
        return f"Şekil {chapter}.{n}: {title}"


def add_figure(doc, img_path, caption, description=None, width_in=5.9):
    if not os.path.exists(img_path):
        add_body(doc, f"[Görsel bulunamadı: {img_path}]")
        return
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_before = Pt(5)
    p.paragraph_format.space_after = Pt(2)
    p.paragraph_format.keep_with_next = True
    run = p.add_run()
    run.add_picture(img_path, width=Inches(width_in))

    cap = doc.add_paragraph(caption)
    cap.alignment = WD_ALIGN_PARAGRAPH.CENTER
    cap.paragraph_format.space_after = Pt(3 if description else 8)
    if description:
        cap.paragraph_format.keep_with_next = True
    for r in cap.runs:
        r.italic = True
        r.bold = True
        r.font.name = "Segoe UI"
        r.font.size = Pt(9.0)
        r.font.color.rgb = RGBColor(51, 65, 85)

    if description:
        desc = doc.add_paragraph(description)
        desc.paragraph_format.space_after = Pt(8)
        desc.paragraph_format.line_spacing = 1.12
        for r in desc.runs:
            r.font.name = "Segoe UI"
            r.font.size = Pt(9.5)
            r.font.color.rgb = RGBColor(30, 41, 59)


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
                r.font.size = Pt(9.0)
    for r_idx, row in enumerate(rows):
        for c_idx, val in enumerate(row):
            cell = tbl.rows[r_idx + 1].cells[c_idx]
            cell.text = str(val)
            for p in cell.paragraphs:
                for r in p.runs:
                    r.font.name = "Segoe UI"
                    r.font.size = Pt(8.8)
    p_sp = doc.add_paragraph()
    p_sp.paragraph_format.space_after = Pt(4)


def build_docx():
    doc = Document(TEMPLATE_PATH)
    figs = FigureCounter()

    # 1. Kapak ve Önsöz metinlerini güncelle (Fırat Üniversitesi logosu ve kapak düzeni korunur)
    for p in doc.paragraphs:
        replace_text_in_paragraph(p, "E-Sağlık Danışmanı", "Treadix – Lastik Satış, Stok ve Cari Hesap Yönetim Sistemi")
        replace_text_in_paragraph(p, "195541099 Ahmet ARSLAN", "250541107 Cihan AKALIN")
        replace_text_in_paragraph(p, "Ahmet ARSLAN", "Cihan AKALIN")

    # Şablondaki taslak yönerge tablosunu kaldır
    for tbl in list(doc.tables):
        tbl._element.getparent().remove(tbl._element)

    # Şablonda 3. sayfayı boş bırakan fazla boş paragrafları ve ekstra bölüm sonunu (P[39], P[40]) temizle
    while len(doc.paragraphs) > 39:
        el = doc.paragraphs[-1]._element
        el.getparent().remove(el)

    # ── İÇİNDEKİLER (Sayfa 3 — Boş sayfa yerine düzenli içindekiler) ──────
    add_h1(doc, "İÇİNDEKİLER", page_break=False)
    add_body(doc, "Bu rapor, Fırat Üniversitesi Teknoloji Fakültesi Yazılım Mühendisliği Bölümü YMH219 Nesne Tabanlı Programlama dersi kapsamında geliştirilen Treadix masaüstü uygulamasının analiz, tasarım, uygulama, test ve teslim dokümantasyonunu içermektedir.")
    add_table(doc, ["Bölüm", "Başlık"], [
        ["Önsöz", "ÖNSÖZ VE TEŞEKKÜR"],
        ["1", "GİRİŞ (Tanıtım, Amaç, Kapsam ve Kullanılan Teknolojiler)"],
        ["2", "PROJE PLANI (Kullanıcılar, Gantt, İşlevsel/İşlevsel Olmayan İhtiyaçlar, 5 UML Diyagramı)"],
        ["3", "PROJE GERÇEKLEŞTİRİLMESİ (Tüm Formlar, OOP Yapısı, AI Asistan, ER Diyagramları, PDF/Excel Çıktılar)"],
        ["4", "PROJEDE ÖNGÖRÜLEN EKSİKLİKLER (Kalan Ortam Bağımlılıkları ve Eklenebilecek Modüller)"],
        ["5", "PROJE TESLİM VE KURULUM (Inno Setup Kurulum, İlk Açılış, Giriş ve Kaldırma Adımları)"],
        ["6", "SONUÇ"],
        ["7", "KAYNAKLAR"]
    ])

    # ── 1. GİRİŞ ──────────────────────────────────────────────────────────
    add_h1(doc, "1. GİRİŞ", page_break=True)

    add_h2(doc, "1.1. Projenin Tanıtılması")
    add_body(doc,
        "Treadix, lastik satışı ve çoklu depo takibi yapan işletmeler için C# programlama dili ve .NET 10 LTS platformu "
        "kullanılarak geliştirilmiş bir masaüstü kurumsal kaynak planlama (ERP) uygulamasıdır. Genel amaçlı stok takip "
        "programlarından farklı olarak lastik sektörüne özgü teknik bilgileri (taban genişliği, yanak oranı, jant çapı, "
        "yük ve hız endeksi, DOT üretim haftası/yılı, RunFlat ve XL özellikleri) doğrudan veri modelinde ve doğrulama "
        "katmanında işler.")

    add_h2(doc, "1.2. Projenin Amacı")
    add_body(doc,
        "Lastik bayilerinde ve toptancılarda stokların Excel dosyaları veya defter üzerinden takip edilmesi; hatalı ebat "
        "girişlerine, negatif stoklara, satış iptalinde müşteri cari bakiyesinin güncellenmemesine ve depolar arası miktar "
        "uyuşmazlıklarına yol açmaktadır. Treadix'in amacı; alış, satış, depo transferi, fiziksel sayım ve cari hesap "
        "işlemlerini tek bir atomik veritabanı işlem (transaction) yapısı altında toplayarak veri tutarlılığını korumaktır.")

    add_h2(doc, "1.3. Projenin Kapsamı")
    add_body(doc,
        "Proje; 120 ürünlü zengin akademik demo verisiyle çalışan ürün kataloğu, akıllı ebat/DOT ayrıştırma, çoklu barkod, "
        "depo bazlı stok takibi, depolar arası transfer, fiziksel stok sayımı, çok kalemli satış ve alış belgeleri, müşteri "
        "ve tedarikçi cari hesap takibi, canlı kontrol paneli (Dashboard), PDF ve Excel raporlama, görsel barkod etiketi "
        "önizlemesi ile ZPL II / EPL / ESC-POS komut üretimi, rol tabanlı yetkilendirme (RBAC), AES-256-GCM şifreli yedekleme "
        "ve yerel Ollama (qwen3.5:4b) tabanlı salt okunur Treadix AI Asistan modüllerini kapsamaktadır.")

    add_h2(doc, "1.4. Kullanılan Teknolojiler")
    add_table(doc, ["Katman / Alan", "Teknoloji / Kütüphane", "Kullanım Amacı"], [
        ["Programlama Dili ve Platform", "C# / .NET 10 LTS", "Güçlü tip sistemi, decimal finans hesabı, async/await ve yüksek performans"],
        ["Masaüstü Arayüz", "DevExpress WinForms 26.2.3", "FluentDesignForm, AccordionControl, GridControl, ChartControl, WXI / WXI Darkness"],
        ["Veritabanı ve ORM", "PostgreSQL 16 (Npgsql) & SQLite + EF Core 10", "23 tabloluk ilişkisel şema, ACID transaction, çevrimdışı akademik demo modu"],
        ["Doğrulama ve Loglama", "FluentValidation 12 & Serilog 4", "Kural tabanlı form doğrulama ve günlük dosya bazlı hata/işlem kayıtları"],
        ["Raporlama ve Aktarım", "PDFsharp + MigraDoc 6.2, ClosedXML, CsvHelper", "Logolu/sayfa numaralı Türkçe PDF belgeleri, Excel toplu içe/dışa aktarım"],
        ["Donanım ve Güvenlik", "ZXing.Net, Win32RawPrinter, PBKDF2, AES-256-GCM", "Görsel barkod etiketi, ZPL II termal etiket, parola özetleme ve .treadixbak yedek"],
        ["Yerel Yapay Zekâ", "Ollama (qwen3.5:4b, localhost:11434)", "İnternet gerektirmeyen, salt okunur ve yetki kontrollü Türkçe AI Asistan"],
        ["Otomatik Test ve Kurulum", "xUnit 2.9.3 & Inno Setup 6", "75 otomatik test (68 PASS, 0 FAIL, 7 SKIPPED) ve gerçek Windows kurulum (.exe)"]
    ])

    # ── 2. PROJE PLANI ────────────────────────────────────────────────────
    add_h1(doc, "2. PROJE PLANI")

    add_h2(doc, "2.1. Sistemin Kullanıcıları")
    add_bullet(doc, "Yönetici (Admin): ", "Tüm modüllere tam erişim (Admin.*); kullanıcı oluşturma, rol/izin matrisi yönetimi, şifre sıfırlama, denetim günlüğü inceleme ve şifreli yedekleme işlemlerini yürütür.")
    add_bullet(doc, "Müdür (Manager): ", "Ürün kataloğu, stok giriş/çıkışı, depolar arası transfer, fiziksel sayım, satın alma ve raporlama işlemlerini yönetir.")
    add_bullet(doc, "Kullanıcı (User): ", "Günlük barkodlu satış oluşturma, stok sorgulama ve yetkisi dahilinde Treadix AI Asistan üzerinden bilgi sorgulama yapar.")

    add_h2(doc, "2.2. Gantt İş Akış Diyagramı")
    add_body(doc,
        "Aşağıdaki Gantt diyagramı, Git depo geçmişi (Cihanak1/Treadix-Desktop) ve akademik takvim esas alınarak "
        "gerçekleşen geliştirme aşamaları ile 30 Aralık 2026 sunum tarihine kadar planlanan son kontrol sürecini göstermektedir.")
    add_figure(doc, os.path.join(DIAGRAMS_DIR, "07_Gantt_Is_Akis_Diyagrami.png"),
               figs.next_label(2, "Treadix Gantt İş Akış Diyagramı (Gerçekleşen ve Planlanan Aşamalar)"))

    add_h2(doc, "2.3. İşlevsel İhtiyaçlar")
    add_bullet(doc, "Ürün ve Lastik Ebat Yönetimi: ", "Serbest metin ebat ayrıştırma (205/55R16 91V), DOT doğrulama (1226), çoklu barkod, alış/toptan/satış fiyatı ve Excel toplu aktarım.")
    add_bullet(doc, "Stok ve Depo Yönetimi: ", "4 depo bazlı stok takibi, kritik stok uyarıları, depolar arası transfer, fiziksel sayım ve tek hareket defteri.")
    add_bullet(doc, "Satış, Alış ve Cari Hesap: ", "Barkodla kalem ekleme, decimal KDV/iskonto hesabı, atomik stok ve cari bakiye güncelleme, iptal geri alımı, tahsilat ve ödeme.")
    add_bullet(doc, "Kontrol Paneli ve Raporlama: ", "Canlı KPI göstergeleri, 7 günlük satış/alış grafiği, depo stok dağılımı, logolu PDF fatura/stok raporu ve Excel dışa aktarım.")
    add_bullet(doc, "Güvenlik ve Yerel AI Asistan: ", "PBKDF2 parola saklama, RBAC yetki kontrolü, son aktif yönetici koruması, AES-256-GCM yedekleme ve salt okunur Ollama AI sohbet asistanı.")

    add_h2(doc, "2.4. İşlevsel Olmayan İhtiyaçlar")
    add_bullet(doc, "Performans: ", "10.000+ ürün içeren katalogda sayfalanmış arama 250 ms altında çalışır (ölçülen: sayfalama 149 ms, ebat arama 58 ms, barkod arama 66 ms).")
    add_bullet(doc, "Veri Bütünlüğü ve Güvenlik: ", "Parasal hesaplamalarda yalnızca decimal kullanılır; tüm veritabanı sorguları EF Core LINQ ile parametrelidir; negatif stok transaction içinde engellenir.")
    add_bullet(doc, "Çevrimdışı Çalışabilirlik ve Arayüz: ", "Uygulama ve yerel Ollama modeli internet bağlantısı olmadan çalışır; WXI / WXI Darkness açık/koyu tema ve 1366x768 – 1920x1080 çözünürlükleri desteklenir.")

    add_h2(doc, "2.5. UML Diyagramları")
    add_body(doc, "Projenin gerçek kaynak kodundan ve servis etkileşimlerinden üretilen beş zorunlu UML diyagramı ile katmanlı sistem mimarisi aşağıda sunulmuştur.")
    add_figure(doc, os.path.join(DIAGRAMS_DIR, "01_UML_Class_Diagram.png"), figs.next_label(2, "UML Sınıf Diyagramı (Class Diagram)"))
    add_figure(doc, os.path.join(DIAGRAMS_DIR, "02_UML_UseCase_Diagram.png"), figs.next_label(2, "UML Kullanım Durumu Diyagramı (Use Case Diagram)"))
    add_figure(doc, os.path.join(DIAGRAMS_DIR, "03_UML_Activity_Diagram.png"), figs.next_label(2, "UML Aktivite Diyagramı (Satış Onayı ve Atomik Rollback)"))
    add_figure(doc, os.path.join(DIAGRAMS_DIR, "04_UML_Sequence_Diagram.png"), figs.next_label(2, "UML Sıralama Diyagramı (Sequence Diagram)"))
    add_figure(doc, os.path.join(DIAGRAMS_DIR, "05_UML_Communication_Diagram.png"), figs.next_label(2, "UML Etkileşim / İletişim Diyagramı (Treadix AI Asistan)"))
    add_figure(doc, os.path.join(DIAGRAMS_DIR, "08_Sistem_Mimarisi.png"), figs.next_label(2, "Katmanlı Sistem Mimarisi"))

    # ── 3. PROJE GERÇEKLEŞTİRİLMESİ ──────────────────────────────────────
    add_h1(doc, "3. PROJE GERÇEKLEŞTİRİLMESİ")

    add_h2(doc, "3.1. Modüllerin, Tüm Formların ve Diyalogların Tasarımı")
    add_body(doc,
        "Treadix.Desktop.DevExpress arayüz katmanı, iş mantığından ayrı olarak FluentDesignForm, AccordionControl "
        "ve NavigationFrame mimarisi üzerinde 13 modül ekranı, 1 giriş formu (LoginForm) ve işlem düzenleme diyalogları "
        "olarak geliştirilmiştir. Tüm modül ekranları soyut BaseModuleControl sınıfından türetilerek ortak tema, DI kapsamı "
        "(IServiceScopeFactory), güvenli asenkron yürütme ve kısayol yönetimini kalıtım ve çok biçimlilik yoluyla devralır.")

    add_table(doc, ["Ekran / Form", "DevExpress Bileşenleri", "Bağlı Servisler ve Temel İşlevler"], [
        ["LoginForm", "XtraForm, TextEdit, SimpleButton", "AuthAndRbacService — PBKDF2 parola doğrulama, şifre göster/gizle ve oturum başlatma"],
        ["MainShellForm", "FluentDesignForm, AccordionControl, NavigationFrame, AlertControl", "Sol navigasyon, global arama (Ctrl+K), WXI/Darkness tema geçişi, canlı durum çubuğu"],
        ["DashboardView", "ChartControl, GridControl, XtraTabControl", "DashboardService — 6 KPI kartı, 7 günlük satış/alış grafiği, depo dağılımı, kritik stoklar"],
        ["ProductCatalogView & ProductEditorForm", "GridControl, LayoutControl, LookUpEdit, SpinEdit, DXErrorProvider", "ProductCatalogService, TireSizeParser, DotCodeParser, ClosedXML Excel içe/dışa aktarım"],
        ["StockManagementView", "GridControl (tema uyumlu durum renkleri), XtraTabControl", "IStockEngine, StockMovementReportService, PdfDocumentGenerator"],
        ["WarehouseAndTransferView & InventoryCountView", "GridControl, LookUpEdit, XtraTabControl", "Depo CRUD, transfer onay/iptal geri alımı ve fiziksel sayım fark işleme"],
        ["SalesDocumentView & SalesEditorForm", "GridControl, LookUpEdit, SpinEdit", "Barkodla satış kalemi ekleme, stok kontrolü, atomik onay/iptal, PDF fatura"],
        ["PurchaseDocumentView & PurchaseEditorForm", "GridControl, LookUpEdit, SpinEdit", "Tedarikçi alış belgesi, maliyet hesabı, stok girişi ve iptal geri alımı"],
        ["FinancialLedgerView", "GridControl, DateEdit, XtraTabControl", "FinancialLedgerService — Müşteri tahsilat, tedarikçi ödeme, brüt kâr/marj, PDF/Excel ekstre"],
        ["MasterDataView (6 Modül)", "XtraTabControl, GridControl, LayoutControl", "MasterDataService — Marka, Mevsim, Desen, Depo, Tedarikçi, Müşteri CRUD"],
        ["HardwareAndLabelView", "PictureEdit, LookUpEdit, ComboBoxEdit, MemoEdit", "ZXing.Net görsel barkod etiketi önizlemesi, ZPL II/EPL/ESC-POS üretimi ve Win32RawPrinter"],
        ["AdminCenterView", "XtraTabControl, CheckedListBoxControl, GridControl", "AuthAndRbacService (son admin korumalı), AuditLog, BackupArchiveService (.treadixbak)"],
        ["SettingsView", "LayoutControl, ComboBoxEdit, CheckEdit", "UserPreferencesStore — Tema, DB, yazıcı, barkod, Ollama AI ayarları ve Hakkında"],
        ["AiAssistantView", "SplitContainerControl, FlowLayoutPanel, MemoEdit, ComboBoxEdit", "IAiAssistantService (Ollama streaming), Markdown kart arayüzü, ChatHistoryRepository"]
    ])

    add_body(doc,
        "Aşağıda, güncel 120 ürünlü akademik demo veritabanı (treadix_academic_demo_v2.db) ile çalıştırılan nihai R09 "
        "uygulamasından alınan tüm ana ekranların ve düzenleme diyaloglarının gerçek ekran görüntüleri ile kısa işlev "
        "açıklamaları yer almaktadır:")

    r09_figures = [
        ("01_login_light.png", "Giriş Ekranı (LoginForm — WXI Açık Tema)",
         "Kullanıcı adı ve parola doğrulaması PBKDF2-HMAC-SHA256 ile yapılır; şifre göster/gizle özelliği ve demo modu bilgisi bulunur.", 4.1),
        ("02_dashboard_light.png", "Kontrol Paneli (DashboardView — WXI Açık Tema)",
         "Toplam ürün, güncel stok, kritik stok, günlük/aylık satış, brüt kâr KPI kartları ile 7 günlük satış/alış trendi ve depo stok dağılımı canlı hesaplanır.", 5.9),
        ("02_dashboard_dark.png", "Kontrol Paneli — Koyu Tema (WXI Darkness)",
         "WXI Darkness teması tüm kart, grafik, tablo ve sol navigasyon alanlarına tutarlı renk kontrastıyla uygulanır.", 5.9),
        ("03_products_light.png", "Ürün Kataloğu (ProductCatalogView — 120 Ürün)",
         "SKU, marka, desen, lastik ebadı, DOT ve fiyat sütunlarıyla hızlı arama, gelişmiş filtreleme, Excel aktarım ve seçili ürünün depo stok dağılımı sunulur.", 5.9),
        ("16_dialog_product_new_light.png", "Yeni Ürün Ekleme Diyaloğu (ProductEditorForm)",
         "Serbest metin lastik ebadı (örn. 205/55R16 91V) ve DOT kodu otomatik ayrıştırılır; geçersiz girişlerde DXErrorProvider uyarı verir.", 4.8),
        ("17_dialog_product_edit_light.png", "Ürün Düzenleme Diyaloğu (ProductEditorForm — Dolu Veri)",
         "Mevcut bir ürünün teknik ebat bilgileri, alış/satış fiyatları, minimum stok seviyesi ve çoklu barkod listesi tek formdan güncellenir.", 4.8),
        ("04_stock_light.png", "Stok Yönetimi ve Hareket Defteri (StockManagementView)",
         "Depo bazlı mevcut stoklar, kritik seviyedeki ürünler (tema uyumlu durum vurgusuyla) ve tüm stok giriş/çıkış hareket geçmişi görüntülenir.", 5.9),
        ("05_warehouses_light.png", "Depo ve Transfer Yönetimi (WarehouseAndTransferView)",
         "4 deponun stok durumu izlenir; depolar arası transfer belgeleri onaylandığında veya iptal edildiğinde stoklar atomik olarak güncellenir.", 5.9),
        ("06_inventory_light.png", "Fiziksel Stok Sayımı (InventoryCountView)",
         "Seçilen depo için sistem stoğu ile sayılan miktar karşılaştırılır; onaylandığında farklar otomatik düzeltme hareketi olarak işlenir.", 5.9),
        ("07_sales_light.png", "Satış İşlemleri (SalesDocumentView)",
         "Bugünkü satış, bekleyen/onaylı belge sayıları, Türkçe durum etiketleri (Onaylandı/Bekliyor/İptal Edildi), belge kalemleri ve PDF fatura çıktısı yönetilir.", 5.9),
        ("18_dialog_sales_3items_light.png", "Yeni Satış Belgesi Diyaloğu (SalesEditorForm — 3 Ürün Kalemi)",
         "Barkod okutarak veya listeden seçimle çok kalemli satış hazırlanır; KDV, iskonto ve genel toplam decimal hassasiyetiyle anlık hesaplanır.", 5.4),
        ("08_purchases_light.png", "Alış İşlemleri (PurchaseDocumentView)",
         "Tedarikçilerden yapılan lastik alımları, maliyet toplamları, onay/iptal durumları ve belge detay kalemleri tek ekranda takip edilir.", 5.9),
        ("19_dialog_purchase_3items_light.png", "Yeni Alış Belgesi Diyaloğu (PurchaseEditorForm — 3 Ürün Kalemi)",
         "Tedarikçi ve hedef depo seçilerek çok kalemli mal kabulü yapılır; belge onaylandığında depo stokları ve tedarikçi bakiyesi birlikte güncellenir.", 5.4),
        ("09_finance_light.png", "Cari Hesap ve Finans (FinancialLedgerView)",
         "Müşteri alacakları, tedarikçi borçları, tahsilat/ödeme kayıtları, cari hareket ekstresi ve dönemlik brüt kâr/maliyet özeti sunulur.", 5.9),
        ("10_masterdata_light.png", "Ana Veriler Yönetimi (MasterDataView)",
         "Marka, mevsim, desen, depo, tedarikçi ve müşteri tanımları 6 sekmeli tek bir yönetim ekranından eklenir ve düzenlenir.", 5.9),
        ("11_ai_light.png", "Treadix AI Asistan — Açık Tema (AiAssistantView)",
         "Yerel Ollama (qwen3.5:4b) ile sohbet kartları, biçimlendirilmiş yanıtlar, hızlı soru önerileri, sohbet geçmişi ve bağlantı durumu tek ekranda sunulur.", 5.9),
        ("11_ai_dark.png", "Treadix AI Asistan — Koyu Tema (WXI Darkness)",
         "Koyu temada da kullanıcı ve asistan mesaj kartları ile doğrulanmış veri/yorum ayrımı yüksek okunabilirlikle görüntülenir.", 5.9),
        ("12_hardware_light.png", "Barkod ve Termal Etiket Tasarımı (HardwareAndLabelView)",
         "ZXing.Net ile gerçek görsel barkod etiketi önizlemesi üretilir; Gelişmiş sekmesinde ZPL II, EPL ve ESC-POS ham yazıcı komutları görüntülenir.", 5.9),
        ("13_admin_light.png", "Kullanıcı, Rol, Denetim ve Yedekleme Merkezi (AdminCenterView)",
         "Türkçe rol etiketleri (Yönetici/Müdür/Kullanıcı), izin matrisi, son aktif yönetici koruması, denetim günlüğü ve AES-256-GCM şifreli yedekleme yönetilir.", 5.9),
        ("14_settings_light.png", "Sistem Ayarları ve Hakkında (SettingsView)",
         "Açık/koyu tema seçimi, SQLite/PostgreSQL veritabanı bağlantısı, yazıcı, barkod ve Ollama model ayarları kalıcı olarak saklanır.", 5.9),
    ]
    for fname, title, desc, w in r09_figures:
        fpath = os.path.join(R09_SHOTS_DIR, fname)
        if os.path.exists(fpath):
            add_figure(doc, fpath, figs.next_label(3, title), description=desc, width_in=w)

    add_h2(doc, "3.1.1. Nesne Tabanlı Programlama (YMH219) Kavramlarının Projede Kullanımı")
    add_table(doc, ["OOP Kavramı", "Gerçek Dosya ve Sınıf", "Kullanım Amacı ve Teknik Not"], [
        ["Abstraction & Inheritance", "Views/BaseModuleControl.cs", "Tüm 13 modül ekranının türediği soyut temel sınıf; ortak yaşam döngüsü, tema ve hata yönetimi"],
        ["Polymorphism", "ProductCatalogView.RefreshDataAsync(), SalesDocumentView.OnNewRequested()", "MainShellForm'un aktif modülü somut tipini bilmeden BaseModuleControl üzerinden yenilemesi"],
        ["Interface", "IStockEngine, IAiAssistantService, ITreadixDataContextProvider, IPasswordHasher", "Bağımlılıkları soyutlayarak birim testlerde sahte/stub nesne kullanımı ve modülerlik sağlama"],
        ["Encapsulation", "Product, Customer, AppSessionContext, UserPreferencesStore", "Alan doğrulama, özel (private) durum koruması ve yalnızca kontrollü metotlarla güncelleme"],
        ["Record & DTO", "DashboardSummary, ProductCatalogItemDto, AiAssistantSettings", "Değer eşitliği ve init-only özellikler (sığ değişmezlik — referans tipi alanlarda dikkat gerekir)"],
        ["Generic & Collections", "PagedResult<T>, IReadOnlyList<T>, Dictionary<string, ...>, HashSet<string>", "Tip güvenli sayfalama; IReadOnlyList çağıran tarafa yalnızca okuma arayüzü sunar"],
        ["Event & Delegate", "DevExpressThemeManager.ThemeChanged, MainShellForm.LogoutRequested, IMessenger", "Tema değişimi, oturum kapatma ve 19 domain olayının gevşek bağlı (decoupled) bildirimi"],
        ["Exception Handling", "BaseModuleControl.RunSafeAsync, StockEngine (InvalidOperationException)", "Beklenen iş, doğrulama ve ağ hatalarını yakalayıp kullanıcıya kontrollü iletme (kritik süreç hataları hariç)"],
        ["Async / Await & Streaming", "OllamaAiAssistantService.StreamReplyAsync (IAsyncEnumerable<string>)", "Veritabanı ve ağ I/O beklemelerinde arayüz iş parçacığını serbest bırakma ve iptal (CancellationToken) desteği"],
        ["Dependency Injection", "Program.cs (IServiceCollection, IServiceScopeFactory)", "Servis ömürlerinin (Singleton/Scoped/Transient) merkezi konteynerden yönetilmesi"]
    ])

    add_h2(doc, "3.1.2. Treadix AI Asistan Mimarisi, Doğruluk Testi ve Veri Güvenliği")
    add_body(doc,
        "Treadix AI Asistan, arayüzden tamamen bağımsız Treadix.AI sınıf kütüphanesi olarak tasarlanmıştır. Yerel makinede "
        "çalışan Ollama servisi (http://localhost:11434) ve qwen3.5:4b modeli üzerinden ücretli bulut API bağımlılığı olmadan "
        "streaming yanıt üretir. Veri güvenliği katmanlı savunma (defense-in-depth) yaklaşımıyla tasarlanmıştır: "
        "(1) Mimari olarak LLM tarafından üretilen hiçbir SQL sorgusu çalıştırılmaz ve veritabanına yazma yetkisi yoktur; "
        "(2) Kullanıcının rol ve yetkileri (Stock.*, Sales.*) yapay zekâ veri erişiminde de uygulanır; "
        "(3) Parola özetleri, tuz değerleri ve bağlantı dizeleri modele gönderilmez; "
        "(4) Bilinen prompt injection ve yazma girişimleri anahtar kelime filtresiyle erken reddedilir; "
        "(5) Finansal hesaplamalar modele değil deterministik FinancialLedgerService ve DashboardService servislerine yaptırılır. "
        "Ollama kapalı olduğunda Treadix'in diğer tüm modülleri normal şekilde çalışmaya devam eder.")
    add_body(doc,
        "120 ürünlü akademik demo veritabanı üzerinde gerçek yerel qwen3.5:4b modeliyle yürütülen 15 soruluk doğruluk "
        "testinde (kritik stok, günlük/aylık satış, takvim ayı kârı, müşteri borçları, depo dağılımı, ebat sorguları, "
        "olmayan ebat halüsinasyon testi, aylık alış ve kullanım yardımı); R09 ölçümünde 15/15 (%100,0) veri doğruluğu "
        "ve 3,02 sn ortalama yanıt süresi (en hızlı 1,27 sn, en yavaş 8,72 sn) kaydedilmiştir. Denetimde 12. sorunun yorum "
        "kısmında bağlamda yer almayan bir önceki ay karşılaştırması tespit edilmiş; sistem yönergesi güçlendirilerek yapılan "
        "R10 doğrulamasında 15/15 veri ve yorum doğruluğu ile 2,85 sn ortalama yanıt süresi (min 1,34 sn / maks 9,94 sn) "
        "elde edilmiştir. Tüm ham yanıtlar ve servis karşılaştırmaları docs/CHATBOT_ACCURACY_REPORT.md dosyasında saklanmıştır.")

    add_h2(doc, "3.2. Veritabanı Tasarımı (ER Diyagramı)")
    add_body(doc,
        "Treadix veritabanı 23 ilişkisel tablodan oluşmaktadır. Tüm tablolar Entity Framework Core 10 Fluent API ile "
        "TreadixDbContext içinde tanımlanmıştır; hem PostgreSQL 16 (NUMERIC(15,4), TIMESTAMPTZ, UNIQUE ve FOREIGN KEY RESTRICT) "
        "hem de çevrimdışı akademik demo için SQLite üzerinde aynı şema ile çalışır.")
    add_figure(doc, os.path.join(DIAGRAMS_DIR, "06_ER_Genel_Mimari.png"),
               figs.next_label(3, "Genel Veritabanı ER Mimarisi (23 Tablo)"))
    add_figure(doc, os.path.join(DIAGRAMS_DIR, "06b_ER_Stok_ve_Operasyonlar.png"),
               figs.next_label(3, "Ürün, Stok, Satış ve Hareket Defteri Ayrıntılı ER Diyagramı"))

    add_h2(doc, "3.3. Çıktılar ve Raporlar")
    add_body(doc,
        "Uygulama; PDFsharp + MigraDoc 6.2 kullanarak Treadix amblemi, Türkçe karakter destekli Segoe UI yazı tipi, belge "
        "tarihi, tablo başlıkları, finansal ara toplam/iskonto/KDV/genel toplam alanları ve 'Sayfa X / Y' alt bilgisi içeren "
        "ticari fatura ve depo stok PDF raporları üretir. Ayrıca ClosedXML ile .xlsx Excel ürün kataloğu ve cari hesap ekstresi "
        "dışa/içe aktarımı, CsvHelper ile UTF-8 BOM destekli CSV aktarımı desteklenir.")
    add_figure(doc, os.path.join(OUT_DIR, "sample_invoice_preview.png"),
               figs.next_label(3, "Treadix PDFsharp + MigraDoc Gerçek Satış Faturası PDF Çıktı Örneği"), width_in=5.1)

    # ── 4. PROJEDE ÖNGÖRÜLEN EKSİKLİKLER ─────────────────────────────────
    add_h1(doc, "4. PROJEDE ÖNGÖRÜLEN EKSİKLİKLER")

    add_h2(doc, "4.1. Planlanan Ancak Ortam Bağımlı Kalan Noktalar")
    add_bullet(doc, "Fiziksel Donanım Testleri: ", "Görsel barkod önizlemesi, ZPL II / EPL / ESC-POS etiket komut üretimi ve Win32 ham yazıcı arayüzü kodlanıp birim testleriyle doğrulanmıştır; ancak fiziksel termal barkod yazıcı ve USB barkod okuyucu cihazı üzerinde gerçek baskı/okuma testi fiziksel donanım erişimine bağlıdır.")
    add_bullet(doc, "DevExpress Dağıtım Lisansı: ", "Proje, yerel kurulu DevExpress 26.2.3 değerlendirme sürümü ile derlenmektedir; ticari dağıtım için geçerli bir DevExpress lisansı gerekmektedir (akademik sunum geliştiricinin kendi bilgisayarında yapılmaktadır).")
    add_bullet(doc, "Docker / PostgreSQL 16 Ortamı: ", "7 adet PostgreSQL 16 gerçek entegrasyon testi Docker Desktop açıkken 7/7 PASS olarak doğrulanmış; son test koşumunda Docker motoru kapalı olduğu için bu 7 test dürüst biçimde SKIPPED olarak raporlanmıştır.")

    add_h2(doc, "4.2. Projeye Eklenebilecek Modüller")
    add_bullet(doc, "E-Fatura / E-Arşiv Entegrasyonu: ", "GİB veya özel entegratör API'leri üzerinden doğrudan e-belge gönderimi.")
    add_bullet(doc, "Lastik Otel (Mevsimlik Emanet) Takibi: ", "Müşterilerin yazlık/kışlık lastiklerinin raf ve plaka bazlı emanet takibi.")
    add_bullet(doc, "Mobil El Terminali Uygulaması: ", "Depo içi hızlı barkod sayımı ve sevkiyat doğrulaması için yardımcı mobil uygulama.")

    # ── 5. PROJE TESLİM VE KURULUM ───────────────────────────────────────
    add_h1(doc, "5. PROJE TESLİM VE KURULUM")
    add_body(doc,
        "Proje; Release uygulama çıktıları, Inno Setup 6 ile derlenmiş gerçek Windows kurulum dosyası (TreadixSetup-1.0.0.exe), "
        "taşınabilir (portable) uygulama klasörü, kaynak kodlar, UML/ER diyagramları, test ve chatbot doğruluk raporları, "
        "kullanım kılavuzu ve sunum rehberi ile birlikte 'Treadix-Teslim' klasöründe ve SHA-256 doğrulamalı ZIP arşivinde "
        "teslim edilmektedir.")

    add_h2(doc, "5.1. Kurulum, İlk Açılış, Giriş ve Kaldırma Adımları")
    add_bullet(doc, "Adım 1 — Gerçek Windows Kurulumu (TreadixSetup-1.0.0.exe): ", "02_Kurulum\\TreadixSetup-1.0.0.exe çalıştırılır. Türkçe Inno Setup sihirbazı yönetici izni gerektirmeden uygulamayı %LOCALAPPDATA%\\TreadixApp dizinine kurar ve Başlat Menüsü / Masaüstü kısayollarını oluşturur. (.NET 10 Desktop Runtime x64 önkoşuldur.)")
    add_bullet(doc, "Adım 2 — İlk Açılış ve Giriş (LoginForm): ", "Kısayoldan Treadix ERP başlatıldığında DevExpress bilgi penceresinin ardından giriş ekranı açılır. Akademik demo hesabı (admin / admin) ile oturum açıldığında %LOCALAPPDATA%\\Treadix\\data\\treadix_academic_demo_v2.db veritabanı otomatik hazırlanır (120 lastik ürünü, 12 marka, 4 depo, 30 müşteri, 15 tedarikçi, 260 satış, 85 alış, 32 transfer ve 16 fiziksel sayım).")
    add_bullet(doc, "Adım 3 — Ana Ekran ve Yerel AI Asistan (Opsiyonel): ", "Giriş sonrasında Kontrol Paneli (DashboardView) tüm gerçek metriklerle açılır. Yerel Ollama servisi çalışıyor ve qwen3.5:4b modeli yüklü ise 'Treadix AI Asistan' modülü internet bağlantısı olmadan Türkçe yanıt üretir.")
    add_bullet(doc, "Adım 4 — Temiz Kaldırma (Uninstall): ", "Windows Ayarlar -> Uygulamalar -> 'Treadix ERP 1.0.0' -> Kaldır seçeneği veya kurulum dizinindeki unins000.exe çalıştırılarak uygulama ve kısayollar sistemden temizlenir (sessiz kurulum ve kaldırma izole test dizininde doğrulanmıştır).")

    setup_shot = os.path.join(R09_SHOTS_DIR, "20_inno_setup_wizard.png")
    if os.path.exists(setup_shot):
        add_figure(doc, setup_shot,
                   figs.next_label(5, "TreadixSetup-1.0.0.exe Türkçe Kurulum Sihirbazı (Inno Setup 6)"),
                   description="Gerçek Windows kurulum yürütülebilir dosyası, hedef dizin seçimi ve kısayol oluşturma adımlarını Türkçe sihirbaz ile sunar.", width_in=4.6)

    add_figure(doc, os.path.join(R09_SHOTS_DIR, "01_login_light.png"),
               figs.next_label(5, "Kurulum Sonrası İlk Açılış — Giriş Ekranı (admin / admin)"),
               description="İlk açılışta kimlik doğrulaması yapılır ve 120 ürünlü akademik demo veritabanı otomatik oluşturulur.", width_in=4.0)
    add_figure(doc, os.path.join(R09_SHOTS_DIR, "15_dashboard_1920x1080_light.png"),
               figs.next_label(5, "Giriş Sonrası Ana Uygulama Ekranı (1920x1080 Çözünürlük)"),
               description="Oturum açıldığında tüm modüller sol menüden erişilebilir hale gelir ve kontrol paneli canlı verilerle yüklenir.", width_in=5.9)

    # ── 6. SONUÇ ──────────────────────────────────────────────────────────
    add_h1(doc, "6. SONUÇ")
    add_body(doc,
        "Treadix projesi kapsamında, gerçek bir lastik satışı ve çoklu depo işletmesinin ihtiyaç duyduğu stok, alış, satış, "
        "transfer, fiziksel sayım, cari hesap, raporlama, güvenlik ve yerel yapay zekâ destekli sorgulama süreçleri katmanlı "
        "bir C# / .NET 10 mimarisiyle hayata geçirilmiştir. Otomatik test paketindeki toplam 75 xUnit testinden 68'i sıfır "
        "hatayla geçmiş (0 FAIL), Docker Desktop kapalıyken çalışmayan 7 PostgreSQL 16 entegrasyon testi ise dürüst biçimde "
        "atlanan (7 SKIPPED) olarak raporlanmıştır.")
    add_body(doc,
        "Bu çalışma boyunca nesne tabanlı programlama ilkelerinin (soyutlama, kalıtım, çok biçimlilik, kapsülleme, arayüzler "
        "ve bağımlılık enjeksiyonu) gerçek bir masaüstü ERP uygulamasında kodun anlaşılabilirliğini, bakım kolaylığını ve "
        "test edilebilirliğini nasıl doğrudan artırdığı uygulamalı olarak deneyimlenmiştir.")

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
        "Inno Setup 6 Kurulum Oluşturucu Resmi Sitesi: https://jrsoftware.org/isinfo.php",
        "xUnit.net Test Çerçevesi Dokümantasyonu: https://xunit.net/",
        "Treadix Proje Deposu (Cihan Akalın): https://github.com/Cihanak1/Treadix-Desktop",
        "Not: Geliştirme, test otomasyonu, diyagram üretimi ve dokümantasyon düzenleme süreçlerinde yapay zekâ tabanlı kodlama asistanı desteğinden yararlanılmış; tüm mimari kararlar, kod derlemeleri, kurulum ve test doğrulamaları yerel geliştirme ortamında bizzat kontrol edilmiştir."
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
