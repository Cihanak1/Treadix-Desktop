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


def draw_box(ax, x, y, w, h, title, lines=None, header_color=EMERALD, bg="#FFFFFF", title_size=9.5, body_size=8.0):
    box = FancyBboxPatch((x, y), w, h, boxstyle="round,pad=0.02,rounding_size=0.08",
                         facecolor=bg, edgecolor=header_color, linewidth=1.4, zorder=3)
    ax.add_patch(box)
    hdr_h = min(0.55, h * 0.34)
    hdr = FancyBboxPatch((x, y + h - hdr_h), w, hdr_h, boxstyle="round,pad=0.02,rounding_size=0.06",
                         facecolor=header_color, edgecolor=header_color, linewidth=1.0, zorder=4)
    ax.add_patch(hdr)
    ax.text(x + w / 2, y + h - hdr_h / 2, title, color="white", fontsize=title_size,
            fontweight="bold", ha="center", va="center", zorder=5)
    if lines:
        top = y + h - hdr_h - 0.14
        step = (h - hdr_h - 0.22) / max(len(lines), 1)
        for i, line in enumerate(lines):
            ax.text(x + 0.12, top - i * step, line, color=TEXT, fontsize=body_size,
                    ha="left", va="top", zorder=5)


def arrow(ax, x1, y1, x2, y2, label="", color=SLATE, style="-|>", ls="-", rad=0.0):
    arr = FancyArrowPatch((x1, y1), (x2, y2),
                          arrowstyle=style, mutation_scale=13,
                          color=color, linewidth=1.3, linestyle=ls,
                          connectionstyle=f"arc3,rad={rad}", zorder=6)
    ax.add_patch(arr)
    if label:
        mx, my = (x1 + x2) / 2, (y1 + y2) / 2 + 0.15
        ax.text(mx, my, label, fontsize=7.8, color=color, ha="center", va="center",
                bbox=dict(boxstyle="round,pad=0.15", facecolor="white", edgecolor="none", alpha=0.88), zorder=7)


def make_class_diagram():
    fig, ax = plt.subplots(figsize=(15, 9.5), dpi=220)
    ax.set_xlim(0, 15)
    ax.set_ylim(0, 9.5)
    ax.axis("off")
    ax.set_title("Treadix — UML Sınıf Diyagramı (Class Diagram — Gerçek Kaynak Kod)", fontsize=14, fontweight="bold", color=SLATE, pad=12)

    # UI Layer
    draw_box(ax, 0.4, 6.7, 3.6, 2.2, "<<abstract>> BaseModuleControl",
             ["# ScopeFactory : IServiceScopeFactory", "# Session : AppSessionContext", "# ThemeManager : DevExpressThemeManager",
              "+ ModuleTitle : string {abstract}", "+ RefreshDataAsync(ct) : Task", "# RunSafeAsync(action) : Task"],
             header_color=BLUE, bg=BLUE_LIGHT)
    draw_box(ax, 0.3, 4.1, 1.85, 1.4, "ProductCatalogView", ["+ RefreshDataAsync()", "+ OnNewRequested()", "+ ExportExcelAsync()"], header_color=BLUE)
    draw_box(ax, 2.35, 4.1, 1.85, 1.4, "SalesDocumentView", ["+ RefreshDataAsync()", "+ ConfirmSelected()", "+ ExportPdfAsync()"], header_color=BLUE)

    # Core Services
    draw_box(ax, 5.1, 7.2, 3.4, 1.6, "<<interface>> IStockEngine",
             ["+ ApplyMovementAsync(productId,", "  warehouseId, userId, type, delta,", "  allowNegative, ct) : Task<int>"],
             header_color=EMERALD, bg=EMERALD_LIGHT)
    draw_box(ax, 5.1, 4.6, 3.4, 1.9, "StockEngine",
             ["- _db : TreadixDbContext", "- _messenger : IMessenger", "+ ApplyMovementAsync(...) : Task<int>", "  [Negatif stok koruması + Event]"],
             header_color=EMERALD)
    draw_box(ax, 5.1, 1.3, 3.8, 2.5, "DocumentWorkflowService",
             ["- _db : TreadixDbContext", "- _stockEngine : IStockEngine", "+ ConfirmSaleAsync(saleId, actorId)",
              "+ CancelSaleAsync(saleId, actorId)", "+ ConfirmPurchaseOrderAsync(poId)", "+ ConfirmTransferAsync(trId)", "+ ConfirmInventoryCountAsync(id)"],
             header_color=EMERALD)

    # AI Layer
    draw_box(ax, 10.2, 7.2, 4.3, 1.6, "<<interface>> IAiAssistantService",
             ["+ CheckHealthAsync(settings, ct)", "+ StreamReplyAsync(conv, prompt, ctx)", "+ GetReplyAsync(conv, prompt, ctx)"],
             header_color=AMBER, bg=AMBER_LIGHT)
    draw_box(ax, 10.2, 4.5, 4.3, 2.0, "OllamaAiAssistantService",
             ["- _httpClient : HttpClient", "- _dataProvider : ITreadixDataContextProvider", "+ CheckHealthAsync() : /api/tags",
              "+ StreamReplyAsync() : /api/chat NDJSON", "  [Timeout + Cancellation + Offline Safe]"],
             header_color=AMBER)
    draw_box(ax, 10.2, 1.3, 4.3, 2.4, "TreadixDataContextProvider",
             ["- _dashboard : DashboardService", "- _catalog : ProductCatalogService", "- _finance : FinancialLedgerService",
              "+ BuildAuthorizedReadOnlyContextAsync()", "  [RBAC + Prompt Injection Engeli]"],
             header_color=AMBER)

    # Domain Entities
    draw_box(ax, 0.3, 0.7, 4.0, 2.6, "Domain Entities & Calculators",
             ["Product (Code, Width, Height, Radius, DOT, Prices)", "Stock (ProductId, WarehouseId, Quantity)",
              "Sale / SaleItem / PurchaseOrder / Transfer", "Customer (TaxNumber, Balance : decimal)",
              "FinancialCalculator (decimal KDV/İskonto/Kâr)", "TireSizeParser & DotCodeParser ([GeneratedRegex])"],
             header_color=SLATE, bg=SLATE_LIGHT)

    # Relationships
    arrow(ax, 1.2, 5.5, 1.8, 6.7, "extends", BLUE, "-|>")
    arrow(ax, 3.2, 5.5, 2.6, 6.7, "extends", BLUE, "-|>")
    arrow(ax, 6.8, 6.5, 6.8, 7.2, "implements", EMERALD, "-|>", ls="--")
    arrow(ax, 6.8, 3.8, 6.8, 4.6, "uses", EMERALD)
    arrow(ax, 4.2, 4.7, 5.1, 2.8, "DI scope", SLATE, ls="--")
    arrow(ax, 12.3, 6.5, 12.3, 7.2, "implements", AMBER, "-|>", ls="--")
    arrow(ax, 12.3, 4.5, 12.3, 3.7, "uses (read-only)", AMBER)
    arrow(ax, 5.1, 2.1, 4.3, 2.1, "persists", SLATE)

    plt.tight_layout()
    plt.savefig(os.path.join(OUT_DIR, "01_UML_Class_Diagram.png"), dpi=220)
    plt.close(fig)


