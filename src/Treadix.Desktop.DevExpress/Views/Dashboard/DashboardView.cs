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
    private readonly LabelControl _kpiStockVal = new();
    private readonly LabelControl _kpiCriticalVal = new();
    private readonly LabelControl _kpiSalesVal = new();
    private readonly LabelControl _kpiReceivablesVal = new();
    private readonly LabelControl _kpiProfitVal = new();

    private readonly ChartControl _chartTrend = new();
    private readonly ChartControl _chartDistribution = new();
    private readonly GridControl _gridCritical = new();
    private readonly GridView _viewCritical = new();
    private readonly GridControl _gridTopSizes = new();
    private readonly GridView _viewTopSizes = new();
    private readonly GridControl _gridActivity = new();
    private readonly GridView _viewActivity = new();

    public event EventHandler<string>? NavigateRequested;

    public override string ModuleTitle => "Kontrol Paneli";
    public override string ModuleSubtitle => "Canlı satış, alış, stok, kâr/maliyet ve kritik seviye özeti";

    public DashboardView(
        IServiceScopeFactory scopeFactory,
        AppSessionContext session,
        UiNotificationService notifications,
        DevExpressThemeManager themeManager)
        : base(scopeFactory, session, notifications, themeManager)
    {
        Padding = new Padding(12, 8, 12, 8);

        var rootTable = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.Transparent
        };
        rootTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));
        rootTable.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        rootTable.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        // 1. KPI Strip (6 sharp enterprise KPI blocks)
        var kpiGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 6,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 8),
            BackColor = Color.Transparent
        };
        for (var i = 0; i < 6; i++)
            kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16.66f));

        kpiGrid.Controls.Add(CreateKpiBlock("AKTİF ÜRÜN", _kpiProductsVal, Color.FromArgb(13, 122, 95)), 0, 0);
        kpiGrid.Controls.Add(CreateKpiBlock("TOPLAM STOK", _kpiStockVal, Color.FromArgb(29, 78, 216)), 1, 0);
        kpiGrid.Controls.Add(CreateKpiBlock("KRİTİK STOK", _kpiCriticalVal, Color.FromArgb(185, 28, 28)), 2, 0);
        kpiGrid.Controls.Add(CreateKpiBlock("GÜNLÜK / AYLIK SATIŞ", _kpiSalesVal, Color.FromArgb(21, 128, 61)), 3, 0);
        kpiGrid.Controls.Add(CreateKpiBlock("MÜŞTERİ ALACAKLARI", _kpiReceivablesVal, Color.FromArgb(180, 83, 9)), 4, 0);
        kpiGrid.Controls.Add(CreateKpiBlock("AYLIK BRÜT KÂR", _kpiProfitVal, Color.FromArgb(13, 122, 95)), 5, 0);

        // 2. Charts Row
        var chartGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 8),
            BackColor = Color.Transparent
        };
        chartGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        chartGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));

        _chartTrend.Dock = DockStyle.Fill;
        _chartTrend.BorderOptions.Visibility = DefaultBoolean.True;
        _chartTrend.Titles.Add(new ChartTitle { Text = "Son 7 Gün Satış ve Alış Karşılaştırması (₺)", Font = new Font("Segoe UI", 10f, FontStyle.Bold) });

        _chartDistribution.Dock = DockStyle.Fill;
        _chartDistribution.BorderOptions.Visibility = DefaultBoolean.True;
        _chartDistribution.Titles.Add(new ChartTitle { Text = "Depo Stok ve Marka Satış Dağılımı", Font = new Font("Segoe UI", 10f, FontStyle.Bold) });

        chartGrid.Controls.Add(_chartTrend, 0, 0);
        chartGrid.Controls.Add(_chartDistribution, 1, 0);

        // 3. Bottom Tables Row
        var bottomGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        bottomGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        bottomGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));

        var criticalBox = new GroupControl { Text = "Kritik Stok Uyarıları (Stok ekranına gitmek için çift tıklayın)", Dock = DockStyle.Fill, Padding = new Padding(4) };
        GridStyleHelper.ConfigureEnterpriseGrid(_gridCritical, _viewCritical);
        _viewCritical.DoubleClick += (_, _) => NavigateRequested?.Invoke(this, "stock");
        criticalBox.Controls.Add(_gridCritical);

        var rightTabs = new XtraTabControl { Dock = DockStyle.Fill };
        var tabTop = new XtraTabPage { Text = "En Çok Satılan Ebatlar" };
        GridStyleHelper.ConfigureEnterpriseGrid(_gridTopSizes, _viewTopSizes);
        tabTop.Controls.Add(_gridTopSizes);

        var tabAct = new XtraTabPage { Text = "Son İşlemler (Audit)" };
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

    private static PanelControl CreateKpiBlock(string caption, LabelControl valueLabel, Color accentBar)
    {
        var panel = new PanelControl
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 8, 0),
            BorderStyle = BorderStyles.Simple,
            Padding = new Padding(10, 8, 10, 8)
        };
        var stripe = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = accentBar };
        var lblCap = new LabelControl
        {
            Text = caption,
            Font = new Font("Segoe UI", 8f, FontStyle.Bold),
            Location = new Point(14, 10),
            AutoSizeMode = LabelAutoSizeMode.Default
        };
        valueLabel.Text = "—";
        valueLabel.Font = new Font("Consolas", 13f, FontStyle.Bold);
        valueLabel.Location = new Point(14, 34);
        valueLabel.AutoSizeMode = LabelAutoSizeMode.Default;

        panel.Controls.Add(lblCap);
        panel.Controls.Add(valueLabel);
        panel.Controls.Add(stripe);
        return panel;
    }

    public override async Task RefreshDataAsync(CancellationToken ct = default)
    {
        await RunSafeAsync(async token =>
        {
            using var scope = ScopeFactory.CreateScope();
            var dash = scope.ServiceProvider.GetRequiredService<DashboardService>();

            var summary = await dash.GetSummaryAsync(token);
            var ext = await dash.GetExtendedAnalyticsAsync(token);

            _kpiProductsVal.Text = $"{summary.TotalProducts:N0} çeşit";
            _kpiStockVal.Text = $"{summary.TotalStockUnits:N0} adet";
            _kpiCriticalVal.Text = $"{summary.CriticalStockCount:N0} ürün";
            _kpiCriticalVal.Appearance.ForeColor = summary.CriticalStockCount > 0 ? ThemeManager.StatusDanger : ThemeManager.StatusSuccess;
            _kpiSalesVal.Text = $"{summary.TodaySalesTotal:N0} / {ext.MonthlySalesTotal:N0} ₺";
            _kpiReceivablesVal.Text = $"{ext.TotalCustomerReceivables:N2} ₺";
            _kpiProfitVal.Text = $"{ext.MonthlyGrossProfit:N0} ₺ (%{ext.MonthlyGrossMarginPercent:0.0})";

            // Trend Chart (Sales vs Purchases)
            _chartTrend.Series.Clear();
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

            // Distribution Chart (Brand Sales if available, otherwise Warehouse Stocks)
            _chartDistribution.Series.Clear();
            if (ext.BrandSales.Count > 0)
            {
                var sBrand = new Series("Marka Satış (₺)", ViewType.Doughnut);
                foreach (var b in ext.BrandSales)
                    sBrand.Points.Add(new SeriesPoint(b.BrandName, (double)b.Revenue));
                sBrand.Label.TextPattern = "{A}: {VP:P0}";
                _chartDistribution.Series.Add(sBrand);
            }
            else
            {
                var sWh = new Series("Depo Stok", ViewType.Doughnut);
                foreach (var w in ext.WarehouseStocks)
                    sWh.Points.Add(new SeriesPoint(w.WarehouseName, w.TotalUnits));
                sWh.Label.TextPattern = "{A}: {V}";
                _chartDistribution.Series.Add(sWh);
            }
            _chartDistribution.Legend.Visibility = DefaultBoolean.True;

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
}
