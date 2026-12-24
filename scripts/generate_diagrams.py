import os
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import matplotlib.patches as patches
from matplotlib.patches import FancyBboxPatch, FancyArrowPatch

OUT_DIR = r"C:\Users\cihan\Desktop\Treadix-CSharp\docs\diagrams"
os.makedirs(OUT_DIR, exist_ok=True)

EMERALD = "#0D7A5F"
EMERALD_LIGHT = "#ECFDF5"
SLATE = "#1E293B"
SLATE_LIGHT = "#F8FAFC"
BLUE = "#1D4ED8"
BLUE_LIGHT = "#EFF6FF"
AMBER = "#B45309"
AMBER_LIGHT = "#FFFBEB"
RED = "#B91C1C"
RED_LIGHT = "#FEF2F2"
BORDER = "#CBD5E1"
TEXT = "#0F172A"
MUTED = "#475569"

plt.rcParams["font.family"] = "Segoe UI"
plt.rcParams["axes.unicode_minus"] = False


def draw_box(ax, x, y, w, h, title, lines=None, header_color=EMERALD, bg="#FFFFFF", title_size=11.0, body_size=9.3):
    box = FancyBboxPatch((x, y), w, h, boxstyle="round,pad=0.02,rounding_size=0.08",
                         facecolor=bg, edgecolor=header_color, linewidth=1.6, zorder=3)
    ax.add_patch(box)
    hdr_h = min(0.58, h * 0.34)
    hdr = FancyBboxPatch((x, y + h - hdr_h), w, hdr_h, boxstyle="round,pad=0.02,rounding_size=0.06",
                         facecolor=header_color, edgecolor=header_color, linewidth=1.0, zorder=4)
    ax.add_patch(hdr)
    ax.text(x + w / 2, y + h - hdr_h / 2, title, color="white", fontsize=title_size,
            fontweight="bold", ha="center", va="center", zorder=5)
    if lines:
        top = y + h - hdr_h - 0.13
        step = (h - hdr_h - 0.20) / max(len(lines), 1)
        for i, line in enumerate(lines):
            ax.text(x + 0.13, top - i * step, line, color=TEXT, fontsize=body_size,
                    ha="left", va="top", zorder=5)


def arrow(ax, x1, y1, x2, y2, label="", color=SLATE, style="-|>", ls="-", rad=0.0, label_dy=0.16):
    arr = FancyArrowPatch((x1, y1), (x2, y2),
                          arrowstyle=style, mutation_scale=14,
                          color=color, linewidth=1.5, linestyle=ls,
                          connectionstyle=f"arc3,rad={rad}", zorder=6)
    ax.add_patch(arr)
    if label:
        mx, my = (x1 + x2) / 2, (y1 + y2) / 2 + label_dy
        ax.text(mx, my, label, fontsize=9.0, fontweight="bold", color=color, ha="center", va="center",
                bbox=dict(boxstyle="round,pad=0.18", facecolor="white", edgecolor="none", alpha=0.92), zorder=7)