def make_usecase_diagram():
    fig, ax = plt.subplots(figsize=(14, 8.5), dpi=220)
    ax.set_xlim(0, 14)
    ax.set_ylim(0, 8.5)
    ax.axis("off")
    ax.set_title("Treadix — UML Kullanım Durumu Diyagramı (Use Case Diagram)", fontsize=14, fontweight="bold", color=SLATE, pad=12)

    # System boundary
    boundary = FancyBboxPatch((3.0, 0.5), 7.8, 7.4, boxstyle="round,pad=0.05,rounding_size=0.15",
                              facecolor="#F8FAFC", edgecolor=EMERALD, linewidth=2.0, zorder=1)
    ax.add_patch(boundary)
    ax.text(6.9, 7.65, "Treadix Lastik Satış, Stok ve Cari Hesap Yönetim Sistemi", fontsize=11, fontweight="bold", color=EMERALD, ha="center")

    def draw_actor(x, y, name):
        ax.add_patch(plt.Circle((x, y + 0.55), 0.22, fill=False, edgecolor=SLATE, linewidth=1.6, zorder=4))
        ax.plot([x, x], [y + 0.33, y - 0.15], color=SLATE, lw=1.6)
        ax.plot([x - 0.3, x + 0.3], [y + 0.18, y + 0.18], color=SLATE, lw=1.6)
        ax.plot([x, x - 0.25], [y - 0.15, y - 0.55], color=SLATE, lw=1.6)
        ax.plot([x, x + 0.25], [y - 0.15, y - 0.55], color=SLATE, lw=1.6)
        ax.text(x, y - 0.8, name, fontsize=9, fontweight="bold", color=SLATE, ha="center", va="top")

    def draw_uc(x, y, text, color=EMERALD):
        ell = patches.Ellipse((x, y), 3.1, 0.72, facecolor="white", edgecolor=color, linewidth=1.4, zorder=3)
        ax.add_patch(ell)
        ax.text(x, y, text, fontsize=8.3, color=TEXT, ha="center", va="center", zorder=4)

    draw_actor(1.2, 6.2, "Sistem Yöneticisi\n(Admin)")
    draw_actor(1.2, 3.6, "Depo / Şube\nYöneticisi")
    draw_actor(1.2, 1.3, "Operasyon\nKullanıcısı")
    draw_actor(12.5, 4.2, "Yerel Ollama\n(qwen3.5:4b)")

    ucs = [
        (5.0, 6.8, "Kullanıcı, Rol & Yetki Yönetimi", BLUE),
        (8.8, 6.8, "Şifreli Yedekleme (.treadixbak)", BLUE),
        (5.0, 5.7, "Ürün, Ebat/DOT & Excel Yönetimi", EMERALD),
        (8.8, 5.7, "Depo Transferi & Fiziksel Sayım", EMERALD),
        (5.0, 4.5, "Satış Oluşturma, Onay & İptal", EMERALD),
        (8.8, 4.5, "Satın Alma & Maliyet Girişi", EMERALD),
        (5.0, 3.3, "Cari Hesap, Tahsilat & Ödeme", AMBER),
        (8.8, 3.3, "Dashboard & PDF/Excel Rapor", AMBER),
        (5.0, 2.1, "Termal Barkod & ZPL Etiket", SLATE),
        (8.8, 2.1, "Treadix AI Asistan (Salt Okunur)", AMBER),
        (6.9, 1.0, "Kimlik Doğrulama (PBKDF2)", RED),
    ]
    for x, y, txt, col in ucs:
        draw_uc(x, y, txt, col)

    # Actor lines
    for tx, ty in [(3.45, 6.8), (7.25, 6.8), (3.45, 5.7), (3.45, 3.3)]:
        ax.plot([1.55, tx], [6.2, ty], color=MUTED, lw=1.0, zorder=2)
    for tx, ty in [(3.45, 5.7), (7.25, 5.7), (3.45, 4.5), (7.25, 4.5), (7.25, 3.3)]:
        ax.plot([1.55, tx], [3.6, ty], color=MUTED, lw=1.0, zorder=2)
    for tx, ty in [(3.45, 4.5), (3.45, 2.1), (5.35, 1.0)]:
        ax.plot([1.55, tx], [1.3, ty], color=MUTED, lw=1.0, zorder=2)
    ax.plot([10.35, 12.1], [2.1, 4.2], color=AMBER, lw=1.4, linestyle="--", zorder=2)
    ax.text(11.4, 3.4, "localhost:11434\n/api/chat", fontsize=7.8, color=AMBER, ha="center")

    plt.tight_layout()
    plt.savefig(os.path.join(OUT_DIR, "02_UML_UseCase_Diagram.png"), dpi=220)
    plt.close(fig)


