using System.Drawing;
using System.Globalization;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using Microsoft.Extensions.DependencyInjection;
using Treadix.Desktop.DevExpress.Services;
using Treadix.Domain.Time;
using Treadix.Infrastructure.Services;
using Treadix.Reporting.Pdf;
using Treadix.Reporting.Tabular;

namespace Treadix.Desktop.DevExpress.Views.Finance;

public sealed class FinancialLedgerView : BaseModuleControl
{
    private readonly XtraTabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly GridControl _gridCustomers = new(); private readonly GridView _viewCustomers = new();
    private readonly GridControl _gridSuppliers = new(); private readonly GridView _viewSuppliers = new();
    private readonly GridControl _gridHistory = new(); private readonly GridView _viewHistory = new();
    private readonly DateEdit _dtFrom = new() { DateTime = DateTime.Today.AddDays(-30) };
    private readonly DateEdit _dtTo = new() { DateTime = DateTime.Today };
    private readonly LabelControl _lblProfitSummary = new();

    private IReadOnlyList<CustomerStatementDto> _customerRows = [];

    public override string ModuleTitle => "Cari Hesap ve Finans";
    public override string ModuleSubtitle => "Müşteri alacakları, tedarikçi ödemeleri, tahsilat, ekstre ve dönemlik kâr/maliyet raporu";

    public FinancialLedgerView(
        IServiceScopeFactory scopeFactory,
        AppSessionContext session,
        UiNotificationService notifications,
        DevExpressThemeManager themeManager)
        : base(scopeFactory, session, notifications, themeManager)
    {
        // Tab 1: Customers
        var tabCust = new XtraTabPage { Text = "Müşteri Cari Hesapları" };
        var custBar = GridStyleHelper.CreateToolbarPanel(48);
        var custFlow = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, WrapContents = false, BackColor = Color.Transparent };
        custFlow.Controls.Add(TreadixButtonStyles.CreateButton("Tahsilat Kaydet", ButtonVariant.Primary, async (_, _) => await RecordCollectionAsync(), "wallet", 138, "Seçili müşteriden tahsilat kaydet"));
        custFlow.Controls.Add(TreadixButtonStyles.CreateButton("Ekstre Excel", ButtonVariant.Secondary, async (s, _) => await TreadixButtonStyles.RunAsync((SimpleButton)s!, ExportCustomersExcelAsync, "Hazırlanıyor..."), "excel", 124, "Müşteri ekstrelerini Excel'e aktar"));
        custFlow.Controls.Add(TreadixButtonStyles.CreateButton("Ekstre PDF", ButtonVariant.Secondary, async (s, _) => await TreadixButtonStyles.RunAsync((SimpleButton)s!, ExportCustomersPdfAsync, "Hazırlanıyor..."), "file", 114, "Müşteri ekstrelerini PDF'e aktar"));
        custFlow.Controls.Add(TreadixButtonStyles.CreateButton("Yenile", ButtonVariant.Ghost, async (_, _) => await RefreshDataAsync(), "refresh", 92, "Cari bakiyeleri yenile"));
        custBar.Controls.Add(custFlow);