def make_class_diagram():
    fig, ax = plt.subplots(figsize=(15.5, 9.8), dpi=240)
    ax.set_xlim(0, 15.5)
    ax.set_ylim(0, 9.8)
    ax.axis("off")
    ax.set_title("Treadix — UML Sınıf Diyagramı (Gerçek Kaynak Kod Yapısı)", fontsize=15.5, fontweight="bold", color=SLATE, pad=12)

    # Arayüz Katmanı
    draw_box(ax, 0.3, 6.9, 4.1, 2.35, "<<abstract>> BaseModuleControl",
             ["# ScopeFactory : IServiceScopeFactory", "# Session : AppSessionContext", "# ThemeManager : DevExpressThemeManager",
              "+ ModuleTitle : string {abstract}", "+ RefreshDataAsync(ct) : Task", "# RunSafeAsync(action) : Task"],
             header_color=BLUE, bg=BLUE_LIGHT)
    draw_box(ax, 0.25, 4.15, 2.0, 1.55, "ProductCatalogView", ["+ RefreshDataAsync()", "+ OnNewRequested()", "+ ExportExcelAsync()"], header_color=BLUE, title_size=10.2, body_size=8.9)
    draw_box(ax, 2.45, 4.15, 2.0, 1.55, "SalesDocumentView", ["+ RefreshDataAsync()", "+ ConfirmSelected()", "+ ExportPdfAsync()"], header_color=BLUE, title_size=10.2, body_size=8.9)

    # Çekirdek Servisler
    draw_box(ax, 5.2, 7.45, 4.0, 1.75, "<<interface>> IStockEngine",
             ["+ ApplyMovementAsync(productId,", "  warehouseId, userId, type, delta,", "  allowNegative, ct) : Task<int>"],
             header_color=EMERALD, bg=EMERALD_LIGHT)
    draw_box(ax, 5.2, 4.65, 4.0, 2.0, "StockEngine",
             ["- _db : TreadixDbContext", "- _messenger : IMessenger", "+ ApplyMovementAsync(...) : Task<int>", "  [Negatif stok koruması + Olay yayını]"],
             header_color=EMERALD)
    draw_box(ax, 5.2, 1.0, 4.2, 2.75, "DocumentWorkflowService",
             ["- _db : TreadixDbContext", "- _stockEngine : IStockEngine", "+ ConfirmSaleAsync(saleId, actorId)",
              "+ CancelSaleAsync(saleId, actorId)", "+ ConfirmPurchaseOrderAsync(poId)", "+ ConfirmTransferAsync(trId)", "+ ConfirmInventoryCountAsync(id)"],
             header_color=EMERALD)

    # Yapay Zekâ Katmanı
    draw_box(ax, 10.3, 7.45, 4.9, 1.75, "<<interface>> IAiAssistantService",
             ["+ CheckHealthAsync(settings, ct)", "+ StreamReplyAsync(conv, prompt, ctx)", "+ GetReplyAsync(conv, prompt, ctx)"],
             header_color=AMBER, bg=AMBER_LIGHT)
    draw_box(ax, 10.3, 4.65, 4.9, 2.0, "OllamaAiAssistantService",
             ["- _httpClient : HttpClient", "- _dataProvider : ITreadixDataContextProvider", "+ CheckHealthAsync() : /api/tags",
              "+ StreamReplyAsync() : /api/chat NDJSON", "  [Zaman aşımı + İptal + Çevrimdışı güvenli]"],
             header_color=AMBER)
    draw_box(ax, 10.3, 1.0, 4.9, 2.65, "TreadixDataContextProvider",
             ["- _dashboard : DashboardService", "- _catalog : ProductCatalogService", "- _finance : FinancialLedgerService",
              "+ BuildAuthorizedReadOnlyContextAsync()", "  [RBAC + Prompt Injection Koruması]"],
             header_color=AMBER)

    # Alan Varlıkları
    draw_box(ax, 0.25, 0.65, 4.25, 2.75, "Alan Varlıkları ve Hesaplayıcılar",
             ["Product (Code, Width, Height, Radius, DOT)", "Stock (ProductId, WarehouseId, Quantity)",
              "Sale / SaleItem / PurchaseOrder / Transfer", "Customer (TaxNumber, Balance : decimal)",
              "FinancialCalculator (decimal KDV/İskonto)", "TireSizeParser & DotCodeParser (Regex)"],
             header_color=SLATE, bg=SLATE_LIGHT)

    # İlişkiler (Türkçe)
    arrow(ax, 1.25, 5.7, 1.85, 6.9, "kalıtım", BLUE, "-|>")
    arrow(ax, 3.45, 5.7, 2.85, 6.9, "kalıtım", BLUE, "-|>")
    arrow(ax, 7.2, 6.65, 7.2, 7.45, "uygular", EMERALD, "-|>", ls="--")
    arrow(ax, 7.2, 3.75, 7.2, 4.65, "kullanır", EMERALD)
    arrow(ax, 4.45, 4.8, 5.2, 2.8, "DI kapsamı", SLATE, ls="--")
    arrow(ax, 12.7, 6.65, 12.7, 7.45, "uygular", AMBER, "-|>", ls="--")
    arrow(ax, 12.7, 4.65, 12.7, 3.65, "salt okunur", AMBER)
    arrow(ax, 5.2, 2.1, 4.5, 2.1, "kaydeder", SLATE)

    plt.tight_layout()
    plt.savefig(os.path.join(OUT_DIR, "01_UML_Class_Diagram.png"), dpi=240)
    plt.close(fig)


