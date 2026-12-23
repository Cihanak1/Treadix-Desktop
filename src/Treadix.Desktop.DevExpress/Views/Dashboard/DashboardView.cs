using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using Microsoft.Extensions.DependencyInjection;
using Treadix.Desktop.DevExpress.Services;
using Treadix.Infrastructure.Services;

namespace Treadix.Desktop.DevExpress.Views.Dashboard;

public sealed class DashboardView : BaseModuleControl
{
    private readonly LabelControl _kpiProductsVal = new();
    private readonly LabelControl _kpiProductsSub = new();
    private readonly LabelControl _kpiStockVal = new();
    private readonly LabelControl _kpiStockSub = new();
    private readonly LabelControl _kpiCriticalVal = new();
    private readonly LabelControl _kpiCriticalSub = new();
    private readonly LabelControl _kpiSalesVal = new();
    private readonly LabelControl _kpiSalesSub = new();
    private readonly LabelControl _kpiReceivablesVal = new();
    private readonly LabelControl _kpiReceivablesSub = new();
    private readonly LabelControl _kpiProfitVal = new();
    private readonly LabelControl _kpiProfitSub = new();

    private readonly ChartControl _chartTrend = new();
    private readonly ChartControl _chartDistribution = new();
    private readonly SimpleButton _btnDistBrand;
    private readonly SimpleButton _btnDistWarehouse;
    private readonly GridControl _gridCritical = new();
    private readonly GridView _viewCritical = new();
    private readonly GridControl _gridTopSizes = new();
    private readonly GridView _viewTopSizes = new();
    private readonly GridControl _gridActivity = new();
    private readonly GridView _viewActivity = new();

    private ExtendedDashboardAnalytics? _lastExt;
    private bool _showBrandDistribution = true;

    public event EventHandler<string>? NavigateRequested;

    public override string ModuleTitle => "Kontrol Paneli";
    public override string ModuleSubtitle => "Günlük satış, aylık kâr, depo stok dağılımı ve kritik seviye özeti";

