using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Treadix.Desktop.DevExpress.Services;
using Treadix.Domain.Enums;
using Treadix.Domain.Finance;
using Treadix.Infrastructure.Database;
using Treadix.Infrastructure.Services;

namespace Treadix.Desktop.DevExpress.Views.Dashboard;

/// <summary>
/// Treadix B (Automotive Operations) Genel Bakış Panosu:
/// Hızlı işlem çubuğu, 6 otomotiv KPI kartı, 3 grafik (7 günlük satış/alış trendi,
/// marka dağılımı, depo stokları) ve 2 iş listesi (kritik stok, son ticari işlemler).
/// Tüm değerler gerçek Treadix servislerinden ve rol yetkilerine uygun olarak okunur.
/// </summary>
public sealed class DashboardView : BaseModuleControl
{
    private readonly TableLayoutPanel _kpiGrid;
    private readonly List<PanelControl> _kpiCards = [];
    private readonly List<(PictureEdit Icon, string IconKey)> _kpiIcons = [];
    private readonly List<LabelControl> _kpiTitleLabels = [];
    private readonly List<LabelControl> _kpiSubLabels = [];
    private readonly List<PanelControl> _surfaceCards = [];

    private readonly LabelControl _kpiTotalTiresVal = new();
    private readonly LabelControl _kpiTotalTiresSub = new();
    private readonly LabelControl _kpiStockValueVal = new();
    private readonly LabelControl _kpiStockValueSub = new();
    private readonly LabelControl _kpiCriticalVal = new();
    private readonly LabelControl _kpiCriticalSub = new();
    private readonly LabelControl _kpiSalesVal = new();
    private readonly LabelControl _kpiSalesSub = new();
    private readonly LabelControl _kpiReceivablesVal = new();
    private readonly LabelControl _kpiReceivablesSub = new();
    private readonly LabelControl _kpiProfitVal = new();
    private readonly LabelControl _kpiProfitSub = new();

    private readonly ChartControl _chartTrend = new();
    private readonly ChartControl _chartBrands = new();
    private readonly ChartControl _chartWarehouses = new();

    private readonly GridControl _gridCritical = new();
    private readonly GridView _viewCritical = new();
    private readonly GridControl _gridRecent = new();
    private readonly GridView _viewRecent = new();

    private readonly SimpleButton _btnNewSale;
    private readonly SimpleButton _btnNewPurchase;
    private readonly SimpleButton _btnNewProduct;
    private readonly SimpleButton _btnTransfer;
    private readonly SimpleButton _btnCount;
    private readonly SimpleButton _btnAi;

    private DashboardSummary? _lastSummary;
    private ExtendedDashboardAnalytics? _lastExt;
    private bool _lastCanSales;
    private bool _lastCanPurchase;
    private bool _lastCanStock;

    public event EventHandler<string>? NavigateRequested;

    public override string ModuleTitle => "Genel Bakış";
    public override string ModuleSubtitle => "Toplam lastik stoğu, satış/alış trendi, marka payı, depo dağılımı ve kritik seviye takibi";