def make_usecase_diagram():
    fig, ax = plt.subplots(figsize=(15, 8.8), dpi=240)
    ax.set_xlim(0, 15)
    ax.set_ylim(0, 8.8)
    ax.axis("off")
    ax.set_title("Treadix — UML Kullanım Durumu Diyagramı (Aktörler ve Sistem İşlevleri)", fontsize=15.5, fontweight="bold", color=SLATE, pad=12)

    boundary = FancyBboxPatch((3.2, 0.45), 8.2, 7.8, boxstyle="round,pad=0.05,rounding_size=0.15",
                              facecolor="#F8FAFC", edgecolor=EMERALD, linewidth=2.0, zorder=1)
    ax.add_patch(boundary)
    ax.text(7.3, 7.95, "Treadix Lastik Satış, Stok ve Cari Hesap Yönetim Sistemi", fontsize=12, fontweight="bold", color=EMERALD, ha="center")

    def draw_actor(x, y, name):
        ax.add_patch(plt.Circle((x, y + 0.55), 0.22, fill=False, edgecolor=SLATE, linewidth=1.8, zorder=4))
        ax.plot([x, x], [y + 0.33, y - 0.15], color=SLATE, lw=1.8)
        ax.plot([x - 0.3, x + 0.3], [y + 0.18, y + 0.18], color=SLATE, lw=1.8)
        ax.plot([x, x - 0.25], [y - 0.15, y - 0.55], color=SLATE, lw=1.8)
        ax.plot([x, x + 0.25], [y - 0.15, y - 0.55], color=SLATE, lw=1.8)
        ax.text(x, y - 0.82, name, fontsize=10, fontweight="bold", color=SLATE, ha="center", va="top")

    def draw_uc(x, y, text, color=EMERALD):
        ell = patches.Ellipse((x, y), 3.45, 0.78, facecolor="white", edgecolor=color, linewidth=1.6, zorder=3)
        ax.add_patch(ell)
        ax.text(x, y, text, fontsize=9.2, fontweight="bold", color=TEXT, ha="center", va="center", zorder=4)

    draw_actor(1.3, 6.4, "Yönetici\n(Admin)")
    draw_actor(1.3, 3.7, "Depo / Şube\nMüdürü")
    draw_actor(1.3, 1.3, "Operasyon\nKullanıcısı")
    draw_actor(13.4, 4.2, "Yerel Ollama\n(qwen3.5:4b)")

    ucs = [
        (5.3, 7.0, "Kullanıcı, Rol ve Yetki Yönetimi", BLUE),
        (9.3, 7.0, "Şifreli Yedekleme (.treadixbak)", BLUE),
        (5.3, 5.85, "Ürün, Ebat/DOT ve Excel Yönetimi", EMERALD),
        (9.3, 5.85, "Depo Transferi ve Fiziksel Sayım", EMERALD),
        (5.3, 4.65, "Satış Oluşturma, Onay ve İptal", EMERALD),
        (9.3, 4.65, "Satın Alma ve Maliyet Girişi", EMERALD),
        (5.3, 3.45, "Cari Hesap, Tahsilat ve Ödeme", AMBER),
        (9.3, 3.45, "Kontrol Paneli ve PDF/Excel Rapor", AMBER),
        (5.3, 2.2, "Termal Barkod ve Etiket Tasarımı", SLATE),
        (9.3, 2.2, "Treadix AI Asistan (Salt Okunur)", AMBER),
        (7.3, 1.05, "Kimlik Doğrulama (PBKDF2)", RED),
    ]
    for x, y, txt, col in ucs:
        draw_uc(x, y, txt, col)

    for tx, ty in [(3.58, 7.0), (7.58, 7.0), (3.58, 5.85), (3.58, 3.45)]:
        ax.plot([1.7, tx], [6.4, ty], color=MUTED, lw=1.1, zorder=2)
    for tx, ty in [(3.58, 5.85), (7.58, 5.85), (3.58, 4.65), (7.58, 4.65), (7.58, 3.45)]:
        ax.plot([1.7, tx], [3.7, ty], color=MUTED, lw=1.1, zorder=2)
    for tx, ty in [(3.58, 4.65), (3.58, 2.2), (5.58, 1.05)]:
        ax.plot([1.7, tx], [1.3, ty], color=MUTED, lw=1.1, zorder=2)
    ax.plot([11.02, 13.0], [2.2, 4.2], color=AMBER, lw=1.6, linestyle="--", zorder=2)
    ax.text(12.2, 3.55, "localhost:11434\n/api/chat", fontsize=8.8, fontweight="bold", color=AMBER, ha="center")

    plt.tight_layout()
    plt.savefig(os.path.join(OUT_DIR, "02_UML_UseCase_Diagram.png"), dpi=240)
    plt.close(fig)


