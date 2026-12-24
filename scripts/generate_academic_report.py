import os
from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn

TEMPLATE_PATH = r"C:\Users\cihan\Downloads\NTP-Rapor Dosyası.docx"
DIAGRAMS_DIR = r"C:\Users\cihan\Desktop\Treadix-CSharp\docs\diagrams"
R11_SHOTS_DIR = r"C:\Users\cihan\Desktop\Treadix-CSharp\docs\screenshots_R11"
R09_SHOTS_DIR = r"C:\Users\cihan\Desktop\Treadix-CSharp\docs\screenshots_R09"
OUT_DIR = r"C:\Users\cihan\Desktop\Treadix-CSharp\docs\report"
OUT_DOCX = os.path.join(OUT_DIR, "Treadix_Akademik_Proje_Raporu.docx")
OUT_PDF = os.path.join(OUT_DIR, "Treadix_Akademik_Proje_Raporu.pdf")

os.makedirs(OUT_DIR, exist_ok=True)


def resolve_shot(fname: str) -> str:
    p11 = os.path.join(R11_SHOTS_DIR, fname)
    if os.path.exists(p11):
        return p11
    return os.path.join(R09_SHOTS_DIR, fname)


def replace_text_in_paragraph(p, old, new):
    if old in p.text:
        for run in p.runs:
            if old in run.text:
                run.text = run.text.replace(old, new)
        if old in p.text:
            p.text = p.text.replace(old, new)


def add_field(run, field_text: str):
    fld_begin = OxmlElement('w:fldChar')
    fld_begin.set(qn('w:fldCharType'), 'begin')
    instr = OxmlElement('w:instrText')
    instr.set(qn('xml:space'), 'preserve')
    instr.text = f" {field_text} "
    fld_sep = OxmlElement('w:fldChar')
    fld_sep.set(qn('w:fldCharType'), 'separate')
    fld_end = OxmlElement('w:fldChar')
    fld_end.set(qn('w:fldCharType'), 'end')
    run._r.append(fld_begin)
    run._r.append(instr)
    run._r.append(fld_sep)
    run._r.append(fld_end)


def configure_consistent_footers(doc):
    for idx, sec in enumerate(doc.sections):
        # Kapak sayfasında (section 0, ilk sayfa) altbilgi gizli; diğer tüm sayfalarda tutarlı sayfa numarası
        sec.different_first_page_header_footer = (idx == 0)
        sec.footer.is_linked_to_previous = False
        footer = sec.footer
        p = footer.paragraphs[0] if footer.paragraphs else footer.add_paragraph()
        p.text = ""
        p.alignment = WD_ALIGN_PARAGRAPH.RIGHT
        r1 = p.add_run("Treadix — YMH219 Nesne Tabanlı Programlama Proje Raporu   |   Sayfa ")
        r1.font.name = "Segoe UI"
        r1.font.size = Pt(8.2)
        r1.font.color.rgb = RGBColor(100, 116, 139)

        r_page = p.add_run()
        r_page.font.name = "Segoe UI"
        r_page.font.size = Pt(8.2)
        r_page.font.bold = True
        r_page.font.color.rgb = RGBColor(51, 65, 85)
        add_field(r_page, "PAGE")

        r_sep = p.add_run(" / ")
        r_sep.font.name = "Segoe UI"
        r_sep.font.size = Pt(8.2)
        r_sep.font.color.rgb = RGBColor(100, 116, 139)

        r_total = p.add_run()
        r_total.font.name = "Segoe UI"
        r_total.font.size = Pt(8.2)
        r_total.font.color.rgb = RGBColor(100, 116, 139)
        add_field(r_total, "NUMPAGES")


def add_h1(doc, text, page_break=True):
    if page_break:
        doc.add_page_break()
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(3)
    p.paragraph_format.space_after = Pt(6)
    p.paragraph_format.keep_with_next = True
    r = p.add_run(text)
    r.bold = True
    r.font.name = "Segoe UI"
    r.font.size = Pt(14.5)
    r.font.color.rgb = RGBColor(13, 122, 95)
    return p


def add_h2(doc, text):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(8)
    p.paragraph_format.space_after = Pt(3.5)
    p.paragraph_format.keep_with_next = True
    r = p.add_run(text)
    r.bold = True
    r.font.name = "Segoe UI"
    r.font.size = Pt(11.5)
    r.font.color.rgb = RGBColor(30, 41, 59)
    return p


def add_body(doc, text):
    p = doc.add_paragraph(text)
    p.paragraph_format.space_after = Pt(4.5)
    p.paragraph_format.line_spacing = 1.13
    for r in p.runs:
        r.font.name = "Segoe UI"
        r.font.size = Pt(10.0)
    return p


def add_bullet(doc, bold_prefix, text):
    p = doc.add_paragraph()
    p.paragraph_format.left_indent = Inches(0.24)
    p.paragraph_format.space_after = Pt(3.0)
    r0 = p.add_run("• ")
    r0.bold = True
    r0.font.name = "Segoe UI"
    r0.font.size = Pt(9.8)
    r0.font.color.rgb = RGBColor(13, 122, 95)
    r1 = p.add_run(bold_prefix)
    r1.bold = True
    r1.font.name = "Segoe UI"
    r1.font.size = Pt(9.8)
    r2 = p.add_run(text)
    r2.font.name = "Segoe UI"
    r2.font.size = Pt(9.8)
    return p


class FigureCounter:
    def __init__(self):
        self._counts = {}

    def next_label(self, chapter: int, title: str) -> str:
        n = self._counts.get(chapter, 0) + 1
        self._counts[chapter] = n
        return f"Şekil {chapter}.{n}: {title}"