    public DashboardView(
        IServiceScopeFactory scopeFactory,
        AppSessionContext session,
        UiNotificationService notifications,
        DevExpressThemeManager themeManager)
        : base(scopeFactory, session, notifications, themeManager)
    {
        Padding = new Padding(14, 8, 14, 10);

        var rootTable = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Color.Transparent
        };
        rootTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));   // Hızlı işlemler
        rootTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 114));  // 6 KPI kartı (1366x768'de kesilmez)
        rootTable.RowStyles.Add(new RowStyle(SizeType.Percent, 50));    // 3 Grafik
        rootTable.RowStyles.Add(new RowStyle(SizeType.Percent, 50));    // 2 İş listesi

        // ── 1. Hızlı İşlem Çubuğu ───────────────────────────────────────
        var quickBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 2, 0, 2),
            Margin = new Padding(0, 0, 0, 6),
            BackColor = Color.Transparent
        };

        _btnNewSale = TreadixButtonStyles.CreateButton("Yeni Satış (F2)", ButtonVariant.Primary, (_, _) => NavigateRequested?.Invoke(this, "new-sale"), "plus", 132, "Yeni satış belgesi oluştur (F2)");
        _btnNewPurchase = TreadixButtonStyles.CreateButton("Yeni Alış (F3)", ButtonVariant.Purchase, (_, _) => NavigateRequested?.Invoke(this, "new-purchase"), "purchase", 126, "Yeni alış belgesi oluştur (F3)");
        _btnNewProduct = TreadixButtonStyles.CreateButton("Lastik Ekle (F4)", ButtonVariant.Secondary, (_, _) => NavigateRequested?.Invoke(this, "new-product"), "tire", 132, "Kataloğa yeni lastik ekle (F4)");
        _btnTransfer = TreadixButtonStyles.CreateButton("Transfer", ButtonVariant.Secondary, (_, _) => NavigateRequested?.Invoke(this, "warehouses"), "transfer", 104, "Depolar arası stok transferi");
        _btnCount = TreadixButtonStyles.CreateButton("Sayım", ButtonVariant.Secondary, (_, _) => NavigateRequested?.Invoke(this, "inventory"), "count", 96, "Fiziksel stok sayımı");
        _btnAi = TreadixButtonStyles.CreateButton("Asistana Sor (F6)", ButtonVariant.Ghost, (_, _) => NavigateRequested?.Invoke(this, "ai"), "assistant", 138, "Treadix yerel AI asistanı aç (F6)");

        quickBar.Controls.AddRange(new Control[] { _btnNewSale, _btnNewPurchase, _btnNewProduct, _btnTransfer, _btnCount, _btnAi });

        // ── 2. Altı Otomotiv KPI Kartı ──────────────────────────────────
        _kpiGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 6,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 10),
            BackColor = Color.Transparent
        };
        for (var i = 0; i < 6; i++)
            _kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 6f));

        _kpiGrid.Controls.Add(CreateKpiCard("Toplam lastik", "tire", _kpiTotalTiresVal, _kpiTotalTiresSub, "products"), 0, 0);
        _kpiGrid.Controls.Add(CreateKpiCard("Stok değeri", "coins", _kpiStockValueVal, _kpiStockValueSub, "stock"), 1, 0);
        _kpiGrid.Controls.Add(CreateKpiCard("Kritik stok", "alert", _kpiCriticalVal, _kpiCriticalSub, "stock"), 2, 0);
        _kpiGrid.Controls.Add(CreateKpiCard("Günlük satış", "receipt", _kpiSalesVal, _kpiSalesSub, "sales"), 3, 0);
        _kpiGrid.Controls.Add(CreateKpiCard("Açık alacaklar", "wallet", _kpiReceivablesVal, _kpiReceivablesSub, "finance"), 4, 0);
        _kpiGrid.Controls.Add(CreateKpiCard("Brüt kâr", "trend", _kpiProfitVal, _kpiProfitSub, "finance"), 5, 0);

        // ── 3. Üç Grafik Satırı (7 Gün Trend | Marka Dağılımı | Depo Stokları) ──
        var chartGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 10),
            BackColor = Color.Transparent
        };
        chartGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        chartGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26));
        chartGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));

        _chartTrend.Dock = DockStyle.Fill;
        _chartTrend.BorderOptions.Visibility = DefaultBoolean.False;
        _chartBrands.Dock = DockStyle.Fill;
        _chartBrands.BorderOptions.Visibility = DefaultBoolean.False;
        _chartWarehouses.Dock = DockStyle.Fill;
        _chartWarehouses.BorderOptions.Visibility = DefaultBoolean.False;

        chartGrid.Controls.Add(CreateChartCard("Satış ve Alış Trendi (Son 7 Gün · ₺)", _chartTrend, new Padding(0, 0, 8, 0)), 0, 0);
        chartGrid.Controls.Add(CreateChartCard("Marka Dağılımı (Satış Payı)", _chartBrands, new Padding(0, 0, 8, 0)), 1, 0);
        chartGrid.Controls.Add(CreateChartCard("Depo Stokları (Adet)", _chartWarehouses, Padding.Empty), 2, 0);

        // ── 4. Alt İş Listeleri (Kritik Stok | Son Ticari İşlemler) ──
        var bottomGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        bottomGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
        bottomGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));

        GridStyleHelper.ConfigureEnterpriseGrid(_gridCritical, _viewCritical, editable: false, emptyText: "Kritik seviyenin altında stok bulunmuyor.");
        _viewCritical.RowHeight = 32;
        _viewCritical.RowCellStyle += OnCriticalCellStyle;
        _viewCritical.CustomColumnDisplayText += OnCriticalDisplayText;
        _viewCritical.DoubleClick += (_, _) => NavigateRequested?.Invoke(this, "stock");

        GridStyleHelper.ConfigureEnterpriseGrid(_gridRecent, _viewRecent, editable: false, emptyText: "Henüz kayıtlı ticari belge bulunmuyor.");
        _viewRecent.RowHeight = 32;
        _viewRecent.RowCellStyle += OnRecentCellStyle;
        _viewRecent.DoubleClick += (_, _) =>
        {
            var kind = _viewRecent.GetFocusedRowCellValue("Islem")?.ToString() ?? string.Empty;
            NavigateRequested?.Invoke(this, kind.Contains("Alış", StringComparison.OrdinalIgnoreCase) ? "purchases" : "sales");
        };

        bottomGrid.Controls.Add(CreateTableCard("Kritik Stok · Acil Tedarik", _gridCritical, "Tümünü Gör", () => NavigateRequested?.Invoke(this, "stock"), new Padding(0, 0, 8, 0)), 0, 0);
        bottomGrid.Controls.Add(CreateTableCard("Son Ticari İşlemler", _gridRecent, "Satışlar", () => NavigateRequested?.Invoke(this, "sales"), Padding.Empty), 1, 0);

        rootTable.Controls.Add(quickBar, 0, 0);
        rootTable.Controls.Add(_kpiGrid, 0, 1);
        rootTable.Controls.Add(chartGrid, 0, 2);
        rootTable.Controls.Add(bottomGrid, 0, 3);

        Controls.Add(rootTable);
        ApplySurfaceTheme();
    }

    private PanelControl CreateKpiCard(string caption, string iconKey, LabelControl valueLabel, LabelControl subLabel, string navTarget)
    {
        var card = new PanelControl
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 8, 0),
            BorderStyle = BorderStyles.Simple,
            Padding = new Padding(12, 10, 10, 8),
            Cursor = Cursors.Hand
        };

        var topRow = new Panel { Dock = DockStyle.Top, Height = 20, BackColor = Color.Transparent };
        var pic = new PictureEdit
        {
            Size = new Size(16, 16),
            Location = new Point(0, 2),
            Properties =
            {
                BorderStyle = BorderStyles.NoBorder,
                ShowMenu = false,
                ReadOnly = true,
                SizeMode = PictureSizeMode.Zoom
            }
        };
        pic.BackColor = Color.Transparent;

        var lblCap = new LabelControl
        {
            Text = caption,
            Location = new Point(22, 1),
            AutoSizeMode = LabelAutoSizeMode.Default,
            Font = new Font("Segoe UI", 8.6f, FontStyle.Regular)
        };
        topRow.Controls.Add(pic);
        topRow.Controls.Add(lblCap);

        valueLabel.Text = "—";
        valueLabel.Dock = DockStyle.Fill;
        valueLabel.AutoSizeMode = LabelAutoSizeMode.None;
        valueLabel.Font = new Font("Segoe UI", 16f, FontStyle.Bold);
        valueLabel.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        valueLabel.Appearance.TextOptions.Trimming = Trimming.EllipsisCharacter;

        subLabel.Text = string.Empty;
        subLabel.Dock = DockStyle.Bottom;
        subLabel.Height = 18;
        subLabel.AutoSizeMode = LabelAutoSizeMode.None;
        subLabel.Font = new Font("Segoe UI", 8.0f, FontStyle.Regular);
        subLabel.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        subLabel.Appearance.TextOptions.Trimming = Trimming.EllipsisCharacter;

        card.Controls.Add(valueLabel);
        card.Controls.Add(topRow);
        card.Controls.Add(subLabel);

        void OnClick(object? s, EventArgs e) => NavigateRequested?.Invoke(this, navTarget);
        card.Click += OnClick;
        topRow.Click += OnClick;
        lblCap.Click += OnClick;
        valueLabel.Click += OnClick;
        subLabel.Click += OnClick;

        _kpiCards.Add(card);
        _kpiIcons.Add((pic, iconKey));
        _kpiTitleLabels.Add(lblCap);
        _kpiSubLabels.Add(subLabel);
        return card;
    }

    private PanelControl CreateChartCard(string title, ChartControl chart, Padding margin)
    {
        var card = new PanelControl
        {
            Dock = DockStyle.Fill,
            Margin = margin,
            BorderStyle = BorderStyles.Simple,
            Padding = new Padding(10, 8, 10, 6)
        };
        var lbl = new LabelControl
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 24,
            AutoSizeMode = LabelAutoSizeMode.None,
            Font = new Font("Segoe UI", 9.8f, FontStyle.Bold),
            Appearance = { TextOptions = { VAlignment = VertAlignment.Center } }
        };
        card.Controls.Add(chart);
        card.Controls.Add(lbl);
        _surfaceCards.Add(card);
        return card;
    }

    private PanelControl CreateTableCard(string title, GridControl grid, string linkText, Action onLink, Padding margin)
    {
        var card = new PanelControl
        {
            Dock = DockStyle.Fill,
            Margin = margin,
            BorderStyle = BorderStyles.Simple,
            Padding = new Padding(10, 6, 10, 8)
        };

        var header = new Panel { Dock = DockStyle.Top, Height = 30, BackColor = Color.Transparent };
        var lbl = new LabelControl
        {
            Text = title,
            Dock = DockStyle.Left,
            AutoSizeMode = LabelAutoSizeMode.Default,
            Font = new Font("Segoe UI", 9.8f, FontStyle.Bold),
            Padding = new Padding(0, 4, 0, 0)
        };
        var btnLink = TreadixButtonStyles.CreateButton(linkText, ButtonVariant.Ghost, (_, _) => onLink(), width: 88);
        btnLink.Dock = DockStyle.Right;
        btnLink.Height = 26;
        btnLink.Margin = Padding.Empty;

        header.Controls.Add(lbl);
        header.Controls.Add(btnLink);

        card.Controls.Add(grid);
        card.Controls.Add(header);
        _surfaceCards.Add(card);
        return card;
    }

    private void OnCriticalCellStyle(object sender, RowCellStyleEventArgs e)
    {
        if (e.Column.FieldName != "Adet" || e.CellValue is not int qty) return;
        GridStyleHelper.ApplyCriticalCellAppearance(e, isCritical: qty <= 3, isWarning: qty > 3);
    }

    private void OnCriticalDisplayText(object sender, global::DevExpress.XtraGrid.Views.Base.CustomColumnDisplayTextEventArgs e)
    {
        if (e.Column.FieldName == "Adet" && e.Value is int qty && qty <= 4)
        {
            e.DisplayText = $"! {qty} · Kritik";
        }
    }

    private void OnRecentCellStyle(object sender, RowCellStyleEventArgs e)
    {
        if (e.RowHandle < 0) return;
        if (e.Column.FieldName == "Islem" && e.CellValue is string kind)
        {
            e.Appearance.ForeColor = kind.Contains("Alış", StringComparison.OrdinalIgnoreCase)
                ? ThemeManager.AccentSecondary
                : ThemeManager.SalesChartColor;
            e.Appearance.Font = DevExpressThemeManager.UiButtonBoldFont;
            e.Appearance.Options.UseForeColor = true;
            e.Appearance.Options.UseFont = true;
        }
        else if (e.Column.FieldName == "Durum" && e.CellValue is string state)
        {
            if (state.Contains("Onay", StringComparison.OrdinalIgnoreCase))
            {
                e.Appearance.BackColor = ThemeManager.StatusSuccessBg;
                e.Appearance.ForeColor = ThemeManager.StatusSuccess;
            }
            else if (state.Contains("İptal", StringComparison.OrdinalIgnoreCase))
            {
                e.Appearance.BackColor = ThemeManager.StatusDangerBg;
                e.Appearance.ForeColor = ThemeManager.StatusDanger;
            }
            else
            {
                e.Appearance.BackColor = ThemeManager.StatusWarningBg;
                e.Appearance.ForeColor = ThemeManager.StatusWarning;
            }
            e.Appearance.Font = DevExpressThemeManager.UiSmallBoldFont;
            e.Appearance.Options.UseBackColor = true;
            e.Appearance.Options.UseForeColor = true;
            e.Appearance.Options.UseFont = true;
        }
    }

    public override async Task RefreshDataAsync(CancellationToken ct = default)
    {
        await RunSafeAsync(async token =>
        {
            using var scope = ScopeFactory.CreateScope();
            var dash = scope.ServiceProvider.GetRequiredService<DashboardService>();
            var db = scope.ServiceProvider.GetRequiredService<TreadixDbContext>();

            var summary = await dash.GetSummaryAsync(token);
            var ext = await dash.GetExtendedAnalyticsAsync(token);
            _lastSummary = summary;
            _lastExt = ext;

            // Gerçek Treadix RBAC yetki denetimi (Admin.*, Sales.*, Purchase.*, Stock.*, Warehouse.*)
            // Oturum yokken hiçbir zaman varsayılan yetki verilmez.
            // Stok değeri (alış maliyeti) Purchase.* veya Admin.*, Brüt kâr ise Sales.* + Purchase.* (veya Admin.*) gerektirir.
            var canSales = Session.HasPermission("Sales.*");
            var canPurchase = Session.HasPermission("Purchase.*");
            var canStock = Session.HasPermission("Stock.*");
            var canWarehouse = Session.HasPermission("Warehouse.*");
            var canStockArea = canStock || canWarehouse;
            var canStockValue = canPurchase;
            var canProfit = canSales && canPurchase;

            _lastCanSales = canSales;
            _lastCanPurchase = canPurchase;
            _lastCanStock = canStockArea;

            _btnNewSale.Enabled = canSales;
            _btnNewPurchase.Enabled = canPurchase;
            _btnNewProduct.Enabled = canStock;
            _btnTransfer.Enabled = canWarehouse;
            _btnCount.Enabled = canWarehouse;
            _btnAi.Enabled = Session.IsAuthenticated;

            // Gerçek envanter maliyet değeri (yalnızca Purchase.*/Admin.* yetkisinde sorgulanır)
            var inventoryCostValue = canStockValue
                ? await db.Stocks.AsNoTracking()
                    .Include(s => s.Product)
                    .Where(s => s.Product != null && s.Product.Active)
                    .SumAsync(s => (decimal?)s.Quantity * (s.Product!.PurchasePrice), token) ?? 0m
                : 0m;

            // 6 KPI Kartı
            _kpiTotalTiresVal.Text = canStockArea ? $"{summary.TotalStockUnits:N0}" : "Kısıtlı";
            _kpiTotalTiresSub.Text = canStockArea ? $"{summary.TotalProducts:N0} ürün · {summary.TotalWarehouses} depo" : "Yetki gerekli (Stock.*)";

            _kpiStockValueVal.Text = canStockValue ? $"₺{inventoryCostValue:N0}" : "Kısıtlı";
            _kpiStockValueSub.Text = canStockValue ? "Alış maliyetiyle" : "Yetki gerekli (Purchase.*)";

            _kpiCriticalVal.Text = canStockArea ? $"{summary.CriticalStockCount:N0}" : "Kısıtlı";
            _kpiCriticalVal.Appearance.ForeColor = canStockArea
                ? (summary.CriticalStockCount > 0 ? ThemeManager.StatusDanger : ThemeManager.StatusSuccess)
                : ThemeManager.TextMuted;
            _kpiCriticalVal.Appearance.Options.UseForeColor = true;
            _kpiCriticalSub.Text = canStockArea
                ? (summary.CriticalStockCount > 0 ? "Asgari seviye altı stok" : "Tüm stoklar dengeli")
                : "Yetki gerekli (Stock.*)";

            _kpiSalesVal.Text = canSales ? $"₺{summary.TodaySalesTotal:N0}" : "Kısıtlı";
            var prev = ext.PreviousCalendarMonthSalesTotal;
            var cur = ext.CalendarMonthSalesTotal;
            _kpiSalesSub.Text = canSales
                ? (prev > 0m ? $"Bu ay: ₺{cur:N0} ({((cur - prev) / prev * 100m):+0.#;-0.#;0}%)" : $"Bu ay: ₺{cur:N0}")
                : "Yetki gerekli (Sales.*)";

            _kpiReceivablesVal.Text = canSales ? $"₺{ext.TotalCustomerReceivables:N0}" : "Kısıtlı";
            _kpiReceivablesSub.Text = canSales ? $"{summary.TotalCustomers} müşteri bakiyesi" : "Yetki gerekli (Sales.*)";

            _kpiProfitVal.Text = canProfit ? $"₺{ext.CalendarMonthGrossProfit:N0}" : "Kısıtlı";
            _kpiProfitVal.Appearance.ForeColor = canProfit && ext.CalendarMonthGrossProfit >= 0m
                ? ThemeManager.StatusSuccess
                : ThemeManager.TextMuted;
            _kpiProfitVal.Appearance.Options.UseForeColor = true;
            _kpiProfitSub.Text = canProfit
                ? $"%{ext.CalendarMonthGrossMarginPercent:0.00} brüt marj"
                : "Yetki gerekli (Sales.* + Purchase.*)";

            // Grafikler
            RenderAllCharts();

            // Kritik Stok Tablosu (yetki kontrollü)
            _gridCritical.DataSource = canStockArea
                ? summary.CriticalItems.Select(c => new
                {
                    Lastik = $"{c.BrandName} · {c.Code}",
                    Ebat = c.TireSize,
                    MinStok = c.MinStock,
                    Adet = c.TotalQty
                }).ToList()
                : Array.Empty<object>();
            if (_viewCritical.Columns["Adet"] is { } cAdet) { cAdet.Width = 96; }
            if (_viewCritical.Columns["MinStok"] is { } cMin) { cMin.Width = 72; }

            // Son Ticari İşlemler (yalnızca yetkili olunan belge türleri)
            var latestSales = canSales
                ? await db.Sales.AsNoTracking()
                    .Include(s => s.Customer)
                    .Include(s => s.Items)
                    .OrderByDescending(s => s.SoldAt)
                    .Take(10)
                    .ToListAsync(token)
                : [];

            var latestPurchases = canPurchase
                ? await db.PurchaseOrders.AsNoTracking()
                    .Include(p => p.Supplier)
                    .Include(p => p.Items)
                    .OrderByDescending(p => p.OrderedAt)
                    .Take(10)
                    .ToListAsync(token)
                : [];

            var recentDocs = latestSales.Select(s => new
            {
                Date = s.SoldAt,
                BelgeNo = $"ST-{s.Id:0000}",
                Islem = "↗ Satış",
                Cari = s.Customer?.Name ?? "Perakende Müşteri",
                Toplam = FinancialCalculator.CalculateDocumentTotals(
                    s.Items.Select(i => FinancialCalculator.CalculateLine(i.Quantity, i.UnitPrice, i.DiscountRate, i.VatRate))).GrandTotal,
                Durum = FormatStatusBadge(s.Status)
            }).Concat(latestPurchases.Select(p => new
            {
                Date = p.OrderedAt,
                BelgeNo = $"AL-{p.Id:0000}",
                Islem = "↘ Alış",
                Cari = p.Supplier?.Name ?? "Tedarikçi",
                Toplam = FinancialCalculator.CalculateDocumentTotals(
                    p.Items.Select(i => FinancialCalculator.CalculateLine(i.Quantity, i.UnitPrice, i.DiscountRate, i.VatRate))).GrandTotal,
                Durum = FormatStatusBadge(p.Status)
            }))
            .OrderByDescending(x => x.Date)
            .Take(12)
            .Select(x => new { x.BelgeNo, x.Islem, x.Cari, x.Toplam, x.Durum })
            .ToList();

            _gridRecent.DataSource = recentDocs;
            GridStyleHelper.FormatCurrencyColumn(_viewRecent, "Toplam");
            if (_viewRecent.Columns["BelgeNo"] is { } cNo) { cNo.Width = 88; cNo.AppearanceCell.Font = DevExpressThemeManager.MonoFont; }
            if (_viewRecent.Columns["Islem"] is { } cIsl) cIsl.Width = 76;
            if (_viewRecent.Columns["Durum"] is { } cDur) cDur.Width = 98;
        });
    }

    private static string FormatStatusBadge(DocumentStatus status) => status switch
    {
        DocumentStatus.Confirmed or DocumentStatus.Received => "● Onaylandı",
        DocumentStatus.Cancelled => "● İptal",
        _ => "● Taslak"
    };

    private void RenderAllCharts()
    {
        if (_lastSummary is null || _lastExt is null) return;

        // 1. Satış & Alış 7 Günlük Çizgi Grafiği (Sales.* ve Purchase.* yetkilerine göre ayrı ayrı filtrelenir)
        _chartTrend.Series.Clear();
        _chartTrend.BackColor = ThemeManager.SurfacePanel;
        var hasSalesTrend = _lastCanSales && _lastSummary.WeeklySalesTrend.Any(p => p.SalesAmount > 0m);
        var hasPurchaseTrend = _lastCanPurchase && _lastSummary.WeeklySalesTrend.Any(p => p.PurchaseAmount > 0m);
        if ((_lastCanSales || _lastCanPurchase) && (hasSalesTrend || hasPurchaseTrend))
        {
            if (_lastCanSales)
            {
                var sSales = new Series("Satış", ViewType.Line);
                foreach (var pt in _lastSummary.WeeklySalesTrend)
                    sSales.Points.Add(new SeriesPoint(pt.Date.ToString("dd.MM"), (double)pt.SalesAmount));
                if (sSales.View is LineSeriesView sv)
                {
                    sv.Color = ThemeManager.SalesChartColor;
                    sv.LineStyle.Thickness = 2;
                    sv.MarkerVisibility = DefaultBoolean.True;
                    sv.LineMarkerOptions.Size = 7;
                }
                _chartTrend.Series.Add(sSales);
            }
            if (_lastCanPurchase)
            {
                var sPurch = new Series("Alış", ViewType.Line);
                foreach (var pt in _lastSummary.WeeklySalesTrend)
                    sPurch.Points.Add(new SeriesPoint(pt.Date.ToString("dd.MM"), (double)pt.PurchaseAmount));
                if (sPurch.View is LineSeriesView pv)
                {
                    pv.Color = ThemeManager.PurchaseChartColor;
                    pv.LineStyle.Thickness = 2;
                    pv.MarkerVisibility = DefaultBoolean.True;
                    pv.LineMarkerOptions.Size = 7;
                }
                _chartTrend.Series.Add(sPurch);
            }
            _chartTrend.Legend.Visibility = DefaultBoolean.True;
            _chartTrend.Legend.AlignmentHorizontal = LegendAlignmentHorizontal.Right;
            _chartTrend.Legend.AlignmentVertical = LegendAlignmentVertical.TopOutside;
            _chartTrend.Legend.Direction = LegendDirection.LeftToRight;
            _chartTrend.Legend.BackColor = Color.Transparent;
            _chartTrend.Legend.Border.Visibility = DefaultBoolean.False;
            _chartTrend.Legend.TextColor = ThemeManager.TextSecondary;

            if (_chartTrend.Diagram is XYDiagram diag)
            {
                diag.DefaultPane.BackColor = ThemeManager.SurfacePanel;
                diag.DefaultPane.BorderVisible = false;
                diag.AxisX.Visibility = DefaultBoolean.True;
                diag.AxisX.Label.Visible = true;
                diag.AxisX.Label.TextColor = ThemeManager.TextMuted;
                diag.AxisX.Label.Font = DevExpressThemeManager.UiSmallFont;
                diag.AxisX.Label.ResolveOverlappingOptions.AllowHide = false;
                diag.AxisX.QualitativeScaleOptions.AutoGrid = false;
                diag.AxisY.Label.TextColor = ThemeManager.TextMuted;
                diag.AxisY.Label.Font = DevExpressThemeManager.UiSmallFont;
                diag.AxisY.GridLines.Color = ThemeManager.BorderDefault;
                diag.AxisY.Label.TextPattern = "{V:N0}";
            }
        }
        else
        {
            _chartTrend.EmptyChartText.Text = (_lastCanSales || _lastCanPurchase)
                ? "Son 7 günde onaylı satış veya alış hareketi bulunmuyor."
                : "Satış veya alış trendi için yetki gerekli (Sales.* / Purchase.*).";
            _chartTrend.EmptyChartText.TextColor = ThemeManager.TextMuted;
        }

        // 2. Marka Dağılımı (Doughnut — RBAC korumalı)
        _chartBrands.Series.Clear();
        _chartBrands.BackColor = ThemeManager.SurfacePanel;
        if (_lastCanSales && _lastExt.BrandSales.Count > 0)
        {
            var sBrand = new Series("Marka", ViewType.Doughnut);
            var top4 = _lastExt.BrandSales.Take(4).ToList();
            var otherRev = _lastExt.BrandSales.Skip(4).Sum(b => b.Revenue);
            foreach (var b in top4)
                sBrand.Points.Add(new SeriesPoint(b.BrandName, (double)b.Revenue));
            if (otherRev > 0m)
                sBrand.Points.Add(new SeriesPoint("Diğer", (double)otherRev));

            sBrand.LabelsVisibility = DefaultBoolean.False;
            sBrand.LegendTextPattern = "{A}  {VP:P0}";
            if (sBrand.View is DoughnutSeriesView dv)
            {
                dv.HoleRadiusPercent = 58;
            }
            _chartBrands.Series.Add(sBrand);
            _chartBrands.Legend.Visibility = DefaultBoolean.True;
            _chartBrands.Legend.AlignmentHorizontal = LegendAlignmentHorizontal.RightOutside;
            _chartBrands.Legend.AlignmentVertical = LegendAlignmentVertical.Center;
            _chartBrands.Legend.BackColor = Color.Transparent;
            _chartBrands.Legend.Border.Visibility = DefaultBoolean.False;
            _chartBrands.Legend.TextColor = ThemeManager.TextSecondary;
        }
        else
        {
            _chartBrands.EmptyChartText.Text = _lastCanSales
                ? "Marka satış verisi yok."
                : "Marka dağılımı için yetki gerekli (Sales.*).";
            _chartBrands.EmptyChartText.TextColor = ThemeManager.TextMuted;
        }

        // 3. Depo Stokları (1366x768'de depo adları kesilmeden adetlerle birlikte görünür)
        _chartWarehouses.Series.Clear();
        _chartWarehouses.BackColor = ThemeManager.SurfacePanel;
        if (_lastCanStock && _lastExt.WarehouseStocks.Count > 0)
        {
            var sWh = new Series("Depo", ViewType.Bar);
            foreach (var w in _lastExt.WarehouseStocks.Take(6))
                sWh.Points.Add(new SeriesPoint(w.WarehouseName, w.TotalUnits));
            if (sWh.View is SideBySideBarSeriesView bv)
            {
                bv.Color = ThemeManager.IsDark ? Color.FromArgb(120, 152, 188) : Color.FromArgb(51, 78, 108);
                bv.BarWidth = 0.48;
            }
            sWh.LabelsVisibility = DefaultBoolean.True;
            sWh.Label.TextPattern = "{V:N0}";
            sWh.Label.TextColor = ThemeManager.TextPrimary;
            sWh.Label.Font = DevExpressThemeManager.UiSmallBoldFont;
            sWh.Label.Border.Visibility = DefaultBoolean.False;
            sWh.Label.BackColor = Color.Transparent;
            if (sWh.Label is SideBySideBarSeriesLabel barLbl)
            {
                barLbl.Position = BarSeriesLabelPosition.Top;
            }

            _chartWarehouses.Series.Add(sWh);
            _chartWarehouses.Legend.Visibility = DefaultBoolean.False;

            if (_chartWarehouses.Diagram is XYDiagram wDiag)
            {
                wDiag.Rotated = true;
                wDiag.DefaultPane.BackColor = ThemeManager.SurfacePanel;
                wDiag.DefaultPane.BorderVisible = false;
                wDiag.AxisX.Visibility = DefaultBoolean.True;
                wDiag.AxisX.Label.Visible = true;
                wDiag.AxisX.Label.TextColor = ThemeManager.TextPrimary;
                wDiag.AxisX.Label.Font = DevExpressThemeManager.UiSmallFont;
                wDiag.AxisX.Label.MaxWidth = 152;
                wDiag.AxisX.Label.ResolveOverlappingOptions.AllowHide = false;
                wDiag.AxisX.QualitativeScaleOptions.AutoGrid = false;
                wDiag.AxisY.Visibility = DefaultBoolean.False;
                wDiag.AxisY.GridLines.Visible = false;
                wDiag.AxisY.WholeRange.SideMarginsValue = 0.30;
            }
        }
        else
        {
            _chartWarehouses.EmptyChartText.Text = _lastCanStock
                ? "Depo stok verisi yok."
                : "Depo stokları için yetki gerekli (Stock.*).";
            _chartWarehouses.EmptyChartText.TextColor = ThemeManager.TextMuted;
        }
    }

    private void ApplySurfaceTheme()
    {
        BackColor = ThemeManager.SurfaceCanvas;

        foreach (var card in _kpiCards)
        {
            card.Appearance.BackColor = ThemeManager.SurfacePanel;
            card.Appearance.BorderColor = ThemeManager.BorderDefault;
            card.Appearance.Options.UseBackColor = true;
            card.Appearance.Options.UseBorderColor = true;
        }

        foreach (var (pic, iconKey) in _kpiIcons)
        {
            var color = iconKey switch
            {
                "alert" => ThemeManager.StatusDanger,
                "trend" => ThemeManager.StatusSuccess,
                "receipt" => ThemeManager.SalesChartColor,
                _ => ThemeManager.TextMuted
            };
            pic.SvgImage = BrandAssetProvider.GetIcon(iconKey, color);
        }

        foreach (var lbl in _kpiTitleLabels)
        {
            lbl.Appearance.ForeColor = ThemeManager.TextSecondary;
            lbl.Appearance.Options.UseForeColor = true;
        }

        foreach (var lbl in _kpiSubLabels)
        {
            lbl.Appearance.ForeColor = ThemeManager.IsDark ? Color.FromArgb(184, 199, 217) : ThemeManager.TextMuted;
            lbl.Appearance.Options.UseForeColor = true;
        }

        foreach (var valLbl in new[] { _kpiTotalTiresVal, _kpiStockValueVal, _kpiSalesVal, _kpiReceivablesVal })
        {
            valLbl.Appearance.ForeColor = ThemeManager.TextPrimary;
            valLbl.Appearance.Options.UseForeColor = true;
        }

        foreach (var card in _surfaceCards)
        {
            card.Appearance.BackColor = ThemeManager.SurfacePanel;
            card.Appearance.BorderColor = ThemeManager.BorderDefault;
            card.Appearance.Options.UseBackColor = true;
            card.Appearance.Options.UseBorderColor = true;
        }

        RenderAllCharts();
    }

    protected override void OnThemeChanged(bool isDark)
    {
        ApplySurfaceTheme();
        _viewCritical.RefreshData();
        _viewRecent.RefreshData();
    }
}