def make_activity_diagram():
    fig, ax = plt.subplots(figsize=(15, 8.8), dpi=240)
    ax.set_xlim(0, 15)
    ax.set_ylim(0, 8.8)
    ax.axis("off")
    ax.set_title("Treadix — UML Aktivite Diyagramı (Satış Onayı, Stok Kontrolü ve Atomik Geri Alma)", fontsize=15, fontweight="bold", color=SLATE, pad=12)

    lanes = [
        (0.3, 4.5, "Kullanıcı / SalesEditorForm", BLUE_LIGHT, BLUE),
        (5.05, 4.8, "DocumentWorkflowService & StockEngine", EMERALD_LIGHT, EMERALD),
        (10.1, 4.6, "Veritabanı (SQLite / PostgreSQL 16)", SLATE_LIGHT, SLATE),
    ]
    for x, w, title, bg, col in lanes:
        ax.add_patch(FancyBboxPatch((x, 0.35), w, 7.95, boxstyle="round,pad=0.02,rounding_size=0.1",
                                    facecolor=bg, edgecolor=col, lw=1.6, zorder=1))
        ax.text(x + w / 2, 8.0, title, fontsize=10.5, fontweight="bold", color=col, ha="center", va="center")

    def node(x, y, text, w=3.9, h=0.76, col=EMERALD, bg="white"):
        ax.add_patch(FancyBboxPatch((x - w / 2, y - h / 2), w, h, boxstyle="round,pad=0.02,rounding_size=0.12",
                                    facecolor=bg, edgecolor=col, lw=1.5, zorder=3))
        ax.text(x, y, text, fontsize=9.2, color=TEXT, ha="center", va="center", zorder=4)

    ax.add_patch(plt.Circle((2.55, 7.35), 0.17, facecolor=SLATE, zorder=4))
    node(2.55, 6.4, "Müşteri ve depo seçilir\nBarkod / SKU ile kalem eklenir", col=BLUE)
    node(2.55, 5.15, "FinancialCalculator ile\nKDV, İskonto ve Toplam hesaplanır", col=BLUE)
    node(2.55, 3.9, "'Kaydet ve Onayla' tıklanır", col=BLUE)

    node(7.45, 6.4, "CreateSaleAsync:\nBekliyor (Pending) belge kaydedilir", col=EMERALD)
    node(7.45, 5.15, "ConfirmSaleAsync:\nVeritabanı Transaction başlatılır", col=EMERALD)

    dx, dy = 7.45, 3.7
    diamond = patches.Polygon([(dx, dy + 0.62), (dx + 1.35, dy), (dx, dy - 0.62), (dx - 1.35, dy)],
                              facecolor=AMBER_LIGHT, edgecolor=AMBER, lw=1.7, zorder=3)
    ax.add_patch(diamond)
    ax.text(dx, dy, "Tüm kalemlerde\nstok yeterli mi?", fontsize=9.0, fontweight="bold", color=AMBER, ha="center", va="center", zorder=4)

    node(7.45, 1.95, "Yetersiz Stok İstisnası\nROLLBACK (Hiçbir kayıt değişmez)", col=RED, bg=RED_LIGHT)
    node(12.4, 5.15, "UPDATE stocks (Adet - N)\nINSERT stock_movements", col=SLATE)
    node(12.4, 3.75, "UPDATE sales (Onaylandı)\nUPDATE customers (Bakiye + Tutar)", col=SLATE)
    node(12.4, 2.35, "COMMIT TRANSACTION\nSalesConfirmedEvent yayınlanır", col=EMERALD, bg=EMERALD_LIGHT)
    node(2.55, 1.45, "Kullanıcıya sonuç veya uyarı\nAlertControl ile bildirilir", col=BLUE)
    ax.add_patch(plt.Circle((2.55, 0.72), 0.17, facecolor="white", edgecolor=SLATE, lw=2, zorder=4))
    ax.add_patch(plt.Circle((2.55, 0.72), 0.09, facecolor=SLATE, zorder=5))

    arrow(ax, 2.55, 7.18, 2.55, 6.8)
    arrow(ax, 2.55, 6.02, 2.55, 5.55)
    arrow(ax, 2.55, 4.77, 2.55, 4.3)
    arrow(ax, 4.5, 3.9, 5.5, 6.4)
    arrow(ax, 7.45, 6.02, 7.45, 5.55)
    arrow(ax, 7.45, 4.77, 7.45, 4.32)
    arrow(ax, 7.45, 3.08, 7.45, 2.35, "Hayır", RED, label_dy=0.0)
    arrow(ax, 8.8, 3.7, 10.45, 5.15, "Evet", EMERALD)
    arrow(ax, 12.4, 4.77, 12.4, 4.15)
    arrow(ax, 12.4, 3.37, 12.4, 2.75)
    arrow(ax, 5.5, 1.95, 4.5, 1.55, "", RED)
    arrow(ax, 10.45, 2.35, 4.5, 1.45, "", EMERALD)
    arrow(ax, 2.55, 1.07, 2.55, 0.89)

    plt.tight_layout()
    plt.savefig(os.path.join(OUT_DIR, "03_UML_Activity_Diagram.png"), dpi=240)
    plt.close(fig)


def make_sequence_diagram():
    fig, ax = plt.subplots(figsize=(15.5, 9.0), dpi=240)
    ax.set_xlim(0, 15.5)
    ax.set_ylim(0, 9.0)
    ax.axis("off")
    ax.set_title("Treadix — UML Sıralama Diyagramı (Satış Onayı, Stok Düşüşü ve PDF Fatura Üretimi)", fontsize=15, fontweight="bold", color=SLATE, pad=12)

    actors = [
        (1.2, "Kullanıcı", BLUE),
        (3.8, "SalesDocumentView", BLUE),
        (6.7, "DocumentWorkflowService", EMERALD),
        (9.6, "StockEngine", EMERALD),
        (12.2, "TreadixDbContext", SLATE),
        (14.4, "PdfGenerator", AMBER),
    ]
    for x, name, col in actors:
        ax.add_patch(FancyBboxPatch((x - 1.15, 7.85), 2.3, 0.65, boxstyle="round,pad=0.02,rounding_size=0.08",
                                    facecolor=col, edgecolor=col, zorder=3))
        ax.text(x, 8.17, name, color="white", fontsize=9.2, fontweight="bold", ha="center", va="center", zorder=4)
        ax.plot([x, x], [0.45, 7.85], color=BORDER, lw=1.6, linestyle="--", zorder=1)

    msgs = [
        (1.2, 3.8, 7.15, "1. 'Satışı Onayla' butonuna tıklar", BLUE, "-"),
        (3.8, 6.7, 6.45, "2. ConfirmSaleAsync(saleId, userId)", EMERALD, "-"),
        (6.7, 12.2, 5.75, "3. BeginTransactionAsync()", SLATE, "-"),
        (6.7, 9.6, 5.05, "4. ApplyMovementAsync(prodId, whId, -adet)", EMERALD, "-"),
        (9.6, 12.2, 4.35, "5. Stok kontrolü + UPDATE stocks + INSERT stock_movements", SLATE, "-"),
        (12.2, 9.6, 3.65, "6. Yeni stok adedi / Yetersiz stok istisnası", MUTED, "--"),
        (6.7, 12.2, 2.95, "7. UPDATE sales (Onaylandı) + UPDATE customers (Bakiye += Tutar)", SLATE, "-"),
        (6.7, 12.2, 2.25, "8. CommitAsync()", EMERALD, "-"),
        (6.7, 3.8, 1.55, "9. Onay tamamlandı (SalesConfirmedEvent)", EMERALD, "--"),
        (3.8, 14.4, 0.85, "10. GenerateCommercialDocumentPdf() -> Logolu Türkçe PDF", AMBER, "-"),
    ]
    for x1, x2, y, label, col, ls in msgs:
        arrow(ax, x1, y, x2, y, label, col, "-|>", ls=ls, label_dy=0.19)

    plt.tight_layout()
    plt.savefig(os.path.join(OUT_DIR, "04_UML_Sequence_Diagram.png"), dpi=240)
    plt.close(fig)