def add_figure(doc, img_path, caption, description=None, width_in=5.85):
    if not os.path.exists(img_path):
        add_body(doc, f"[Görsel bulunamadı: {img_path}]")
        return
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_before = Pt(4)
    p.paragraph_format.space_after = Pt(2)
    p.paragraph_format.keep_with_next = True
    run = p.add_run()
    run.add_picture(img_path, width=Inches(width_in))

    cap = doc.add_paragraph(caption)
    cap.alignment = WD_ALIGN_PARAGRAPH.CENTER
    cap.paragraph_format.space_after = Pt(2.5 if description else 7)
    if description:
        cap.paragraph_format.keep_with_next = True
    for r in cap.runs:
        r.italic = True
        r.bold = True
        r.font.name = "Segoe UI"
        r.font.size = Pt(8.9)
        r.font.color.rgb = RGBColor(51, 65, 85)

    if description:
        desc = doc.add_paragraph(description)
        desc.paragraph_format.space_after = Pt(7)
        desc.paragraph_format.line_spacing = 1.12
        for r in desc.runs:
            r.font.name = "Segoe UI"
            r.font.size = Pt(9.3)
            r.font.color.rgb = RGBColor(30, 41, 59)


def set_cell_margins(cell, top=45, bottom=45, left=80, right=80):
    tcPr = cell._tc.get_or_add_tcPr()
    tcMar = OxmlElement('w:tcMar')
    for m, val in (('top', top), ('bottom', bottom), ('left', left), ('right', right)):
        node = OxmlElement(f'w:{m}')
        node.set(qn('w:w'), str(val))
        node.set(qn('w:type'), 'dxa')
        tcMar.append(node)
    tcPr.append(tcMar)


def add_table(doc, headers, rows, font_size=8.6, keep_together=False):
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

    # Başlık satırı sayfa bölünmesinde tekrarlansın ve satırlar asla iki sayfaya bölünmesin
    hdr_trPr = tbl.rows[0]._tr.get_or_add_trPr()
    hdr_trPr.append(OxmlElement('w:tblHeader'))
    hdr_trPr.append(OxmlElement('w:cantSplit'))

    for i, h in enumerate(headers):
        cell = tbl.rows[0].cells[i]
        set_cell_margins(cell, top=50, bottom=50, left=75, right=75)
        shading = OxmlElement('w:shd')
        shading.set(qn('w:fill'), 'ECFDF5')
        cell._tc.get_or_add_tcPr().append(shading)
        cell.text = h
        for p in cell.paragraphs:
            p.paragraph_format.space_before = Pt(0)
            p.paragraph_format.space_after = Pt(0)
            if keep_together:
                p.paragraph_format.keep_with_next = True
            for r in p.runs:
                r.bold = True
                r.font.name = "Segoe UI"
                r.font.size = Pt(font_size + 0.2)

    for r_idx, row in enumerate(rows):
        trPr = tbl.rows[r_idx + 1]._tr.get_or_add_trPr()
        trPr.append(OxmlElement('w:cantSplit'))
        for c_idx, val in enumerate(row):
            cell = tbl.rows[r_idx + 1].cells[c_idx]
            set_cell_margins(cell, top=40, bottom=40, left=75, right=75)
            cell.text = str(val)
            for p in cell.paragraphs:
                p.paragraph_format.space_before = Pt(0)
                p.paragraph_format.space_after = Pt(0)
                if keep_together and r_idx < len(rows) - 1:
                    p.paragraph_format.keep_with_next = True
                for r in p.runs:
                    r.font.name = "Segoe UI"
                    r.font.size = Pt(font_size)

    p_sp = doc.add_paragraph()
    p_sp.paragraph_format.space_after = Pt(3)