def make_activity_diagram():
    fig, ax = plt.subplots(figsize=(14, 8.5), dpi=220)
    ax.set_xlim(0, 14)
    ax.set_ylim(0, 8.5)
    ax.axis("off")
    ax.set_title("Treadix — UML Aktivite Diyagramı (Satış Onayı, Stok Kontrolü ve Atomik Rollback)", fontsize=13.5, fontweight="bold", color=SLATE, pad=12)

    lanes = [
        (0.3, 4.3, "Kullanıcı / SalesEditorForm", BLUE_LIGHT, BLUE),
        (4.8, 4.4, "DocumentWorkflowService & StockEngine", EMERALD_LIGHT, EMERALD),
        (9.4, 4.3, "Veritabanı (SQLite / PostgreSQL 16)", SLATE_LIGHT, SLATE),
    ]
    for x, w, title, bg, col in lanes:
        ax.add_patch(FancyBboxPatch((x, 0.4), w, 7.6, boxstyle="round,pad=0.02,rounding_size=0.1",
                                    facecolor=bg, edgecolor=col, lw=1.4, zorder=1))
        ax.text(x + w / 2, 7.75, title, fontsize=9.5, fontweight="bold", color=col, ha="center", va="center")

    def node(x, y, text, w=3.5, h=0.68, col=EMERALD, bg="white"):
        ax.add_patch(FancyBboxPatch((x - w / 2, y - h / 2), w, h, boxstyle="round,pad=0.02,rounding_size=0.12",
                                    facecolor=bg, edgecolor=col, lw=1.3, zorder=3))
        ax.text(x, y, text, fontsize=8.3, color=TEXT, ha="center", va="center", zorder=4)

    # Start circle
    ax.add_patch(plt.Circle((2.45, 7.1), 0.16, facecolor=SLATE, zorder=4))
    node(2.45, 6.2, "Müşteri, depo seçilir\nBarkod / SKU ile kalem eklenir", col=BLUE)
    node(2.45, 5.0, "FinancialCalculator ile\nKDV, İskonto, Toplam hesaplanır", col=BLUE)
    node(2.45, 3.8, "'Kaydet ve Onayla' tıklanır", col=BLUE)

    node(7.0, 6.2, "CreateSaleAsync:\nPending satış belgesi kaydedilir", col=EMERALD)
    node(7.0, 5.0, "ConfirmSaleAsync:\nBEGIN TRANSACTION başlatılır", col=EMERALD)

    # Decision diamond
    dx, dy = 7.0, 3.65
    diamond = patches.Polygon([(dx, dy + 0.55), (dx + 1.15, dy), (dx, dy - 0.55), (dx - 1.15, dy)],
                              facecolor=AMBER_LIGHT, edgecolor=AMBER, lw=1.5, zorder=3)
    ax.add_patch(diamond)
    ax.text(dx, dy, "Tüm kalemlerde\nstok yeterli mi?", fontsize=8, fontweight="bold", color=AMBER, ha="center", va="center", zorder=4)

    node(7.0, 2.0, "Stok Yetersiz İstisnası\nROLLBACK (Hiçbir kayıt değişmez)", col=RED, bg=RED_LIGHT)
    node(11.55, 4.9, "UPDATE stocks (Qty - N)\nINSERT stock_movements", col=SLATE)
    node(11.55, 3.65, "UPDATE sales (Confirmed)\nUPDATE customers (Balance + Tutar)", col=SLATE)
    node(11.55, 2.4, "COMMIT TRANSACTION\nSalesConfirmedEvent yayınlanır", col=EMERALD, bg=EMERALD_LIGHT)
    node(2.45, 1.4, "Kullanıcıya sonuç / uyarı\nAlertControl ile gösterilir", col=BLUE)
    ax.add_patch(plt.Circle((2.45, 0.72), 0.16, facecolor="white", edgecolor=SLATE, lw=2, zorder=4))
    ax.add_patch(plt.Circle((2.45, 0.72), 0.09, facecolor=SLATE, zorder=5))

    arrow(ax, 2.45, 6.94, 2.45, 6.55)
    arrow(ax, 2.45, 5.85, 2.45, 5.35)
    arrow(ax, 2.45, 4.65, 2.45, 4.15)
    arrow(ax, 4.2, 3.8, 5.25, 6.2)
    arrow(ax, 7.0, 5.85, 7.0, 5.35)
    arrow(ax, 7.0, 4.65, 7.0, 4.2)
    arrow(ax, 7.0, 3.1, 7.0, 2.35, "Hayır", RED)
    arrow(ax, 8.15, 3.65, 9.8, 4.9, "Evet", EMERALD)
    arrow(ax, 11.55, 4.55, 11.55, 4.0)
    arrow(ax, 11.55, 3.3, 11.55, 2.75)
    arrow(ax, 5.25, 2.0, 4.2, 1.5, "", RED)
    arrow(ax, 9.8, 2.4, 4.2, 1.4, "", EMERALD)
    arrow(ax, 2.45, 1.05, 2.45, 0.88)

    plt.tight_layout()
    plt.savefig(os.path.join(OUT_DIR, "03_UML_Activity_Diagram.png"), dpi=220)
    plt.close(fig)