def make_communication_diagram():
    fig, ax = plt.subplots(figsize=(15, 8.6), dpi=240)
    ax.set_xlim(0, 15)
    ax.set_ylim(0, 8.6)
    ax.axis("off")
    ax.set_title("Treadix — UML Etkileşim / İletişim Diyagramı (Treadix AI Asistan Akışı)", fontsize=15, fontweight="bold", color=SLATE, pad=12)

    draw_box(ax, 0.35, 5.8, 3.2, 1.6, ":AiAssistantView", ["Kullanıcı sorusunu alır", "Akışlı (streaming) yanıt gösterir"], BLUE, BLUE_LIGHT)
    draw_box(ax, 5.4, 5.8, 3.9, 1.6, ":OllamaAiAssistantService", ["Zaman aşımı + CancellationToken", "NDJSON /api/chat akışı yönetir"], EMERALD, EMERALD_LIGHT)
    draw_box(ax, 11.1, 5.8, 3.5, 1.6, ":Yerel Ollama API", ["http://localhost:11434", "Model: qwen3.5:4b (Çevrimdışı)"], AMBER, AMBER_LIGHT)
    draw_box(ax, 5.4, 2.0, 3.9, 1.8, ":TreadixDataContextProvider", ["Prompt Injection Filtresi", "Salt Okunur Veri Toplayıcı"], EMERALD)
    draw_box(ax, 0.35, 1.9, 3.3, 1.65, ":AuthAndRbacService", ["Rol ve Yetki Kontrolü", "(Stock.*, Sales.*, Admin.*)"], RED, RED_LIGHT)
    draw_box(ax, 10.9, 1.75, 3.7, 2.0, ":Çekirdek Veri Servisleri", ["DashboardService", "ProductCatalogService", "FinancialLedgerService"], SLATE, SLATE_LIGHT)

    arrow(ax, 3.55, 6.75, 5.4, 6.75, "1: StreamReplyAsync()", BLUE, label_dy=0.22)
    arrow(ax, 7.35, 5.8, 7.35, 3.8, "2: BuildAuthorizedReadOnlyContext()", EMERALD, label_dy=0.0)
    arrow(ax, 5.4, 2.75, 3.65, 2.75, "3: Yetki kontrolü", RED, label_dy=0.22)
    arrow(ax, 9.3, 2.75, 10.9, 2.75, "4: Salt okunur özet", SLATE, label_dy=0.22)
    arrow(ax, 9.3, 6.75, 11.1, 6.75, "5: POST /api/chat", AMBER, label_dy=0.22)
    arrow(ax, 11.1, 6.15, 9.3, 6.15, "6: Akışlı yanıt parçaları", AMBER, ls="--", label_dy=-0.24)
    arrow(ax, 5.4, 6.15, 3.55, 6.15, "7: IAsyncEnumerable<string>", BLUE, ls="--", label_dy=-0.24)

    plt.tight_layout()
    plt.savefig(os.path.join(OUT_DIR, "05_UML_Communication_Diagram.png"), dpi=240)
    plt.close(fig)