        GridStyleHelper.ConfigureEnterpriseGrid(_gridCustomers, _viewCustomers);
        var custHost = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 4, 12, 8) };
        custHost.Controls.Add(_gridCustomers);
        tabCust.Controls.Add(custHost);
        tabCust.Controls.Add(custBar);

        // Tab 2: Suppliers
        var tabSup = new XtraTabPage { Text = "Tedarikçi Hesapları" };
        var supBar = GridStyleHelper.CreateToolbarPanel(48);
        var supFlow = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, WrapContents = false, BackColor = Color.Transparent };
        supFlow.Controls.Add(TreadixButtonStyles.CreateButton("Tedarikçi Ödemesi", ButtonVariant.Purchase, async (_, _) => await RecordSupplierPaymentAsync(), "wallet", 156, "Seçili tedarikçiye ödeme kaydet"));
        supBar.Controls.Add(supFlow);

        GridStyleHelper.ConfigureEnterpriseGrid(_gridSuppliers, _viewSuppliers);
        var supHost = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 4, 12, 8) };
        supHost.Controls.Add(_gridSuppliers);
        tabSup.Controls.Add(supHost);
        tabSup.Controls.Add(supBar);

        // Tab 3: Profit & History
        var tabProfit = new XtraTabPage { Text = "Kâr / Maliyet ve Cari Hareketler" };
        var pBar = GridStyleHelper.CreateToolbarPanel(48);
        var pFlow = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, WrapContents = false, BackColor = Color.Transparent };
        _dtFrom.Width = 120; _dtTo.Width = 120;
        pFlow.Controls.Add(new LabelControl { Text = "Başlangıç:", Margin = new Padding(0, 7, 6, 0) });
        pFlow.Controls.Add(_dtFrom);
        pFlow.Controls.Add(new LabelControl { Text = "Bitiş:", Margin = new Padding(10, 7, 6, 0) });
        pFlow.Controls.Add(_dtTo);
        pFlow.Controls.Add(TreadixButtonStyles.CreateButton("Dönem Hesapla", ButtonVariant.Primary, async (s, _) => await TreadixButtonStyles.RunAsync((SimpleButton)s!, () => RefreshDataAsync(), "Hesaplanıyor...", false), "filter", 134, "Seçilen tarih aralığında kâr ve maliyet hesapla"));
        pBar.Controls.Add(pFlow);

        var summaryPanel = new PanelControl { Dock = DockStyle.Top, Height = 58, BorderStyle = BorderStyles.Simple, Padding = new Padding(14, 10, 14, 10) };
        _lblProfitSummary.Dock = DockStyle.Fill;
        _lblProfitSummary.Font = new Font("Consolas", 9.8f, FontStyle.Bold);
        summaryPanel.Controls.Add(_lblProfitSummary);

        GridStyleHelper.ConfigureEnterpriseGrid(_gridHistory, _viewHistory);
        var histHost = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 8, 12, 8) };
        histHost.Controls.Add(_gridHistory);

        tabProfit.Controls.Add(histHost);
        tabProfit.Controls.Add(summaryPanel);
        tabProfit.Controls.Add(pBar);

        _tabs.TabPages.Add(tabCust);
        _tabs.TabPages.Add(tabSup);
        _tabs.TabPages.Add(tabProfit);
        Controls.Add(_tabs);
    }

    public override async Task RefreshDataAsync(CancellationToken ct = default)
    {
        await RunSafeAsync(async token =>
        {
            using var scope = ScopeFactory.CreateScope();
            var ledger = scope.ServiceProvider.GetRequiredService<FinancialLedgerService>();

            _customerRows = await ledger.GetAllCustomerStatementsAsync(token);
            _gridCustomers.DataSource = _customerRows.Select(c => new
            {
                c.CustomerId,
                Musteri = c.CustomerName,
                OnayliSatis = c.ConfirmedSaleCount,
                ToplamSatis = c.TotalConfirmedSales,
                TahsilEdilen = c.EstimatedCollected,
                GuncelBakiye = c.CurrentBalance
            }).ToList();
            if (_viewCustomers.Columns["CustomerId"] is { } cid) cid.Visible = false;
            GridStyleHelper.FormatCurrencyColumn(_viewCustomers, "ToplamSatis");
            GridStyleHelper.FormatCurrencyColumn(_viewCustomers, "TahsilEdilen");
            GridStyleHelper.FormatCurrencyColumn(_viewCustomers, "GuncelBakiye");

            var suppliers = await ledger.GetAllSupplierStatementsAsync(token);
            _gridSuppliers.DataSource = suppliers.Select(s => new
            {
                s.SupplierId,
                Tedarikci = s.SupplierName,
                OnayliAlis = s.ConfirmedPurchaseCount,
                ToplamAlis = s.TotalConfirmedPurchases
            }).ToList();
            if (_viewSuppliers.Columns["SupplierId"] is { } sid) sid.Visible = false;
            GridStyleHelper.FormatCurrencyColumn(_viewSuppliers, "ToplamAlis");

            if (_dtFrom.DateTime.Date > _dtTo.DateTime.Date)
            {
                Notifications.Warning("Geçersiz Tarih Aralığı", "Başlangıç tarihi bitiş tarihinden sonra olamaz.");
                return;
            }

            var periodRange = DateRangeHelper.ToUtcRange(_dtFrom.DateTime, _dtTo.DateTime);
            var profit = await ledger.CalculatePeriodProfitReportAsync(periodRange, token);

            _lblProfitSummary.Text =
                $"Onaylı Satış: {profit.ConfirmedSalesCount} belge ({profit.TotalUnitsSold} adet)  |  Net Ciro: {profit.NetRevenueExclVat:N2} ₺  |  " +
                $"Maliyet (COGS): {profit.TotalCostOfGoodsSold:N2} ₺  |  Brüt Kâr: {profit.GrossProfit:N2} ₺  (Brüt Marj: %{profit.GrossMarginPercent:0.00})";

            var history = await ledger.GetFinanceHistoryAsync(100, token);
            _gridHistory.DataSource = history.Select(h => new
            {
                Tarih = h.Timestamp.ToLocalTime().DateTime,
                Islem = h.Action,
                Modul = h.Module,
                Kullanici = h.Username,
                Detay = h.NewValuesJson ?? "-"
            }).ToList();
            GridStyleHelper.FormatDateColumn(_viewHistory, "Tarih");
        });
    }

    private async Task RecordCollectionAsync()
    {
        if (_viewCustomers.FocusedRowHandle < 0) return;
        var id = (long)_viewCustomers.GetRowCellValue(_viewCustomers.FocusedRowHandle, "CustomerId");
        var name = _viewCustomers.GetRowCellValue(_viewCustomers.FocusedRowHandle, "Musteri")?.ToString() ?? string.Empty;

        var raw = XtraInputBox.Show($"{name} için tahsilat tutarını (₺) girin:", "Müşteri Tahsilatı", "1000");
        if (string.IsNullOrWhiteSpace(raw) || !TryParseDecimal(raw, out var amount) || amount <= 0m) return;

        await RunSafeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var ledger = scope.ServiceProvider.GetRequiredService<FinancialLedgerService>();
            var newBal = await ledger.RecordCustomerCollectionAsync(id, amount, Session.UserId, "Nakit/Havale Tahsilat", ct);
            Notifications.Success("Tahsilat Kaydedildi", $"{name} yeni bakiyesi: {newBal:N2} ₺");
            await RefreshDataAsync(ct);
        });
    }

    private async Task RecordSupplierPaymentAsync()
    {
        if (_viewSuppliers.FocusedRowHandle < 0) return;
        var id = (long)_viewSuppliers.GetRowCellValue(_viewSuppliers.FocusedRowHandle, "SupplierId");
        var name = _viewSuppliers.GetRowCellValue(_viewSuppliers.FocusedRowHandle, "Tedarikci")?.ToString() ?? string.Empty;

        var raw = XtraInputBox.Show($"{name} için ödeme tutarını (₺) girin:", "Tedarikçi Ödemesi", "5000");
        if (string.IsNullOrWhiteSpace(raw) || !TryParseDecimal(raw, out var amount) || amount <= 0m) return;

        await RunSafeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var ledger = scope.ServiceProvider.GetRequiredService<FinancialLedgerService>();
            await ledger.RecordSupplierPaymentAsync(id, amount, Session.UserId, "Tedarikçi Ödemesi", ct);
            Notifications.Success("Ödeme Kaydedildi", $"{name} için {amount:N2} ₺ ödeme işlendi.");
            await RefreshDataAsync(ct);
        });
    }

    private async Task<ButtonActionOutcome> ExportCustomersExcelAsync()
    {
        using var sfd = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = $"Treadix_Cari_Ekstre_{DateTime.Now:yyyyMMdd}.xlsx" };
        if (sfd.ShowDialog(this) != DialogResult.OK) return ButtonActionOutcome.Cancelled;

        return await RunSafeOutcomeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var tab = scope.ServiceProvider.GetRequiredService<TabularExportImportService>();
            var headers = new[] { "Müşteri", "Onaylı Satış Adedi", "Toplam Satış (₺)", "Tahsil Edilen (₺)", "Güncel Bakiye (₺)" };
            var rows = _customerRows.Select(c => (IReadOnlyList<object?>)[c.CustomerName, c.ConfirmedSaleCount, c.TotalConfirmedSales, c.EstimatedCollected, c.CurrentBalance]);
            await tab.ExportToExcelAsync(sfd.FileName, "Cari Hesaplar", headers, rows, ct);
            Notifications.Success("Excel Ekstre Hazır", Path.GetFileName(sfd.FileName));
        });
    }

    private async Task<ButtonActionOutcome> ExportCustomersPdfAsync()
    {
        using var sfd = new SaveFileDialog { Filter = "PDF (*.pdf)|*.pdf", FileName = $"Treadix_Cari_Ekstre_{DateTime.Now:yyyyMMdd}.pdf" };
        if (sfd.ShowDialog(this) != DialogResult.OK) return ButtonActionOutcome.Cancelled;

        return await RunSafeOutcomeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var pdf = scope.ServiceProvider.GetRequiredService<PdfDocumentGenerator>();
            var items = _customerRows.Select(c => new DocumentPdfItem(
                $"MUS-{c.CustomerId:000}", c.CustomerName, c.ConfirmedSaleCount, c.CurrentBalance, 0m, 0)).ToList();
            var periodLabel = $"{_dtFrom.DateTime:dd.MM.yyyy} - {_dtTo.DateTime:dd.MM.yyyy}";
            var bytes = pdf.GenerateCommercialDocumentPdf(new DocumentPdfModel(
                "Müşteri Cari Hesap Özeti", $"CARI-{DateTime.Now:yyyyMMdd}", DateTimeOffset.Now,
                "Rapor Kapsamı", "Tüm Aktif Müşteriler", "Merkez", "Güncel", $"Dönem: {periodLabel} | Mevcut bakiye özeti", items));
            await File.WriteAllBytesAsync(sfd.FileName, bytes, ct);
            Notifications.Success("PDF Ekstre Hazır", Path.GetFileName(sfd.FileName));
        });
    }

    private static bool TryParseDecimal(string raw, out decimal value)
    {
        var clean = raw.Trim().Replace("₺", "").Replace("TL", "");
        return decimal.TryParse(clean, NumberStyles.Number, new CultureInfo("tr-TR"), out value)
            || decimal.TryParse(clean, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
    }
}