def make_sequence_diagram():
    fig, ax = plt.subplots(figsize=(14.5, 8.5), dpi=220)
    ax.set_xlim(0, 14.5)
    ax.set_ylim(0, 8.5)
    ax.axis("off")
    ax.set_title("Treadix — UML Sıralama Diyagramı (Sequence Diagram — Satış Onayı ve PDF Üretimi)", fontsize=13.5, fontweight="bold", color=SLATE, pad=12)

    actors = [
        (1.2, "Kullanıcı", BLUE),
        (3.7, "SalesDocumentView", BLUE),
        (6.4, "DocumentWorkflowService", EMERALD),
        (9.1, "StockEngine", EMERALD),
        (11.6, "TreadixDbContext", SLATE),
        (13.5, "PdfGenerator", AMBER),
    ]
    for x, name, col in actors:
        ax.add_patch(FancyBboxPatch((x - 1.05, 7.45), 2.1, 0.6, boxstyle="round,pad=0.02,rounding_size=0.08",
                                    facecolor=col, edgecolor=col, zorder=3))
        ax.text(x, 7.75, name, color="white", fontsize=8.5, fontweight="bold", ha="center", va="center", zorder=4)
        ax.plot([x, x], [0.5, 7.45], color=BORDER, lw=1.4, linestyle="--", zorder=1)

    msgs = [
        (1.2, 3.7, 6.8, "1. Satışı Onayla tıklar", BLUE, "-"),
        (3.7, 6.4, 6.1, "2. ConfirmSaleAsync(saleId, userId)", EMERALD, "-"),
        (6.4, 11.6, 5.4, "3. BeginTransactionAsync()", SLATE, "-"),
        (6.4, 9.1, 4.7, "4. ApplyMovementAsync(prodId, whId, -qty)", EMERALD, "-"),
        (9.1, 11.6, 4.0, "5. Stok kontrol + UPDATE stocks + INSERT stock_movements", SLATE, "-"),
        (11.6, 9.1, 3.35, "6. Yeni stok adedi / Yetersiz stok istisnası", MUTED, "--"),
        (6.4, 11.6, 2.7, "7. UPDATE sales (Confirmed) + UPDATE customers (Balance += Tutar)", SLATE, "-"),
        (6.4, 11.6, 2.05, "8. CommitAsync()", EMERALD, "-"),
        (6.4, 3.7, 1.45, "9. Onay tamamlandı (SalesConfirmedEvent)", EMERALD, "--"),
        (3.7, 13.5, 0.85, "10. GenerateCommercialDocumentPdf() -> Logolu PDF", AMBER, "-"),
    ]
    for x1, x2, y, label, col, ls in msgs:
        arrow(ax, x1, y, x2, y, label, col, "-|>", ls=ls)

    plt.tight_layout()
    plt.savefig(os.path.join(OUT_DIR, "04_UML_Sequence_Diagram.png"), dpi=220)
    plt.close(fig)