def make_er_diagrams():
    # 06_ER_Genel_Mimari.png (23 gerçek EF Core tablosu)
    fig, ax = plt.subplots(figsize=(15.5, 9.4), dpi=240)
    ax.set_xlim(0, 15.5)
    ax.set_ylim(0, 9.4)
    ax.axis("off")
    ax.set_title("Treadix — Genel Veritabanı ER Mimarisi (23 Tablo — Modül Bazlı İlişki Özeti)", fontsize=15.5, fontweight="bold", color=SLATE, pad=12)

    draw_box(ax, 0.3, 5.45, 4.6, 3.25, "1. Güvenlik ve Yetkilendirme (5 Tablo)",
             ["• roles (id PK, name UNIQUE)", "• permissions (id PK, code UNIQUE)", "• role_permissions (role_id, permission_id PK/FK)",
              "• users (id PK, role_id FK, username, hash, salt)", "• audit_logs (id PK, user_id, category, action)"],
             header_color=RED, bg=RED_LIGHT, body_size=9.1)
    draw_box(ax, 5.25, 5.45, 4.9, 3.25, "2. Ana Veri ve Ürün Kataloğu (8 Tablo)",
             ["• brands, seasons, patterns (brand_id, season_id FK)", "• warehouses (id PK, code UNIQUE, is_default)",
              "• suppliers, customers (tax_number UNIQUE, balance)", "• products (width, height, radius, dot, prices, vat)",
              "• product_barcodes (product_id FK, barcode UNIQUE)"],
             header_color=EMERALD, bg=EMERALD_LIGHT, body_size=9.1)
    draw_box(ax, 10.5, 5.45, 4.7, 3.25, "3. Sistem ve Lisans (1 Tablo)",
             ["• system_licenses (id PK, license_key UNIQUE,", "  license_type, status, hardware_id)", "",
              "Akademik demo modunda yerel SQLite,", "kurumsal modda PostgreSQL 16 kullanılır."],
             header_color=SLATE, bg=SLATE_LIGHT, body_size=9.1)

    draw_box(ax, 0.3, 0.7, 7.2, 3.6, "4. Ticari Belgeler: Satış ve Satın Alma (4 Tablo)",
             ["• sales (id PK, customer_id FK, warehouse_id FK, user_id FK, status, sold_at)",
              "• sale_items (id PK, sale_id FK, product_id FK, quantity, unit_price, discount, vat)",
              "• purchase_orders (id PK, supplier_id FK, warehouse_id FK, user_id FK, status)",
              "• purchase_order_items (id PK, purchase_order_id FK, product_id FK, qty, price)"],
             header_color=BLUE, bg=BLUE_LIGHT, body_size=9.1)
    draw_box(ax, 7.9, 0.7, 7.3, 3.6, "5. Stok, Transfer ve Fiziksel Sayım (5 Tablo)",
             ["• stocks (id PK, product_id FK, warehouse_id FK [UNIQUE], quantity)",
              "• stock_movements (id PK, product_id, warehouse_id, user_id, type, qty, ref_ids)",
              "• transfers & transfer_items (source_wh_id FK, dest_wh_id FK, status)",
              "• inventory_counts & inventory_count_items (current_qty, counted_qty)"],
             header_color=AMBER, bg=AMBER_LIGHT, body_size=9.1)

    arrow(ax, 4.9, 7.05, 5.25, 7.05, "user_id", MUTED, label_dy=0.22)
    arrow(ax, 6.8, 5.45, 4.3, 4.3, "1 : N (ürün/cari)", EMERALD)
    arrow(ax, 8.6, 5.45, 10.9, 4.3, "1 : N (ürün/depo)", EMERALD)
    arrow(ax, 7.5, 2.5, 7.9, 2.5, "atomik hareket", AMBER, label_dy=0.25)

    plt.tight_layout()
    plt.savefig(os.path.join(OUT_DIR, "06_ER_Genel_Mimari.png"), dpi=240)
    plt.close(fig)

    # 06b_ER_Stok_ve_Operasyonlar.png
    fig, ax = plt.subplots(figsize=(15.5, 9.4), dpi=240)
    ax.set_xlim(0, 15.5)
    ax.set_ylim(0, 9.4)
    ax.axis("off")
    ax.set_title("Treadix — Ayrıntılı ER Diyagramı (Ürün, Stok, Satış, Alış ve Cari Tabloları)", fontsize=15.5, fontweight="bold", color=SLATE, pad=12)

    draw_box(ax, 0.3, 5.6, 3.8, 3.15, "products",
             ["PK id : bigint", "UQ code : varchar(64)", "FK brand_id / pattern_id / season_id",
              "width, height, radius, dot", "purchase_price : numeric(15,4)", "sale_price : numeric(15,4)", "minimum_stock : int"], EMERALD, body_size=9.1)
    draw_box(ax, 4.95, 6.25, 3.25, 2.45, "stocks",
             ["PK id : bigint", "FK product_id (UQ)", "FK warehouse_id (UQ)", "quantity : int", "updated_at : timestamptz"], AMBER, body_size=9.1)
    draw_box(ax, 9.0, 6.25, 3.2, 2.45, "warehouses",
             ["PK id : bigint", "UQ code : varchar(32)", "UQ name : varchar(128)", "is_default : bool", "active : bool"], SLATE, body_size=9.1)
    draw_box(ax, 12.6, 6.25, 2.6, 2.45, "product_barcodes",
             ["PK id : bigint", "FK product_id", "UQ barcode : varchar(128)"], EMERALD, body_size=9.1)

    draw_box(ax, 0.3, 0.85, 3.9, 3.4, "sales & sale_items",
             ["PK sales.id : bigint", "FK customer_id / warehouse_id / user_id", "status : Pending|Confirmed|Cancelled",
              "--- sale_items ---", "FK sale_id, product_id (UQ)", "quantity, unit_price, discount, vat"], BLUE, body_size=9.1)
    draw_box(ax, 4.95, 0.85, 3.5, 3.4, "customers",
             ["PK id : bigint", "UQ tax_number : varchar(11)", "name : varchar(128)",
              "balance : numeric(15,2)", "phone, email, address", "active : bool"], BLUE, body_size=9.1)
    draw_box(ax, 9.15, 0.85, 6.05, 3.4, "stock_movements (Tek Hareket Defteri)",
             ["PK id : bigint", "FK product_id, warehouse_id, user_id",
              "FK purchase_order_id, sale_id, transfer_id, inventory_count_id",
              "movement_type : Purchase|Sale|TransferIn|TransferOut|Adjustment|Return",
              "quantity : int (+/-)  |  moved_at : timestamptz"], AMBER, AMBER_LIGHT, body_size=9.0)

    arrow(ax, 4.1, 7.45, 4.95, 7.45, "1 : N", EMERALD)
    arrow(ax, 9.0, 7.45, 8.2, 7.45, "1 : N", SLATE)
    arrow(ax, 2.2, 5.6, 2.2, 4.25, "1 : N", BLUE, label_dy=0.0)
    arrow(ax, 4.95, 2.55, 4.2, 2.55, "1 : N", BLUE)
    arrow(ax, 6.6, 6.25, 10.7, 4.25, "hareket kaydı", AMBER)
    arrow(ax, 10.6, 6.25, 12.2, 4.25, "1 : N", SLATE)

    plt.tight_layout()
    plt.savefig(os.path.join(OUT_DIR, "06b_ER_Stok_ve_Operasyonlar.png"), dpi=240)
    plt.close(fig)