    public DashboardView(
        IServiceScopeFactory scopeFactory,
        AppSessionContext session,
        UiNotificationService notifications,
        DevExpressThemeManager themeManager)
        : base(scopeFactory, session, notifications, themeManager)
    {
        Padding = new Padding(16, 10, 16, 10);

        var rootTable = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.Transparent
        };
        rootTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 104));
        rootTable.RowStyles.Add(new RowStyle(SizeType.Percent, 52));
        rootTable.RowStyles.Add(new RowStyle(SizeType.Percent, 48));

        // 1. KPI Strip (6 clean non-overlapping enterprise KPI cards)
        var kpiGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 6,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 10),
            BackColor = Color.Transparent
        };
        for (var i = 0; i < 6; i++)
            kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16.66f));

        kpiGrid.Controls.Add(CreateKpiCard("AKTİF ÜRÜN", _kpiProductsVal, _kpiProductsSub, Color.FromArgb(13, 122, 95)), 0, 0);
        kpiGrid.Controls.Add(CreateKpiCard("TOPLAM STOK", _kpiStockVal, _kpiStockSub, Color.FromArgb(37, 99, 235)), 1, 0);
        kpiGrid.Controls.Add(CreateKpiCard("KRİTİK STOK", _kpiCriticalVal, _kpiCriticalSub, Color.FromArgb(220, 38, 38)), 2, 0);
        kpiGrid.Controls.Add(CreateKpiCard("BUGÜNKÜ SATIŞ", _kpiSalesVal, _kpiSalesSub, Color.FromArgb(22, 163, 74)), 3, 0);
        kpiGrid.Controls.Add(CreateKpiCard("MÜŞTERİ ALACAKLARI", _kpiReceivablesVal, _kpiReceivablesSub, Color.FromArgb(217, 119, 6)), 4, 0);
        kpiGrid.Controls.Add(CreateKpiCard("BU AY BRÜT KÂR", _kpiProfitVal, _kpiProfitSub, Color.FromArgb(13, 122, 95)), 5, 0);

        // 2. Charts Row
        var chartGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 10),
            BackColor = Color.Transparent
        };
        chartGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        chartGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));

        var trendCard = new PanelControl { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 0), BorderStyle = BorderStyles.Simple, Padding = new Padding(6) };
        _chartTrend.Dock = DockStyle.Fill;
        _chartTrend.BorderOptions.Visibility = DefaultBoolean.False;
        _chartTrend.Titles.Add(new ChartTitle { Text = "Son 7 Günlük Satış ve Alış Trendi (₺)", Font = new Font("Segoe UI", 10f, FontStyle.Bold) });
        trendCard.Controls.Add(_chartTrend);

        var distCard = new PanelControl { Dock = DockStyle.Fill, Margin = new Padding(0), BorderStyle = BorderStyles.Simple, Padding = new Padding(6) };
        var distHeader = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 32, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Color.Transparent };
        _btnDistWarehouse = GridStyleHelper.CreateToolbarButton("Depo Stok", (_, _) => { _showBrandDistribution = false; RenderDistributionChart(); }, width: 92);
        _btnDistWarehouse.Height = 26;
        _btnDistBrand = GridStyleHelper.CreateToolbarButton("Marka Satış", (_, _) => { _showBrandDistribution = true; RenderDistributionChart(); }, primary: true, width: 98);
        _btnDistBrand.Height = 26;
        distHeader.Controls.Add(_btnDistWarehouse);
        distHeader.Controls.Add(_btnDistBrand);

        _chartDistribution.Dock = DockStyle.Fill;
        _chartDistribution.BorderOptions.Visibility = DefaultBoolean.False;
        distCard.Controls.Add(_chartDistribution);
        distCard.Controls.Add(distHeader);

        chartGrid.Controls.Add(trendCard, 0, 0);
        chartGrid.Controls.Add(distCard, 1, 0);

        // 3. Bottom Tables Row
        var bottomGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        bottomGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));
        bottomGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));

        var criticalBox = new GroupControl { Text = "Kritik Stok Uyarıları (Stok ekranına gitmek için çift tıklayın)", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 0), Padding = new Padding(6) };
        GridStyleHelper.ConfigureEnterpriseGrid(_gridCritical, _viewCritical);
        _viewCritical.RowCellStyle += OnCriticalCellStyle;
        _viewCritical.DoubleClick += (_, _) => NavigateRequested?.Invoke(this, "stock");
        criticalBox.Controls.Add(_gridCritical);

        var rightTabs = new XtraTabControl { Dock = DockStyle.Fill };
        var tabTop = new XtraTabPage { Text = "En Çok Satılan Ebatlar" };
        GridStyleHelper.ConfigureEnterpriseGrid(_gridTopSizes, _viewTopSizes);
        tabTop.Controls.Add(_gridTopSizes);

        var tabAct = new XtraTabPage { Text = "Son İşlemler" };
        GridStyleHelper.ConfigureEnterpriseGrid(_gridActivity, _viewActivity);
        tabAct.Controls.Add(_gridActivity);

        rightTabs.TabPages.Add(tabTop);
        rightTabs.TabPages.Add(tabAct);

        bottomGrid.Controls.Add(criticalBox, 0, 0);
        bottomGrid.Controls.Add(rightTabs, 1, 0);

        rootTable.Controls.Add(kpiGrid, 0, 0);
        rootTable.Controls.Add(chartGrid, 0, 1);
        rootTable.Controls.Add(bottomGrid, 0, 2);

        Controls.Add(rootTable);
    }

    private PanelControl CreateKpiCard(string caption, LabelControl valueLabel, LabelControl subLabel, Color accentBar)
    {
        var card = new PanelControl
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 8, 0),
            BorderStyle = BorderStyles.Simple,
            Padding = new Padding(0)
        };

        var stripe = new Panel { Dock = DockStyle.Left, Width = 5, BackColor = accentBar };
        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(12, 8, 10, 6),
            BackColor = Color.Transparent
        };
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));

        var lblCap = new LabelControl
        {
            Text = caption,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Font = new Font("Segoe UI", 8.2f, FontStyle.Bold),
            Appearance = { ForeColor = ThemeManager.TextMuted, TextOptions = { VAlignment = VertAlignment.Center } }
        };

        valueLabel.Text = "—";
        valueLabel.Dock = DockStyle.Fill;
        valueLabel.AutoSizeMode = LabelAutoSizeMode.None;
        valueLabel.Font = new Font("Consolas", 14.5f, FontStyle.Bold);
        valueLabel.Appearance.TextOptions.VAlignment = VertAlignment.Center;

        subLabel.Text = string.Empty;
        subLabel.Dock = DockStyle.Fill;
        subLabel.AutoSizeMode = LabelAutoSizeMode.None;
        subLabel.Font = new Font("Segoe UI", 8.0f, FontStyle.Regular);
        subLabel.Appearance.ForeColor = ThemeManager.TextMuted;
        subLabel.Appearance.TextOptions.VAlignment = VertAlignment.Center;

        content.Controls.Add(lblCap, 0, 0);
        content.Controls.Add(valueLabel, 0, 1);
        content.Controls.Add(subLabel, 0, 2);

        card.Controls.Add(content);
        card.Controls.Add(stripe);
        return card;
    }

    private void OnCriticalCellStyle(object sender, RowCellStyleEventArgs e)
    {
        if (e.Column.FieldName != "Mevcut" || e.CellValue is not int qty) return;
        e.Appearance.BackColor = qty <= 3 ? ThemeManager.StatusDangerBg : ThemeManager.StatusWarningBg;
        e.Appearance.ForeColor = qty <= 3 ? ThemeManager.StatusDanger : ThemeManager.StatusWarning;
        e.Appearance.Font = new Font("Consolas", 9.5f, FontStyle.Bold);
    }

    public override async Task RefreshDataAsync(CancellationToken ct = default)
    {
        await RunSafeAsync(async token =>
        {
            using var scope = ScopeFactory.CreateScope();
            var dash = scope.ServiceProvider.GetRequiredService<DashboardService>();

            var summary = await dash.GetSummaryAsync(token);
            var ext = await dash.GetExtendedAnalyticsAsync(token);
            _lastExt = ext;

            _kpiProductsVal.Text = $"{summary.TotalProducts:N0}";
            _kpiProductsSub.Text = $"{summary.TotalBrands} marka aktif";

            _kpiStockVal.Text = $"{summary.TotalStockUnits:N0} ad.";
            _kpiStockSub.Text = $"{summary.TotalWarehouses} depoda toplam";

            _kpiCriticalVal.Text = $"{summary.CriticalStockCount:N0} ürün";
            _kpiCriticalVal.Appearance.ForeColor = summary.CriticalStockCount > 0 ? ThemeManager.StatusDanger : ThemeManager.StatusSuccess;
            _kpiCriticalSub.Text = summary.CriticalStockCount > 0 ? "Acil tedarik gerekli" : "Tüm stoklar dengeli";

            _kpiSalesVal.Text = $"{summary.TodaySalesTotal:N0} ₺";
            var prev = ext.PreviousCalendarMonthSalesTotal;
            var cur = ext.CalendarMonthSalesTotal;
            _kpiSalesSub.Text = prev > 0m
                ? $"Bu ay: {cur:N0} ₺ ({((cur - prev) / prev * 100m):+0.#;-0.#;0}%)"
                : $"Bu ay: {cur:N0} ₺";

            _kpiReceivablesVal.Text = $"{ext.TotalCustomerReceivables:N0} ₺";
            _kpiReceivablesSub.Text = $"{summary.TotalCustomers} kayıtlı müşteri";

            _kpiProfitVal.Text = $"{ext.CalendarMonthGrossProfit:N0} ₺";
            _kpiProfitSub.Text = $"Brüt marj: %{ext.CalendarMonthGrossMarginPercent:0.0} (30g: {ext.MonthlyGrossProfit:N0} ₺)";

            // Trend Chart (Sales vs Purchases)
            _chartTrend.Series.Clear();
            var hasTrend = summary.WeeklySalesTrend.Any(p => p.SalesAmount > 0m || p.PurchaseAmount > 0m);
            if (hasTrend)
            {
                var sSales = new Series("Satış (₺)", ViewType.Bar);
                var sPurch = new Series("Alış (₺)", ViewType.Bar);
                foreach (var pt in summary.WeeklySalesTrend)
                {
                    sSales.Points.Add(new SeriesPoint(pt.Label, (double)pt.SalesAmount));
                    sPurch.Points.Add(new SeriesPoint(pt.Label, (double)pt.PurchaseAmount));
                }
                sSales.View.Color = Color.FromArgb(13, 122, 95);
                sPurch.View.Color = Color.FromArgb(59, 130, 246);
                _chartTrend.Series.Add(sSales);
                _chartTrend.Series.Add(sPurch);
                _chartTrend.Legend.Visibility = DefaultBoolean.True;
            }
            else
            {
                _chartTrend.EmptyChartText.Text = "Son 7 günde onaylı satış veya alış hareketi bulunmuyor.";
            }

            RenderDistributionChart();

            // Grids
            _gridCritical.DataSource = summary.CriticalItems.Select(c => new
            {
                SKU = c.Code,
                Marka = c.BrandName,
                Ebat = c.TireSize,
                Mevcut = c.TotalQty,
                MinStok = c.MinStock
            }).ToList();

            _gridTopSizes.DataSource = summary.TopTireSizes.Select(t => new
            {
                Ebat = t.TireSize,
                SatilanAdet = t.TotalQty,
                Ciro = t.TotalRevenue
            }).ToList();
            GridStyleHelper.FormatCurrencyColumn(_viewTopSizes, "Ciro");

            _gridActivity.DataSource = summary.RecentActivities.Select(a => new
            {
                Zaman = a.Timestamp.ToLocalTime().DateTime,
                Modul = a.Module,
                Islem = a.Action,
                Kullanici = a.Username
            }).ToList();
            GridStyleHelper.FormatDateColumn(_viewActivity, "Zaman");
        });
    }

    private void RenderDistributionChart()
    {
        if (_lastExt is null) return;
        _chartDistribution.Series.Clear();
        _chartDistribution.Titles.Clear();

        if (_showBrandDistribution && _lastExt.BrandSales.Count > 0)
        {
            _chartDistribution.Titles.Add(new ChartTitle { Text = "Marka Bazlı Satış Dağılımı (Son 30 Gün)", Font = new Font("Segoe UI", 10f, FontStyle.Bold) });
            var sBrand = new Series("Marka Satış (₺)", ViewType.Doughnut);
            foreach (var b in _lastExt.BrandSales.Take(6))
                sBrand.Points.Add(new SeriesPoint(b.BrandName, (double)b.Revenue));
            sBrand.Label.TextPattern = "{VP:P0}";
            sBrand.Label.ResolveOverlappingMode = ResolveOverlappingMode.Default;
            sBrand.LegendTextPattern = "{A}: {VP:P0}";
            _chartDistribution.Series.Add(sBrand);
        }
        else if (_lastExt.WarehouseStocks.Count > 0)
        {
            _chartDistribution.Titles.Add(new ChartTitle { Text = "Depo Bazlı Stok Dağılımı (Adet)", Font = new Font("Segoe UI", 10f, FontStyle.Bold) });
            var sWh = new Series("Depo Stok", ViewType.Doughnut);
            foreach (var w in _lastExt.WarehouseStocks)
                sWh.Points.Add(new SeriesPoint(w.WarehouseName, w.TotalUnits));
            sWh.Label.TextPattern = "{A}: {V}";
            _chartDistribution.Series.Add(sWh);
        }
        else
        {
            _chartDistribution.EmptyChartText.Text = "Dağılım grafiği için henüz veri bulunmuyor.";
        }
        _chartDistribution.Legend.Visibility = DefaultBoolean.True;
    }

    protected override void OnThemeChanged(bool isDark)
    {
        _kpiProductsSub.Appearance.ForeColor = ThemeManager.TextMuted;
        _kpiStockSub.Appearance.ForeColor = ThemeManager.TextMuted;
        _kpiCriticalSub.Appearance.ForeColor = ThemeManager.TextMuted;
        _kpiSalesSub.Appearance.ForeColor = ThemeManager.TextMuted;
        _kpiReceivablesSub.Appearance.ForeColor = ThemeManager.TextMuted;
        _kpiProfitSub.Appearance.ForeColor = ThemeManager.TextMuted;
        _viewCritical.RefreshData();
    }
}