def make_communication_diagram():
    fig, ax = plt.subplots(figsize=(14, 8.2), dpi=220)
    ax.set_xlim(0, 14)
    ax.set_ylim(0, 8.2)
    ax.axis("off")
    ax.set_title("Treadix — UML Etkileşim / İletişim Diyagramı (Communication Diagram — Treadix AI Asistan)", fontsize=13.5, fontweight="bold", color=SLATE, pad=12)

    draw_box(ax, 0.4, 5.6, 2.8, 1.4, ":AiAssistantView", ["Kullanıcı sorusu alır", "Streaming yanıtı gösterir"], BLUE, BLUE_LIGHT)
    draw_box(ax, 5.2, 5.6, 3.4, 1.4, ":OllamaAiAssistantService", ["Timeout + CancellationToken", "NDJSON /api/chat akışı"], EMERALD, EMERALD_LIGHT)
    draw_box(ax, 10.4, 5.6, 3.2, 1.4, ":Yerel Ollama API", ["http://localhost:11434", "Model: qwen3.5:4b (Çevrimdışı)"], AMBER, AMBER_LIGHT)
    draw_box(ax, 5.2, 2.2, 3.4, 1.6, ":TreadixDataContextProvider", ["Prompt Injection Filtresi", "Salt Okunur Servis Toplayıcı"], EMERALD)
    draw_box(ax, 0.4, 1.8, 3.2, 1.5, ":AuthAndRbacService", ["Rol ve Yetki Kontrolü", "(Stock.*, Sales.*, Admin.*)"], RED, RED_LIGHT)
    draw_box(ax, 10.2, 1.8, 3.4, 1.8, ":Çekirdek Veri Servisleri", ["DashboardService", "ProductCatalogService", "FinancialLedgerService"], SLATE, SLATE_LIGHT)

    arrow(ax, 3.2, 6.45, 5.2, 6.45, "1: StreamReplyAsync(prompt, ctx)", BLUE)
    arrow(ax, 6.9, 5.6, 6.9, 3.8, "2: BuildAuthorizedReadOnlyContext()", EMERALD)
    arrow(ax, 5.2, 2.8, 3.6, 2.6, "3: HasPermission(session)", RED)
    arrow(ax, 8.6, 2.8, 10.2, 2.8, "4: Salt okunur özet sorguları", SLATE)
    arrow(ax, 8.6, 6.45, 10.4, 6.45, "5: POST /api/chat (System + Gerçek Veri)", AMBER)
    arrow(ax, 10.4, 5.95, 8.6, 5.95, "6: Streaming token chunks", AMBER, ls="--")
    arrow(ax, 5.2, 5.95, 3.2, 5.95, "7: IAsyncEnumerable<string>", BLUE, ls="--")

    plt.tight_layout()
    plt.savefig(os.path.join(OUT_DIR, "05_UML_Communication_Diagram.png"), dpi=220)
    plt.close(fig)