def make_gantt_diagram():
    fig, ax = plt.subplots(figsize=(15, 7.8), dpi=240)
    tasks = [
        ("1. Analiz, Mimari ve Çekirdek Domain (M01-M02)", 0, 4, EMERALD, "Gerçekleşen"),
        ("2. Veritabanı (23 Tablo), EF Core ve Servisler (M03)", 3, 5, EMERALD, "Gerçekleşen"),
        ("3. Raporlama (PDF/Excel), Donanım ve Yedekleme (M04)", 7, 4, EMERALD, "Gerçekleşen"),
        ("4. PostgreSQL 16 Docker ve 58 Test — v0.5.0 (M05)", 10, 4, EMERALD, "Gerçekleşen"),
        ("5. DevExpress Ana Kabuk ve Tema Sistemi (M06B)", 14, 2, BLUE, "Gerçekleşen"),
        ("6. Ürün, Stok, Depo, Transfer ve Ana Veri UI (M07)", 15, 2, BLUE, "Gerçekleşen"),
        ("7. Satış, Alış, Cari Hesap ve Kontrol Paneli (M08-M09)", 16, 2, BLUE, "Gerçekleşen"),
        ("8. Giriş, RBAC, Ayarlar ve Treadix AI Ollama (M10-10B)", 17, 2, AMBER, "Gerçekleşen"),
        ("9. 75 Test, Türkçeleştirme, Inno Setup ve Rapor (M11-R11)", 18, 4, AMBER, "Gerçekleşen"),
        ("10. Sunum Hazırlığı ve Akademik Sunum (30 Aralık 2026)", 22, 6, SLATE, "Planlanan"),
    ]

    y_pos = list(range(len(tasks) - 1, -1, -1))
    for i, (label, start, dur, col, status) in enumerate(tasks):
        y = y_pos[i]
        hatch = "///" if status == "Planlanan" else None
        ax.barh(y, dur, left=start, height=0.60, color=col, alpha=0.88 if status == "Gerçekleşen" else 0.45,
                edgecolor=SLATE, hatch=hatch, linewidth=1.1)
        ax.text(start + dur + 0.3, y, f"{status}", va="center", fontsize=9.5, color=col, fontweight="bold")

    ax.set_yticks(y_pos)
    ax.set_yticklabels([t[0] for t in tasks], fontsize=10.2, color=TEXT)
    ax.set_xlim(0, 31)
    ticks = [0, 5, 10, 14, 18, 22, 28]
    tick_labels = ["02 Ara", "07 Ara", "12 Ara", "16 Ara", "20 Ara", "24 Ara\n(Kapanış)", "30 Ara\n(Sunum)"]
    ax.set_xticks(ticks)
    ax.set_xticklabels(tick_labels, fontsize=9.8, fontweight="bold", color=SLATE)
    ax.axvline(22, color=RED, linestyle="--", linewidth=1.6)
    ax.text(22.25, 9.35, "24 Aralık (Geliştirme Kapanışı)", color=RED, fontsize=9.4, fontweight="bold")
    ax.grid(axis="x", linestyle=":", alpha=0.6)
    ax.spines["top"].set_visible(False)
    ax.spines["right"].set_visible(False)
    ax.set_title("Treadix — Gantt İş Akış Diyagramı (Aralık 2026 — Gerçekleşen ve Planlanan)", fontsize=15, fontweight="bold", color=SLATE, pad=12)

    plt.tight_layout()
    plt.savefig(os.path.join(OUT_DIR, "07_Gantt_Is_Akis_Diyagrami.png"), dpi=240)
    plt.close(fig)