def build_docx(toc_pages=None):
    if toc_pages is None:
        toc_pages = {
            "onsoz": "2", "b1": "4", "b2": "5", "b3": "10",
            "b4": "24", "b5": "25", "b6": "27", "b7": "28"
        }

    doc = Document(TEMPLATE_PATH)
    figs = FigureCounter()

    # 1. Kapak ve Önsöz metinlerini güncelle (Fırat Üniversitesi logosu ve kapak düzeni korunur)
    for p in doc.paragraphs:
        replace_text_in_paragraph(p, "E-Sağlık Danışmanı", "Treadix – Lastik Satış, Stok ve Cari Hesap Yönetim Sistemi")
        replace_text_in_paragraph(p, "195541099 Ahmet ARSLAN", "250541107 Cihan AKALIN")
        replace_text_in_paragraph(p, "Ahmet ARSLAN", "Cihan AKALIN")

    for tbl in list(doc.tables):
        tbl._element.getparent().remove(tbl._element)

    # Şablonda 3. sayfayı boş bırakan fazla boş paragrafları temizle
    while len(doc.paragraphs) > 39:
        el = doc.paragraphs[-1]._element
        el.getparent().remove(el)

    # ── İÇİNDEKİLER (Sayfa 3 — Gerçek sayfa numaralarıyla) ────────────────
    add_h1(doc, "İÇİNDEKİLER", page_break=False)
    add_body(doc, "Bu rapor, Fırat Üniversitesi Teknoloji Fakültesi Yazılım Mühendisliği Bölümü YMH219 Nesne Tabanlı Programlama dersi kapsamında geliştirilen Treadix masaüstü uygulamasının analiz, tasarım, uygulama, test ve teslim dokümantasyonunu içermektedir.")
    add_table(doc, ["Bölüm", "Başlık", "Sayfa"], [
        ["Önsöz", "ÖNSÖZ VE TEŞEKKÜR", toc_pages["onsoz"]],
        ["1", "GİRİŞ (Tanıtım, Amaç, Kapsam ve Kullanılan Teknolojiler)", toc_pages["b1"]],
        ["2", "PROJE PLANI (Kullanıcılar, Gantt, İhtiyaçlar ve 5 UML Diyagramı)", toc_pages["b2"]],
        ["3", "PROJE GERÇEKLEŞTİRİLMESİ (Formlar, OOP Yapısı, AI Asistan, ER Diyagramları, Çıktılar)", toc_pages["b3"]],
        ["4", "PROJEDE ÖNGÖRÜLEN EKSİKLİKLER (Ortam Bağımlılıkları ve Eklenebilecek Modüller)", toc_pages["b4"]],
        ["5", "PROJE TESLİM VE KURULUM (Inno Setup Kurulum, İlk Açılış, Giriş ve Kaldırma)", toc_pages["b5"]],
        ["6", "SONUÇ", toc_pages["b6"]],
        ["7", "KAYNAKLAR", toc_pages["b7"]],
    ], font_size=9.0, keep_together=True)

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
        "işlemlerini tek bir atomik İşlem Bütünlüğü (Transaction) yapısı altında toplayarak veri tutarlılığını korumaktır.")

    add_h2(doc, "1.3. Projenin Kapsamı")
    add_body(doc,
        "Proje; 120 ürünlü akademik demo verisiyle çalışan ürün kataloğu, akıllı ebat/DOT ayrıştırma, çoklu barkod, "
        "depo bazlı stok takibi, depolar arası transfer, fiziksel stok sayımı, çok kalemli satış ve alış belgeleri, müşteri "
        "ve tedarikçi cari hesap takibi, canlı Kontrol Paneli, Türkçe PDF ve Excel raporlama, görsel barkod etiketi "
        "önizlemesi ile ZPL II / EPL / ESC-POS komut üretimi, rol tabanlı yetkilendirme (RBAC), AES-256-GCM şifreli yedekleme "
        "ve yerel Ollama (qwen3.5:4b) tabanlı salt okunur Treadix AI Asistan modüllerini kapsamaktadır.")

    add_h2(doc, "1.4. Kullanılan Teknolojiler")
    add_table(doc, ["Katman / Alan", "Teknoloji / Kütüphane", "Kullanım Amacı"], [
        ["Dil ve Platform", "C# / .NET 10 LTS", "Güçlü tip sistemi, decimal finans hesabı, async/await ve uzun süreli destek"],
        ["Masaüstü Arayüz", "DevExpress WinForms 26.2.3", "FluentDesignForm, AccordionControl, GridControl, ChartControl, WXI ve Türkçe Localizer"],
        ["Veritabanı ve ORM", "PostgreSQL 16 & SQLite + EF Core 10", "23 tabloluk ilişkisel şema, ACID Transaction ve çevrimdışı akademik demo modu"],
        ["Doğrulama ve Log", "FluentValidation 12 & Serilog 4", "Kural tabanlı form doğrulama ve günlük dosya bazlı hata/işlem kayıtları"],
        ["Raporlama", "PDFsharp + MigraDoc 6.2, ClosedXML", "Logolu/sayfa numaralı Türkçe PDF fatura-stok raporu ve Excel içe/dışa aktarım"],
        ["Donanım ve Güvenlik", "ZXing.Net, PBKDF2, AES-256-GCM", "Görsel barkod etiketi, ZPL II komutları, parola özetleme ve .treadixbak yedek"],
        ["Yerel Yapay Zekâ", "Ollama (qwen3.5:4b, localhost:11434)", "İnternet gerektirmeyen, salt okunur ve yetki kontrollü Türkçe AI Asistan"],
        ["Test ve Kurulum", "xUnit 2.9.3 & Inno Setup 6", "75 otomatik test (68 PASS, 0 FAIL, 7 SKIPPED) ve gerçek Windows kurulum (.exe)"]
    ], font_size=8.3, keep_together=True)

    # ── 2. PROJE PLANI ────────────────────────────────────────────────────
    add_h1(doc, "2. PROJE PLANI")

    add_h2(doc, "2.1. Sistemin Kullanıcıları")
    add_bullet(doc, "Yönetici (Admin): ", "Tüm modüllere tam erişim (Admin.*); kullanıcı oluşturma, rol/izin matrisi yönetimi, şifre sıfırlama, denetim günlüğü inceleme ve şifreli yedekleme işlemlerini yürütür.")
    add_bullet(doc, "Müdür (Manager): ", "Ürün kataloğu, stok giriş/çıkışı, depolar arası transfer, fiziksel sayım, satın alma ve raporlama işlemlerini yönetir.")
    add_bullet(doc, "Kullanıcı (User): ", "Günlük barkodlu satış oluşturma, stok sorgulama ve yetkisi dahilinde Treadix AI Asistan üzerinden bilgi sorgulama yapar.")

    add_h2(doc, "2.2. Gantt İş Akış Diyagramı")
    add_body(doc,
        "Aşağıdaki Gantt diyagramı, Git depo geçmişi (Cihanak1/Treadix-Desktop) ve akademik takvim esas alınarak "
        "gerçekleşen geliştirme aşamaları ile 30 Aralık 2026 sunum tarihine kadar planlanan sunum hazırlığı sürecini göstermektedir.")
    add_figure(doc, os.path.join(DIAGRAMS_DIR, "07_Gantt_Is_Akis_Diyagrami.png"),
               figs.next_label(2, "Treadix Gantt İş Akış Diyagramı (Gerçekleşen ve Planlanan Aşamalar)"))

    add_h2(doc, "2.3. İşlevsel İhtiyaçlar")
    add_bullet(doc, "Ürün ve Lastik Ebat Yönetimi: ", "Serbest metin ebat ayrıştırma (205/55R16 91V), DOT doğrulama (1226), çoklu barkod, alış/toptan/satış fiyatı ve Excel toplu aktarım.")
    add_bullet(doc, "Stok ve Depo Yönetimi: ", "4 depo bazlı stok takibi, kritik stok uyarıları, depolar arası transfer, fiziksel sayım ve tek hareket defteri.")
    add_bullet(doc, "Satış, Alış ve Cari Hesap: ", "Barkodla kalem ekleme, decimal KDV/iskonto hesabı, atomik stok ve cari bakiye güncelleme, iptal geri alımı, tahsilat ve ödeme.")
    add_bullet(doc, "Kontrol Paneli ve Raporlama: ", "Canlı KPI göstergeleri, 7 günlük satış/alış grafiği, marka ve depo dağılımı, logolu Türkçe PDF fatura/stok raporu ve Excel dışa aktarım.")
    add_bullet(doc, "Güvenlik ve Yerel AI Asistan: ", "PBKDF2 parola saklama, RBAC yetki kontrolü, son aktif yönetici koruması, AES-256-GCM yedekleme ve salt okunur Ollama AI sohbet asistanı.")

    add_h2(doc, "2.4. İşlevsel Olmayan İhtiyaçlar")
    add_bullet(doc, "Performans: ", "10.000+ ürün içeren katalogda sayfalanmış arama 250 ms altında çalışır (ölçülen: sayfalama 149 ms, ebat arama 58 ms, barkod arama 66 ms).")
    add_bullet(doc, "Veri Bütünlüğü ve Güvenlik: ", "Parasal hesaplamalarda yalnızca decimal kullanılır; tüm veritabanı sorguları EF Core LINQ ile parametrelidir; negatif stok İşlem Bütünlüğü (Transaction) içinde engellenir.")
    add_bullet(doc, "Çevrimdışı Çalışabilirlik ve Arayüz: ", "Uygulama ve yerel Ollama modeli internet bağlantısı olmadan çalışır; WXI / WXI Darkness açık/koyu tema, Türkçe DevExpress kontrolleri ve 1366x768 – 1920x1080 çözünürlükleri desteklenir.")

    add_h2(doc, "2.5. UML Diyagramları")
    add_body(doc, "Projenin gerçek kaynak kodundan ve servis etkileşimlerinden üretilen beş zorunlu UML diyagramı ile katmanlı sistem mimarisi aşağıda sunulmuştur.")
    add_figure(doc, os.path.join(DIAGRAMS_DIR, "01_UML_Class_Diagram.png"), figs.next_label(2, "UML Sınıf Diyagramı (Gerçek Kaynak Kod Yapısı)"))
    add_figure(doc, os.path.join(DIAGRAMS_DIR, "02_UML_UseCase_Diagram.png"), figs.next_label(2, "UML Kullanım Durumu Diyagramı (Aktörler ve Sistem İşlevleri)"))
    add_figure(doc, os.path.join(DIAGRAMS_DIR, "03_UML_Activity_Diagram.png"), figs.next_label(2, "UML Aktivite Diyagramı (Satış Onayı ve Atomik Geri Alma)"))
    add_figure(doc, os.path.join(DIAGRAMS_DIR, "04_UML_Sequence_Diagram.png"), figs.next_label(2, "UML Sıralama Diyagramı (Satış Onayı, Stok Düşüşü ve PDF Üretimi)"))
    add_figure(doc, os.path.join(DIAGRAMS_DIR, "05_UML_Communication_Diagram.png"), figs.next_label(2, "UML Etkileşim / İletişim Diyagramı (Treadix AI Asistan Akışı)"))
    add_figure(doc, os.path.join(DIAGRAMS_DIR, "08_Sistem_Mimarisi.png"), figs.next_label(2, "Katmanlı Sistem Mimarisi"))

    # ── 3. PROJE GERÇEKLEŞTİRİLMESİ ──────────────────────────────────────
    add_h1(doc, "3. PROJE GERÇEKLEŞTİRİLMESİ")

    add_h2(doc, "3.1. Modüllerin, Tüm Formların ve Diyalogların Tasarımı")
    add_body(doc,
        "Treadix.Desktop.DevExpress arayüz katmanı, iş mantığından ayrı olarak FluentDesignForm, AccordionControl "
        "ve NavigationFrame mimarisi üzerinde 13 modül ekranı, 1 giriş formu (LoginForm) ve işlem düzenleme diyalogları "
        "olarak geliştirilmiştir. Tüm modül ekranları Soyutlama (Abstraction) ve Kalıtım (Inheritance) ilkeleriyle "
        "soyut BaseModuleControl sınıfından türetilmiş; Bağımlılık Enjeksiyonu (Dependency Injection) ile servislere "
        "erişerek Çok Biçimlilik (Polymorphism) üzerinden yönetilmiştir. DevExpress yerleşik kontrolleri (sağ tık menüleri, "
        "Filtre Düzenleyici, Tarih Seçici ve XtraMessageBox butonları) resmî GridLocalizer ve Localizer sınıflarıyla Türkçeleştirilmiştir.")

    add_table(doc, ["Ekran / Form", "DevExpress Bileşenleri", "Bağlı Servisler ve Temel İşlevler"], [
        ["LoginForm", "XtraForm, TextEdit, SimpleButton", "AuthAndRbacService — PBKDF2 parola doğrulama, şifre göster/gizle ve oturum başlatma"],
        ["MainShellForm", "FluentDesignForm, AccordionControl, NavigationFrame, AlertControl", "Sol navigasyon, global arama (Ctrl+K), WXI/Darkness tema geçişi, canlı durum çubuğu"],
        ["DashboardView", "ChartControl, GridControl, XtraTabControl", "DashboardService — 6 KPI kartı, 7 günlük satış/alış grafiği, depo dağılımı, kritik stoklar"],
        ["ProductCatalogView & ProductEditorForm", "GridControl, LayoutControl, LookUpEdit, SpinEdit, DXErrorProvider", "ProductCatalogService, TireSizeParser, DotCodeParser, ClosedXML Excel içe/dışa aktarım"],
        ["StockManagementView", "GridControl (tema uyumlu durum renkleri), XtraTabControl", "IStockEngine, StockMovementReportService, PdfDocumentGenerator"],
        ["WarehouseAndTransferView & InventoryCountView", "GridControl, LookUpEdit, XtraTabControl", "Depo CRUD, transfer onay/iptal geri alımı ve fiziksel sayım fark işleme"],
        ["SalesDocumentView & SalesEditorForm", "GridControl, LookUpEdit, SpinEdit", "Barkodla satış kalemi ekleme, stok kontrolü, atomik onay/iptal, Türkçe PDF fatura"],
        ["PurchaseDocumentView & PurchaseEditorForm", "GridControl, LookUpEdit, SpinEdit", "Tedarikçi alış belgesi, maliyet hesabı, stok girişi ve iptal geri alımı"],
        ["FinancialLedgerView", "GridControl, DateEdit, XtraTabControl", "FinancialLedgerService — Müşteri tahsilat, tedarikçi ödeme, brüt kâr/marj, PDF/Excel ekstre"],
        ["MasterDataView (6 Modül)", "XtraTabControl, GridControl, LayoutControl", "MasterDataService — Marka, Mevsim, Desen, Depo, Tedarikçi, Müşteri CRUD"],
        ["HardwareAndLabelView", "PictureEdit, LookUpEdit, ComboBoxEdit, MemoEdit", "ZXing.Net görsel barkod etiketi önizlemesi, ZPL II/EPL/ESC-POS üretimi ve Win32RawPrinter"],
        ["AdminCenterView", "XtraTabControl, CheckedListBoxControl, GridControl", "AuthAndRbacService (son yönetici korumalı), Denetim Günlüğü, BackupArchiveService (.treadixbak)"],
        ["SettingsView", "LayoutControl, ComboBoxEdit, CheckEdit", "UserPreferencesStore — Tema, veritabanı, yazıcı, barkod, Ollama AI ayarları ve Hakkında"],
        ["AiAssistantView", "SplitContainerControl, FlowLayoutPanel, MemoEdit, ComboBoxEdit", "IAiAssistantService (Ollama streaming), Markdown kart arayüzü, ChatHistoryRepository"]
    ], font_size=8.4)

    add_body(doc,
        "Aşağıda, güncel 120 ürünlü akademik demo veritabanı (treadix_academic_demo_v2.db) ile çalıştırılan uygulamadan "
        "alınan tüm ana ekranların ve düzenleme diyaloglarının gerçek ekran görüntüleri ile kısa Türkçe işlev "
        "açıklamaları yer almaktadır:")

    screen_figures = [
        ("01_login_light.png", "Giriş Ekranı (LoginForm — WXI Açık Tema)",
         "Kullanıcı adı ve parola doğrulaması PBKDF2-HMAC-SHA256 ile yapılır; şifre göster/gizle özelliği ve demo modu bilgisi bulunur.", 4.0),
        ("02_dashboard_light.png", "Kontrol Paneli (DashboardView — WXI Açık Tema)",
         "Toplam ürün, güncel stok, kritik stok, günlük satış, müşteri alacakları ve bu ay brüt kâr KPI kartları ile 7 günlük trend ve dağılım grafikleri canlı hesaplanır.", 5.85),
        ("02_dashboard_dark.png", "Kontrol Paneli — Koyu Tema (WXI Darkness)",
         "WXI Darkness teması tüm kart, grafik, tablo ve sol navigasyon alanlarına tutarlı renk kontrastıyla uygulanır.", 5.85),
        ("03_products_light.png", "Ürün Kataloğu (ProductCatalogView — 120 Ürün)",
         "SKU, marka, desen, lastik ebadı, DOT ve fiyat sütunlarıyla hızlı arama, gelişmiş filtreleme, Excel aktarım ve seçili ürünün depo stok dağılımı sunulur.", 5.85),
        ("16_dialog_product_new_light.png", "Yeni Ürün Ekleme Diyaloğu (ProductEditorForm)",
         "Serbest metin lastik ebadı (örn. 205/55R16 91V) ve DOT kodu otomatik ayrıştırılır; geçersiz girişlerde DXErrorProvider uyarı verir.", 4.7),
        ("17_dialog_product_edit_light.png", "Ürün Düzenleme Diyaloğu (ProductEditorForm — Dolu Veri)",
         "Mevcut bir ürünün teknik ebat bilgileri, alış/satış fiyatları, minimum stok seviyesi ve çoklu barkod listesi tek formdan güncellenir.", 4.7),
        ("04_stock_light.png", "Stok Yönetimi ve Hareket Defteri (StockManagementView)",
         "Depo bazlı mevcut stoklar, kritik seviyedeki ürünler (tema uyumlu durum vurgusuyla) ve tüm stok giriş/çıkış hareket geçmişi görüntülenir.", 5.85),
        ("05_warehouses_light.png", "Depo ve Transfer Yönetimi (WarehouseAndTransferView)",
         "4 deponun stok durumu izlenir; depolar arası transfer belgeleri onaylandığında veya iptal edildiğinde stoklar atomik olarak güncellenir.", 5.85),
        ("06_inventory_light.png", "Fiziksel Stok Sayımı (InventoryCountView)",
         "Seçilen depo için sistem stoğu ile sayılan miktar karşılaştırılır; onaylandığında farklar otomatik düzeltme hareketi olarak işlenir.", 5.85),
        ("07_sales_light.png", "Satış İşlemleri (SalesDocumentView)",
         "Bugünkü satış, bekleyen/onaylı belge sayıları, Türkçe durum etiketleri (Onaylandı/Bekliyor/İptal Edildi), belge kalemleri ve Türkçe PDF fatura çıktısı yönetilir.", 5.85),
        ("18_dialog_sales_3items_light.png", "Yeni Satış Belgesi Diyaloğu (SalesEditorForm — 3 Ürün Kalemi)",
         "Barkod okutarak veya listeden seçimle çok kalemli satış hazırlanır; KDV, iskonto ve genel toplam decimal hassasiyetiyle anlık hesaplanır.", 5.3),
        ("08_purchases_light.png", "Alış İşlemleri (PurchaseDocumentView)",
         "Tedarikçilerden yapılan lastik alımları, maliyet toplamları, onay/iptal durumları ve belge detay kalemleri tek ekranda takip edilir.", 5.85),
        ("19_dialog_purchase_3items_light.png", "Yeni Alış Belgesi Diyaloğu (PurchaseEditorForm — 3 Ürün Kalemi)",
         "Tedarikçi ve hedef depo seçilerek çok kalemli mal kabulü yapılır; belge onaylandığında depo stokları ve tedarikçi bakiyesi birlikte güncellenir.", 5.3),
        ("09_finance_light.png", "Cari Hesap ve Finans (FinancialLedgerView)",
         "Müşteri alacakları, tedarikçi borçları, tahsilat/ödeme kayıtları, cari hareket ekstresi ve dönemlik brüt kâr/maliyet özeti sunulur.", 5.85),
        ("10_masterdata_light.png", "Ana Veriler Yönetimi (MasterDataView)",
         "Marka, mevsim, desen, depo, tedarikçi ve müşteri tanımları 6 sekmeli tek bir yönetim ekranından eklenir ve düzenlenir.", 5.85),
        ("11_ai_light.png", "Treadix AI Asistan — Açık Tema (AiAssistantView)",
         "Yerel Ollama (qwen3.5:4b) ile sohbet kartları, biçimlendirilmiş yanıtlar, hızlı soru önerileri, sohbet geçmişi ve bağlantı durumu tek ekranda sunulur.", 5.85),
        ("11_ai_dark.png", "Treadix AI Asistan — Koyu Tema (WXI Darkness)",
         "Koyu temada da kullanıcı ve asistan mesaj kartları ile doğrulanmış veri/yorum ayrımı yüksek okunabilirlikle görüntülenir.", 5.85),
        ("12_hardware_light.png", "Barkod ve Termal Etiket Tasarımı (HardwareAndLabelView)",
         "ZXing.Net ile gerçek görsel barkod etiketi önizlemesi üretilir; Gelişmiş sekmesinde ZPL II, EPL ve ESC-POS ham yazıcı komutları görüntülenir.", 5.85),
        ("13_admin_light.png", "Kullanıcı, Rol, Denetim ve Yedekleme Merkezi (AdminCenterView)",
         "Türkçe rol etiketleri (Yönetici/Müdür/Kullanıcı), izin matrisi, son aktif yönetici koruması, denetim günlüğü ve AES-256-GCM şifreli yedekleme yönetilir.", 5.85),
        ("14_settings_light.png", "Sistem Ayarları ve Hakkında (SettingsView)",
         "Açık/koyu tema seçimi, SQLite/PostgreSQL veritabanı bağlantısı, yazıcı, barkod ve Ollama model ayarları kalıcı olarak saklanır.", 5.85),
    ]
    for fname, title, desc, w in screen_figures:
        fpath = resolve_shot(fname)
        if os.path.exists(fpath):
            add_figure(doc, fpath, figs.next_label(3, title), description=desc, width_in=w)

    add_h2(doc, "3.1.1. Nesne Tabanlı Programlama (YMH219) Kavramlarının Projede Kullanımı")
    add_table(doc, ["OOP Kavramı", "Gerçek Dosya ve Sınıf", "Kullanım Amacı ve Teknik Not"], [
        ["Soyutlama (Abstraction) ve Kalıtım (Inheritance)", "Views/BaseModuleControl.cs", "Tüm 13 modül ekranının türediği soyut temel sınıf; ortak yaşam döngüsü, tema ve hata yönetimi"],
        ["Çok Biçimlilik (Polymorphism)", "ProductCatalogView.RefreshDataAsync(), SalesDocumentView.OnNewRequested()", "MainShellForm'un aktif modülü somut tipini bilmeden BaseModuleControl üzerinden yenilemesi"],
        ["Arayüz (Interface)", "IStockEngine, IAiAssistantService, ITreadixDataContextProvider, IPasswordHasher", "Bağımlılıkları soyutlayarak birim testlerde sahte/stub nesne kullanımı ve modülerlik sağlama"],
        ["Kapsülleme (Encapsulation)", "Product, Customer, AppSessionContext, UserPreferencesStore", "Alan doğrulama, özel (private) durum koruması ve yalnızca kontrollü metotlarla güncelleme"],
        ["Kayıt (Record) ve DTO", "DashboardSummary, ProductCatalogItemDto, AiAssistantSettings", "Değer eşitliği ve init-only özellikler (sığ değişmezlik — referans tipi alanlarda dikkat gerekir)"],
        ["Jenerik ve Koleksiyonlar", "PagedResult<T>, IReadOnlyList<T>, Dictionary<string, ...>, HashSet<string>", "Tip güvenli sayfalama; IReadOnlyList çağıran tarafa yalnızca okuma arayüzü sunar"],
        ["Olay (Event) ve Temsilci (Delegate)", "DevExpressThemeManager.ThemeChanged, MainShellForm.LogoutRequested, IMessenger", "Tema değişimi, oturum kapatma ve 19 alan olayının gevşek bağlı (decoupled) bildirimi"],
        ["Hata Yönetimi (Exception Handling)", "BaseModuleControl.RunSafeAsync, StockEngine (InvalidOperationException)", "Beklenen iş, doğrulama ve ağ hatalarını yakalayıp kullanıcıya kontrollü iletme (kritik süreç hataları hariç)"],
        ["Asenkron Programlama (Async / Await)", "OllamaAiAssistantService.StreamReplyAsync (IAsyncEnumerable<string>)", "Veritabanı ve ağ I/O beklemelerinde arayüz iş parçacığını serbest bırakma ve iptal (CancellationToken) desteği"],
        ["Bağımlılık Enjeksiyonu (Dependency Injection)", "Program.cs (IServiceCollection, IServiceScopeFactory)", "Servis ömürlerinin (Singleton/Scoped/Transient) merkezi konteynerden yönetilmesi"]
    ], font_size=8.4)

    add_h2(doc, "3.1.2. Treadix AI Asistan Mimarisi, Doğruluk Testi ve Veri Güvenliği")
    add_body(doc,
        "Treadix AI Asistan, arayüzden tamamen bağımsız Treadix.AI sınıf kütüphanesi olarak tasarlanmıştır. Yerel makinede "
        "çalışan Ollama servisi (http://localhost:11434) ve qwen3.5:4b modeli üzerinden ücretli bulut API bağımlılığı olmadan "
        "akışlı (streaming) yanıt üretir. Veri güvenliği katmanlı savunma yaklaşımıyla tasarlanmıştır: "
        "(1) Mimari olarak dil modelinin ürettiği hiçbir SQL sorgusu çalıştırılmaz ve veritabanına yazma yetkisi yoktur; "
        "(2) Kullanıcının rol ve yetkileri (Stock.*, Sales.*) yapay zekâ veri erişiminde de uygulanır; "
        "(3) Parola özetleri, tuz değerleri ve bağlantı dizeleri modele gönderilmez; "
        "(4) Bilinen prompt injection ve yazma girişimleri anahtar kelime filtresiyle erken reddedilir; "
        "(5) Finansal hesaplamalar modele değil deterministik FinancialLedgerService ve DashboardService servislerine yaptırılır. "
        "Ollama kapalı olduğunda Treadix'in diğer tüm modülleri normal şekilde çalışmaya devam eder.")
    add_body(doc,
        "120 ürünlü akademik demo veritabanı üzerinde gerçek yerel qwen3.5:4b modeliyle yürütülen 15 soruluk doğruluk ve "
        "yorum denetimi testinde (kritik stok, günlük/aylık satış, takvim ayı kârı, müşteri borçları, depo dağılımı, "
        "ebat sorguları, olmayan ebat halüsinasyon testi, aylık alış ve kullanım yardımı) 15/15 (%100,0) veri doğruluğu "
        "ve 15/15 (%100,0) yorum denetimi başarısı elde edilmiştir. R09 referans ölçümünde 3,02 sn ortalama (1,27 sn min / 8,72 sn maks), "
        "R10 yorum düzeltmesi sonrasında 2,85 sn ortalama (1,34 sn min / 9,94 sn maks), R11 nihai soğuk başlangıçlı koşumda ise "
        "3,68 sn ortalama (0,95 sn min / 19,45 sn ilk yükleme maks) ölçülmüştür. Tüm ham yanıtlar ve servis referansları "
        "docs/CHATBOT_ACCURACY_REPORT.md dosyasında saklanmıştır.")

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
        "tarihi, Türkçe belge durumu (Onaylandı/Bekliyor/İptal Edildi), tablo başlıkları, finansal ara toplam/iskonto/KDV/genel toplam "
        "alanları ve 'Sayfa X / Y' alt bilgisi içeren ticari fatura ve depo stok PDF raporları üretir. Ayrıca ClosedXML ile "
        ".xlsx Excel ürün kataloğu ve cari hesap ekstresi dışa/içe aktarımı, CsvHelper ile UTF-8 BOM destekli CSV aktarımı desteklenir.")
    add_figure(doc, os.path.join(OUT_DIR, "sample_invoice_preview.png"),
               figs.next_label(3, "Treadix PDFsharp + MigraDoc Gerçek Satış Faturası PDF Çıktı Örneği (Türkçe Durum: Onaylandı)"), width_in=5.0)

    # ── 4. PROJEDE ÖNGÖRÜLEN EKSİKLİKLER ─────────────────────────────────
    add_h1(doc, "4. PROJEDE ÖNGÖRÜLEN EKSİKLİKLER")

    add_h2(doc, "4.1. Planlanan Ancak Ortam Bağımlı Kalan Noktalar")
    add_bullet(doc, "Fiziksel Donanım Testleri: ", "Görsel barkod önizlemesi, ZPL II / EPL / ESC-POS etiket komut üretimi ve Win32 ham yazıcı arayüzü kodlanıp birim testleriyle doğrulanmıştır; ancak fiziksel termal barkod yazıcı ve USB barkod okuyucu cihazı üzerinde gerçek baskı/okuma testi fiziksel donanım erişimine bağlıdır.")
    add_bullet(doc, "DevExpress Dağıtım Lisansı: ", "Proje, yerel kurulu DevExpress 26.2.3 değerlendirme sürümü ile derlenmektedir; ticari dağıtım için geçerli bir DevExpress lisansı gerekmektedir (akademik sunum geliştiricinin kendi bilgisayarında yapılmaktadır).")
    add_bullet(doc, "Docker / PostgreSQL 16 Ortamı: ", "7 adet PostgreSQL 16 gerçek entegrasyon testi Docker motoru açıkken 7/7 PASS olarak doğrulanmış; son test koşumunda bu makinede Docker Desktop motoru kurulu/açık olmadığı için bu 7 test dürüst biçimde SKIPPED olarak raporlanmıştır.")

    add_h2(doc, "4.2. Projeye Eklenebilecek Modüller")
    add_bullet(doc, "E-Fatura / E-Arşiv Entegrasyonu: ", "GİB veya özel entegratör API'leri üzerinden doğrudan e-belge gönderimi.")
    add_bullet(doc, "Lastik Otel (Mevsimlik Emanet) Takibi: ", "Müşterilerin yazlık/kışlık lastiklerinin raf ve plaka bazlı emanet takibi.")
    add_bullet(doc, "Mobil El Terminali Uygulaması: ", "Depo içi hızlı barkod sayımı ve sevkiyat doğrulaması için yardımcı mobil uygulama.")

    # ── 5. PROJE TESLİM VE KURULUM ───────────────────────────────────────
    add_h1(doc, "5. PROJE TESLİM VE KURULUM")
    add_body(doc,
        "Proje; Release uygulama çıktıları, Inno Setup 6 ile derlenmiş gerçek Windows kurulum dosyası (TreadixSetup-1.0.0.exe), "
        "taşınabilir (portable) uygulama klasörü, kaynak kodlar, 9 yüksek çözünürlüklü Türkçe UML/ER/Gantt/Mimari diyagramı, "
        "test ve chatbot doğruluk raporları, Türkçe kullanım kılavuzu, 65 soruluk sunum rehberi ve DevExpress/İç Mimari "
        "çalışma rehberleri ile birlikte 'Treadix-Teslim' klasöründe ve SHA-256 doğrulamalı ZIP arşivinde teslim edilmektedir.")

    add_h2(doc, "5.1. Kurulum, İlk Açılış, Giriş ve Kaldırma Adımları")
    add_bullet(doc, "Adım 1 — Gerçek Windows Kurulumu (TreadixSetup-1.0.0.exe): ", "02_Kurulum\\TreadixSetup-1.0.0.exe çalıştırılır. Türkçe Inno Setup sihirbazı yönetici izni gerektirmeden uygulamayı %LOCALAPPDATA%\\TreadixApp dizinine kurar ve Başlat Menüsü / Masaüstü kısayollarını oluşturur. (.NET 10 Desktop Runtime x64 önkoşuldur.)")
    add_bullet(doc, "Adım 2 — İlk Açılış ve Giriş (LoginForm): ", "Kısayoldan Treadix ERP başlatıldığında DevExpress bilgi penceresinin ardından giriş ekranı açılır. Akademik demo hesabı (admin / admin) ile oturum açıldığında %LOCALAPPDATA%\\Treadix\\data\\treadix_academic_demo_v2.db veritabanı otomatik hazırlanır (120 lastik ürünü, 12 marka, 4 depo, 30 müşteri, 15 tedarikçi, 260 satış, 85 alış, 32 transfer ve 16 fiziksel sayım).")
    add_bullet(doc, "Adım 3 — Ana Ekran ve Yerel AI Asistan (Opsiyonel): ", "Giriş sonrasında Kontrol Paneli (DashboardView) tüm gerçek metriklerle açılır. Yerel Ollama servisi çalışıyor ve qwen3.5:4b modeli yüklü ise 'Treadix AI Asistan' modülü internet bağlantısı olmadan Türkçe yanıt üretir.")
    add_bullet(doc, "Adım 4 — Temiz Kaldırma (Uninstall): ", "Windows Ayarlar -> Uygulamalar -> 'Treadix ERP 1.0.0' -> Kaldır seçeneği veya kurulum dizinindeki unins000.exe çalıştırılarak uygulama ve kısayollar sistemden temizlenir (gerçek kurulum ve kaldırma izole test dizininde doğrulanmıştır).")

    setup_shot = resolve_shot("20_inno_setup_wizard.png")
    if os.path.exists(setup_shot):
        add_figure(doc, setup_shot,
                   figs.next_label(5, "TreadixSetup-1.0.0.exe Türkçe Kurulum Sihirbazı (Inno Setup 6)"),
                   description="Gerçek Windows kurulum yürütülebilir dosyası, hedef dizin seçimi ve kısayol oluşturma adımlarını Türkçe sihirbaz ile sunar.", width_in=4.4)

    uninst_shot = resolve_shot("21_inno_uninstall_wizard.png")
    if os.path.exists(uninst_shot):
        add_figure(doc, uninst_shot,
                   figs.next_label(5, "Treadix ERP Türkçe Kaldırma Yardımcısı (unins000.exe)"),
                   description="Kurulum sonrası oluşturulan kaldırma yardımcısı, tüm uygulama dosyalarını ve kısayolları sistemden temizler.", width_in=3.6)

    add_figure(doc, resolve_shot("01_login_light.png"),
               figs.next_label(5, "Kurulum Sonrası İlk Açılış — Giriş Ekranı (admin / admin)"),
               description="İlk açılışta kimlik doğrulaması yapılır ve 120 ürünlü akademik demo veritabanı otomatik oluşturulur.", width_in=3.8)
    add_figure(doc, resolve_shot("15_dashboard_1920x1080_light.png"),
               figs.next_label(5, "Giriş Sonrası Ana Uygulama Ekranı (1920x1080 Çözünürlük)"),
               description="Oturum açıldığında tüm modüller sol menüden erişilebilir hale gelir ve kontrol paneli canlı verilerle yüklenir.", width_in=5.8)

    # ── 6. SONUÇ ──────────────────────────────────────────────────────────
    add_h1(doc, "6. SONUÇ")
    add_body(doc,
        "Treadix projesi kapsamında, gerçek bir lastik satışı ve çoklu depo işletmesinin ihtiyaç duyduğu stok, alış, satış, "
        "transfer, fiziksel sayım, cari hesap, raporlama, güvenlik ve yerel yapay zekâ destekli sorgulama süreçleri katmanlı "
        "bir C# / .NET 10 mimarisiyle hayata geçirilmiştir. Otomatik test paketindeki toplam 75 xUnit testinden 68'i sıfır "
        "hatayla geçmiş (0 FAIL), Docker motorunun kurulu/açık olmadığı ortamda çalışmayan 7 PostgreSQL 16 entegrasyon testi "
        "ise dürüst biçimde atlanan (7 SKIPPED) olarak raporlanmıştır.")
    add_body(doc,
        "Bu çalışma boyunca nesne tabanlı programlama ilkelerinin (Soyutlama, Kalıtım, Çok Biçimlilik, Kapsülleme, Arayüzler "
        "ve Bağımlılık Enjeksiyonu) gerçek bir masaüstü ERP uygulamasında kodun anlaşılabilirliğini, bakım kolaylığını ve "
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

    configure_consistent_footers(doc)
    doc.save(OUT_DOCX)
    print("DOCX saved:", OUT_DOCX)


def convert_to_pdf():
    import win32com.client
    word = win32com.client.DispatchEx("Word.Application")
    word.Visible = False
    try:
        doc = word.Documents.Open(os.path.abspath(OUT_DOCX))
        doc.Fields.Update()
        doc.SaveAs(os.path.abspath(OUT_PDF), FileFormat=17)  # wdFormatPDF = 17
        doc.Close(False)
        print("PDF saved:", OUT_PDF)
    finally:
        word.Quit()


def detect_toc_pages():
    import pymupdf
    d = pymupdf.open(OUT_PDF)
    markers = {
        "onsoz": "ÖNSÖZ VE TEŞEKKÜR",
        "b1": "1. GİRİŞ",
        "b2": "2. PROJE PLANI",
        "b3": "3. PROJE GERÇEKLEŞTİRİLMESİ",
        "b4": "4. PROJEDE ÖNGÖRÜLEN EKSİKLİKLER",
        "b5": "5. PROJE TESLİM VE KURULUM",
        "b6": "6. SONUÇ",
        "b7": "7. KAYNAKLAR",
    }
    found = {}
    for i, page in enumerate(d):
        if i == 2:
            continue  # İçindekiler sayfasını atla
        txt = page.get_text()
        for key, heading in markers.items():
            if key not in found and heading in txt:
                found[key] = str(i + 1)
    d.close()
    return found


if __name__ == "__main__":
    # 1. Geçiş: Gerçek sayfa numaralarını tespit etmek için DOCX + PDF üret
    build_docx()
    convert_to_pdf()
    real_pages = detect_toc_pages()
    print("DETECTED_TOC_PAGES:", real_pages)
    # 2. Geçiş: Tespit edilen gerçek sayfa numaralarını İçindekiler tablosuna yazıp final DOCX + PDF üret
    build_docx(real_pages)
    convert_to_pdf()