def make_er_diagrams():
    # 06_ER_Genel_Mimari.png (All 23 tables grouped cleanly by module)
    fig, ax = plt.subplots(figsize=(15, 9), dpi=220)
    ax.set_xlim(0, 15)
    ax.set_ylim(0, 9)
    ax.axis("off")
    ax.set_title("Treadix — Genel Veritabanı ER Mimarisi (23 Tablo — Modül Bazlı İlişki Özeti)", fontsize=14, fontweight="bold", color=SLATE, pad=12)

    draw_box(ax, 0.4, 5.3, 4.2, 3.0, "1. Güvenlik ve Yetkilendirme (5 Tablo)",
             ["• roles (id PK, name UNIQUE)", "• permissions (id PK, code UNIQUE)", "• role_permissions (role_id, permission_id PK/FK)",
              "• users (id PK, role_id FK, username, hash, salt)", "• audit_logs (id PK, user_id, category, action, json)"],
             header_color=RED, bg=RED_LIGHT)
    draw_box(ax, 5.3, 5.3, 4.4, 3.0, "2. Ana Veri ve Ürün Kataloğu (8 Tablo)",
             ["• brands, seasons, patterns (brand_id, season_id FK)", "• warehouses (id PK, code UNIQUE, is_default)",
              "• suppliers, customers (tax_number UNIQUE, balance)", "• products (width, height, radius, dot, prices, vat)",
              "• product_barcodes (product_id FK, barcode UNIQUE)"],
             header_color=EMERALD, bg=EMERALD_LIGHT)
    draw_box(ax, 10.3, 5.3, 4.3, 3.0, "3. Sistem ve Lisans (1 Tablo)",
             ["• system_licenses (id PK, license_key UNIQUE,", "  license_type, status, hardware_id)", "",
              "Not: Akademik demo modunda yerel SQLite,", "üretim/entegrasyon modunda PostgreSQL 16 kullanılır."],
             header_color=SLATE, bg=SLATE_LIGHT)

    draw_box(ax, 0.4, 0.8, 6.8, 3.4, "4. Ticari Belgeler: Satış ve Satın Alma (4 Tablo)",
             ["• sales (id PK, customer_id FK, warehouse_id FK, user_id FK, status, sold_at)",
              "• sale_items (id PK, sale_id FK, product_id FK, qty, unit_price, discount, vat)",
              "• purchase_orders (id PK, supplier_id FK, warehouse_id FK, user_id FK, status)",
              "• purchase_order_items (id PK, purchase_order_id FK, product_id FK, qty, price)"],
             header_color=BLUE, bg=BLUE_LIGHT)
    draw_box(ax, 7.8, 0.8, 6.8, 3.4, "5. Stok, Transfer ve Fiziksel Sayım (5 Tablo)",
             ["• stocks (id PK, product_id FK, warehouse_id FK [UNIQUE], quantity)",
              "• stock_movements (id PK, product_id, warehouse_id, user_id, type, qty, ref_ids)",
              "• transfers & transfer_items (source_wh_id FK, dest_wh_id FK, status)",
              "• inventory_counts & inventory_count_items (current_qty, counted_qty)"],
             header_color=AMBER, bg=AMBER_LIGHT)

    arrow(ax, 4.6, 6.8, 5.3, 6.8, "user_id", MUTED)
    arrow(ax, 6.8, 5.3, 4.2, 4.2, "1 : N (product/customer/supplier)", EMERALD)
    arrow(ax, 8.2, 5.3, 10.5, 4.2, "1 : N (product/warehouse)", EMERALD)
    arrow(ax, 7.2, 2.5, 7.8, 2.5, "transaction stok hareketi", AMBER)

    plt.tight_layout()
    plt.savefig(os.path.join(OUT_DIR, "06_ER_Genel_Mimari.png"), dpi=220)
    plt.close(fig)

    # 06b_ER_Stok_ve_Operasyonlar.png (Detailed Entity-Attribute ER)
    fig, ax = plt.subplots(figsize=(15, 9.2), dpi=220)
    ax.set_xlim(0, 15)
    ax.set_ylim(0, 9.2)
    ax.axis("off")
    ax.set_title("Treadix — Ayrıntılı ER Diyagramı (Ürün, Stok, Satış, Alış ve Cari Tabloları)", fontsize=14, fontweight="bold", color=SLATE, pad=12)

    draw_box(ax, 0.4, 5.6, 3.5, 3.0, "products",
             ["PK id : bigint", "UQ code : varchar(64)", "FK brand_id / pattern_id / season_id",
              "width, height, radius, dot", "purchase_price : numeric(15,4)", "sale_price : numeric(15,4)", "minimum_stock : int"], EMERALD)
    draw_box(ax, 4.8, 6.3, 3.1, 2.2, "stocks",
             ["PK id : bigint", "FK product_id (UQ)", "FK warehouse_id (UQ)", "quantity : int", "updated_at : timestamptz"], AMBER)
    draw_box(ax, 8.8, 6.3, 3.1, 2.2, "warehouses",
             ["PK id : bigint", "UQ code : varchar(32)", "UQ name : varchar(128)", "is_default : bool", "active : bool"], SLATE)
    draw_box(ax, 12.2, 6.3, 2.5, 2.2, "product_barcodes",
             ["PK id : bigint", "FK product_id", "UQ barcode : varchar(128)"], EMERALD)

    draw_box(ax, 0.4, 1.0, 3.6, 3.2, "sales & sale_items",
             ["PK sales.id : bigint", "FK customer_id / warehouse_id / user_id", "status : Pending|Confirmed|Cancelled",
              "--- sale_items ---", "FK sale_id, product_id (UQ)", "quantity, unit_price, discount, vat"], BLUE)
    draw_box(ax, 4.8, 1.0, 3.4, 3.2, "customers",
             ["PK id : bigint", "UQ tax_number : varchar(11)", "name : varchar(128)",
              "balance : numeric(15,2)", "phone, email, address", "active : bool"], BLUE)
    draw_box(ax, 9.0, 1.0, 5.6, 3.2, "stock_movements (Tek Hareket Defteri)",
             ["PK id : bigint", "FK product_id, warehouse_id, user_id",
              "FK purchase_order_id, sale_id, transfer_id, inventory_count_id",
              "movement_type : Purchase|Sale|TransferIn|TransferOut|Adjustment|Return",
              "quantity : int (+/-)  |  moved_at : timestamptz"], AMBER, AMBER_LIGHT)

    arrow(ax, 3.9, 7.4, 4.8, 7.4, "1 : N", EMERALD)
    arrow(ax, 8.8, 7.4, 7.9, 7.4, "1 : N", SLATE)
    arrow(ax, 2.2, 5.6, 2.2, 4.2, "1 : N", BLUE)
    arrow(ax, 4.8, 2.6, 4.0, 2.6, "1 : N", BLUE)
    arrow(ax, 6.35, 6.3, 10.5, 4.2, "hareket kaydı", AMBER)
    arrow(ax, 10.3, 6.3, 11.8, 4.2, "1 : N", SLATE)

    plt.tight_layout()
    plt.savefig(os.path.join(OUT_DIR, "06b_ER_Stok_ve_Operasyonlar.png"), dpi=220)
    plt.close(fig)