def make_architecture_diagram():
    fig, ax = plt.subplots(figsize=(15, 8.6), dpi=240)
    ax.set_xlim(0, 15)
    ax.set_ylim(0, 8.6)
    ax.axis("off")
    ax.set_title("Treadix — Katmanlı Sistem Mimarisi (.NET 10 LTS + DevExpress 26.2.3 + Yerel Ollama)", fontsize=15, fontweight="bold", color=SLATE, pad=12)

    draw_box(ax, 0.4, 6.45, 14.2, 1.55, "Sunum Katmanı (Treadix.Desktop.DevExpress — WinForms + DevExpress 26.2.3)",
             ["FluentDesignForm | AccordionControl | NavigationFrame | WXI & WXI Darkness | Türkçe Localizer",
              "13 Gerçek Modül Ekranı + LoginForm + Düzenleme Diyalogları (İş mantığı içermez; yalnızca DI servisleri çağırır)"],
             header_color=BLUE, bg=BLUE_LIGHT, body_size=9.5)

    draw_box(ax, 0.4, 4.45, 6.8, 1.55, "Uygulama ve Doğrulama (Treadix.Application)",
             ["FluentValidation (ProductValidator, CustomerValidator, SaleValidator)",
              "DTO Sözleşmeleri (PagedResult<T>, UserSessionDto, BulkImportReport)"],
             header_color=EMERALD, bg=EMERALD_LIGHT, body_size=9.3)
    draw_box(ax, 7.6, 4.45, 7.0, 1.55, "Yapay Zekâ Katmanı (Treadix.AI — Salt Okunur)",
             ["OllamaAiAssistantService (Akışlı Yanıt + Zaman Aşımı + İptal)",
              "TreadixDataContextProvider (RBAC + Prompt Injection Engeli) + ChatHistoryRepository"],
             header_color=AMBER, bg=AMBER_LIGHT, body_size=9.3)

    draw_box(ax, 0.4, 2.35, 4.4, 1.65, "Alan Çekirdeği (Treadix.Domain)",
             ["23 Varlık | TireSizeParser | DotCodeParser",
              "FinancialCalculator (decimal) | 19 DomainEvent",
              "Sıfır dış kütüphane bağımlılığı"], header_color=SLATE, bg=SLATE_LIGHT, body_size=9.2)
    draw_box(ax, 5.15, 2.35, 4.65, 1.65, "Altyapı Servisleri (Treadix.Infrastructure)",
             ["TreadixDbContext | StockEngine | DocumentWorkflowService",
              "ProductCatalogService | DashboardService | FinancialLedgerService",
              "AuthAndRbacService | AcademicDemoSeeder"], header_color=EMERALD, bg=EMERALD_LIGHT, body_size=9.0)
    draw_box(ax, 10.15, 2.35, 4.45, 1.65, "Rapor, Donanım, Güvenlik, Yedek",
             ["PDFsharp/MigraDoc 6.2 | ClosedXML | CsvHelper",
              "ZXing.Net | ZPL/EPL/ESC-POS | Win32RawPrinter",
              "PBKDF2-SHA256 | AES-256-GCM (.treadixbak)"], header_color=RED, bg=RED_LIGHT, body_size=9.0)

    draw_box(ax, 0.4, 0.35, 4.4, 1.45, "SQLite (Akademik Demo)",
             ["treadix_academic_demo_v2.db (120 ürün)", "İnternet gerektirmeyen çevrimdışı sunum"], header_color=SLATE, bg="#FFFFFF", body_size=9.2)
    draw_box(ax, 5.15, 0.35, 4.65, 1.45, "PostgreSQL 16 (Kurumsal / Docker)",
             ["Npgsql + EF Core 10 | Serializable Transaction", "23 Tablo + UNIQUE/FK RESTRICT kısıtları"], header_color=BLUE, bg="#FFFFFF", body_size=9.2)
    draw_box(ax, 10.15, 0.35, 4.45, 1.45, "Yerel Ollama (localhost:11434)",
             ["qwen3.5:4b Yerel LLM (0 TL, Çevrimdışı)", "Kapalıyken diğer modüller etkilenmez"], header_color=AMBER, bg="#FFFFFF", body_size=9.2)

    arrow(ax, 3.8, 6.45, 3.8, 6.0, "", BLUE)
    arrow(ax, 11.1, 6.45, 11.1, 6.0, "", AMBER)
    arrow(ax, 7.45, 4.45, 7.45, 4.0, "", EMERALD)
    arrow(ax, 2.6, 2.35, 2.6, 1.8, "", SLATE)
    arrow(ax, 7.45, 2.35, 7.45, 1.8, "", BLUE)
    arrow(ax, 12.35, 2.35, 12.35, 1.8, "", AMBER)

    plt.tight_layout()
    plt.savefig(os.path.join(OUT_DIR, "08_Sistem_Mimarisi.png"), dpi=240)
    plt.close(fig)


if __name__ == "__main__":
    make_class_diagram()
    make_usecase_diagram()
    make_activity_diagram()
    make_sequence_diagram()
    make_communication_diagram()
    make_er_diagrams()
    make_gantt_diagram()
    make_architecture_diagram()
    print("All 9 R11 Turkish high-res diagrams generated successfully in:", OUT_DIR)