def make_gantt_diagram():
    fig, ax = plt.subplots(figsize=(14, 7.5), dpi=220)
    tasks = [
        ("1. Analiz, Mimari ve Çekirdek Domain (M01-M02)", 0, 4, EMERALD, "Gerçekleşen"),
        ("2. Veritabanı (23 Tablo), EF Core & Servisler (M03)", 3, 5, EMERALD, "Gerçekleşen"),
        ("3. Raporlama (PDF/Excel), Donanım & Yedekleme (M04)", 7, 4, EMERALD, "Gerçekleşen"),
        ("4. PostgreSQL 16 Docker & 58 Test (v0.5.0) (M05)", 10, 4, EMERALD, "Gerçekleşen"),
        ("5. DevExpress Ana Kabuk ve Tema Sistemi (M06B)", 14, 2, BLUE, "Gerçekleşen"),
        ("6. Ürün, Stok, Depo, Transfer, Ana Veri UI (M07)", 15, 2, BLUE, "Gerçekleşen"),
        ("7. Satış, Alış, Cari Hesap & Dashboard UI (M08-M09)", 16, 2, BLUE, "Gerçekleşen"),
        ("8. Giriş, RBAC, Ayarlar & Treadix AI Ollama (M10-10B)", 17, 2, AMBER, "Gerçekleşen"),
        ("9. Testler (73 Test), Diyagramlar, Rapor & Paketleme (M11-12)", 18, 3, AMBER, "Gerçekleşen"),
        ("10. Final Kontrol ve Akademik Sunum (30 Aralık 2026)", 21, 7, SLATE, "Planlanan"),
    ]

    y_pos = list(range(len(tasks) - 1, -1, -1))
    for i, (label, start, dur, col, status) in enumerate(tasks):
        y = y_pos[i]
        hatch = "///" if status == "Planlanan" else None
        ax.barh(y, dur, left=start, height=0.58, color=col, alpha=0.88 if status == "Gerçekleşen" else 0.45,
                edgecolor=SLATE, hatch=hatch, linewidth=1.0)
        ax.text(start + dur + 0.25, y, f"{status}", va="center", fontsize=8.5, color=col, fontweight="bold")

    ax.set_yticks(y_pos)
    ax.set_yticklabels([t[0] for t in tasks], fontsize=9.2, color=TEXT)
    ax.set_xlim(0, 30)
    ticks = [0, 5, 10, 14, 18, 21, 28]
    tick_labels = ["02 Ara", "07 Ara", "12 Ara", "16 Ara", "20 Ara", "23 Ara", "30 Ara\n(Sunum)"]
    ax.set_xticks(ticks)
    ax.set_xticklabels(tick_labels, fontsize=9, fontweight="bold", color=SLATE)
    ax.axvline(21, color=RED, linestyle="--", linewidth=1.4)
    ax.text(21.2, 9.3, "23 Aralık (Teslim Hazır)", color=RED, fontsize=8.5, fontweight="bold")
    ax.grid(axis="x", linestyle=":", alpha=0.6)
    ax.spines["top"].set_visible(False)
    ax.spines["right"].set_visible(False)
    ax.set_title("Treadix — Gantt İş Akış Diyagramı (Aralık 2026 — Gerçekleşen vs Planlanan)", fontsize=13.5, fontweight="bold", color=SLATE, pad=12)

    plt.tight_layout()
    plt.savefig(os.path.join(OUT_DIR, "07_Gantt_Is_Akis_Diyagrami.png"), dpi=220)
    plt.close(fig)


def make_architecture_diagram():
    fig, ax = plt.subplots(figsize=(14, 8), dpi=220)
    ax.set_xlim(0, 14)
    ax.set_ylim(0, 8)
    ax.axis("off")
    ax.set_title("Treadix — Katmanlı Sistem Mimarisi (.NET 10 LTS + DevExpress 26.2.3 + Yerel Ollama)", fontsize=13.5, fontweight="bold", color=SLATE, pad=12)

    draw_box(ax, 0.5, 6.0, 13.0, 1.4, "Sunum Katmanı (Treadix.Desktop.DevExpress — WinForms + DevExpress 26.2.3)",
             ["FluentDesignForm | AccordionControl | NavigationFrame | WXI & WXI Darkness | GridControl | ChartControl | AlertControl",
              "13 Gerçek Modül Ekranı + LoginForm (İş mantığı içermez; yalnızca DI üzerinden servisleri çağırır)"], BLUE, BLUE_LIGHT)

    draw_box(ax, 0.5, 4.0, 6.2, 1.5, "Uygulama & Doğrulama (Treadix.Application)",
             ["FluentValidation (ProductValidator, CustomerValidator, SupplierValidator)",
              "DTO Sözleşmeleri (PagedResult<T>, UserSessionDto, BulkImportReport)"], EMERALD, EMERALD_LIGHT)
    draw_box(ax, 7.3, 4.0, 6.2, 1.5, "Yapay Zekâ Katmanı (Treadix.AI — Salt Okunur)",
             ["IAiAssistantService / OllamaAiAssistantService (Streaming + Timeout + İptal)",
              "TreadixDataContextProvider (RBAC + Prompt Injection Engeli) + ChatHistoryRepository"], AMBER, AMBER_LIGHT)

    draw_box(ax, 0.5, 2.1, 4.1, 1.4, "Domain Çekirdeği (Treadix.Domain)",
             ["23 Varlık | TireSizeParser | DotCodeParser", "FinancialCalculator (decimal) | 19 DomainEvent"], SLATE, SLATE_LIGHT)
    draw_box(ax, 4.9, 2.1, 4.2, 1.4, "Altyapı Servisleri (Treadix.Infrastructure)",
             ["TreadixDbContext | StockEngine | WorkflowService", "ProductCatalog | FinancialLedger | AuthAndRbac"], EMERALD, EMERALD_LIGHT)
    draw_box(ax, 9.4, 2.1, 4.1, 1.4, "Rapor, Donanım, Güvenlik, Yedek",
             ["PDFsharp/MigraDoc | ClosedXML | CsvHelper", "ZPL/EPL/ESC-POS | PBKDF2 | AES-256-GCM"], RED, RED_LIGHT)

    draw_box(ax, 0.5, 0.35, 4.1, 1.2, "SQLite (Akademik Demo)", ["%LOCALAPPDATA%\\Treadix\\data\\treadix_demo.db", "Çevrimdışı tek tıkla çalışır"], SLATE)
    draw_box(ax, 4.9, 0.35, 4.2, 1.2, "PostgreSQL 16 (Üretim/Docker)", ["Npgsql + EF Core | Serializable Transaction", "23 Tablo + UNIQUE/FK Kısıtları"], BLUE)
    draw_box(ax, 9.4, 0.35, 4.1, 1.2, "Yerel Ollama (localhost:11434)", ["qwen3.5:4b Yerel LLM (0 TL / Çevrimdışı)", "Kapalıyken diğer modüller etkilenmez"], AMBER)

    arrow(ax, 3.6, 6.0, 3.6, 5.5, "", BLUE)
    arrow(ax, 10.4, 6.0, 10.4, 5.5, "", AMBER)
    arrow(ax, 7.0, 4.0, 7.0, 3.5, "", EMERALD)
    # Route AI -> Ollama cleanly around the right margin without crossing the red box
    ax.plot([13.5, 13.8, 13.8, 13.5], [4.75, 4.75, 0.95, 0.95], color=AMBER, lw=1.5, linestyle="--", zorder=6)
    arrow(ax, 13.7, 0.95, 13.5, 0.95, "", AMBER, ls="--")
    arrow(ax, 6.0, 2.1, 2.5, 1.55, "", SLATE)
    arrow(ax, 7.0, 2.1, 7.0, 1.55, "", BLUE)

    plt.tight_layout()
    plt.savefig(os.path.join(OUT_DIR, "08_Sistem_Mimarisi.png"), dpi=220)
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
    print("Generated 9 diagrams in", OUT_DIR)
