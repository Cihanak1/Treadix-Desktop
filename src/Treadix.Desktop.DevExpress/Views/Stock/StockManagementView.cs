using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using Microsoft.Extensions.DependencyInjection;
using Treadix.Desktop.DevExpress.Services;
using Treadix.Domain.Enums;
using Treadix.Infrastructure.Services;
using Treadix.Reporting.Pdf;

namespace Treadix.Desktop.DevExpress.Views.Stock;

public sealed class StockManagementView : BaseModuleControl
{
    private readonly XtraTabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly GridControl _gridStock = new();
    private readonly GridView _viewStock = new();
    private readonly GridControl _gridMovements = new();
    private readonly GridView _viewMovements = new();
    private readonly LookUpEdit _cmbWarehouse = new();
    private readonly TextEdit _txtSearch = new();
    private readonly CheckEdit _chkCritical = new() { Text = "Sadece Kritik Stok" };
    private readonly LabelControl _lblMovementTotals = new();

    private IReadOnlyList<WarehouseStockRowDto> _stockRows = [];

    public override string ModuleTitle => "Stok Yönetimi";
    public override string ModuleSubtitle => "Depo bazlı güncel stok, kritik seviye uyarıları, hızlı giriş/çıkış ve hareket defteri";

    public StockManagementView(
        IServiceScopeFactory scopeFactory,
        AppSessionContext session,
        UiNotificationService notifications,
        DevExpressThemeManager themeManager)
        : base(scopeFactory, session, notifications, themeManager)
    {
        var tabCurrent = new XtraTabPage { Text = "Güncel Depo Stokları" };
        var tabMovements = new XtraTabPage { Text = "Stok Hareket Geçmişi" };

        // Tab 1: Current Stocks
        var toolbar = GridStyleHelper.CreateToolbarPanel(48);
        var leftBar = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, WrapContents = false, BackColor = Color.Transparent };
        var rightBar = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false, BackColor = Color.Transparent };

        leftBar.Controls.Add(TreadixButtonStyles.CreateButton("Stok Giriş (+)", ButtonVariant.Primary, async (_, _) => await AdjustSelectedStockAsync(isEntry: true), "plus", 128, "Seçili ürün için hızlı stok girişi"));
        leftBar.Controls.Add(TreadixButtonStyles.CreateButton("Stok Çıkış (-)", ButtonVariant.Secondary, async (_, _) => await AdjustSelectedStockAsync(isEntry: false), "stock", 124, "Seçili ürün için hızlı stok çıkışı"));
        leftBar.Controls.Add(TreadixButtonStyles.CreateButton("PDF Stok Raporu", ButtonVariant.Secondary, async (_, _) => await ExportStockPdfAsync(), "pdf", 142, "Güncel depo stok listesini PDF olarak indir"));

        _cmbWarehouse.Width = 170;
        LookUpHelper.ConfigureWarehouseLookUp(_cmbWarehouse, "Tüm Depolar");
        _cmbWarehouse.EditValueChanged += async (_, _) => await RefreshDataAsync();

        _txtSearch.Width = 185;
        _txtSearch.Properties.NullValuePrompt = "SKU veya marka ara...";
        _txtSearch.Properties.NullValuePromptShowForEmptyValue = true;
        GridStyleHelper.StyleEditor(_txtSearch, "SKU veya marka yazıp Enter'a basın");
        _txtSearch.KeyDown += async (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await RefreshDataAsync(); } };

        _chkCritical.AutoSize = true;
        _chkCritical.Margin = new Padding(6, 6, 6, 0);
        _chkCritical.CheckedChanged += async (_, _) => await RefreshDataAsync();

        rightBar.Controls.Add(_txtSearch);
        rightBar.Controls.Add(_cmbWarehouse);
        rightBar.Controls.Add(_chkCritical);
        rightBar.Controls.Add(TreadixButtonStyles.CreateButton("Yenile", ButtonVariant.Ghost, async (_, _) => await RefreshDataAsync(), "refresh", 92, "Stok verilerini yenile"));

        toolbar.Controls.Add(rightBar);
        toolbar.Controls.Add(leftBar);

        GridStyleHelper.ConfigureEnterpriseGrid(_gridStock, _viewStock);
        _viewStock.RowCellStyle += OnStockRowCellStyle;

        var stockPanel = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 4, 12, 8) };
        stockPanel.Controls.Add(_gridStock);
        tabCurrent.Controls.Add(stockPanel);
        tabCurrent.Controls.Add(toolbar);

        // Tab 2: Stock Movements
        var movHeader = GridStyleHelper.CreateToolbarPanel(40);
        _lblMovementTotals.Dock = DockStyle.Left;
        _lblMovementTotals.AutoSizeMode = LabelAutoSizeMode.Default;
        _lblMovementTotals.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        movHeader.Controls.Add(_lblMovementTotals);

        GridStyleHelper.ConfigureEnterpriseGrid(_gridMovements, _viewMovements);
        var movPanel = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 4, 12, 8) };
        movPanel.Controls.Add(_gridMovements);
        tabMovements.Controls.Add(movPanel);
        tabMovements.Controls.Add(movHeader);

        _tabs.TabPages.Add(tabCurrent);
        _tabs.TabPages.Add(tabMovements);
        Controls.Add(_tabs);
    }

    public override async Task RefreshDataAsync(CancellationToken ct = default)
    {
        await RunSafeAsync(async token =>
        {
            using var scope = ScopeFactory.CreateScope();
            var master = scope.ServiceProvider.GetRequiredService<MasterDataService>();
            var reportService = scope.ServiceProvider.GetRequiredService<StockMovementReportService>();

            if (_cmbWarehouse.Properties.DataSource is null)
            {
                var whs = (await master.GetWarehousesAsync(token)).ToList();
                whs.Insert(0, new Domain.Entities.Warehouse { Id = 0, Name = "Tüm Depolar", Code = "ALL" });
                _cmbWarehouse.Properties.DataSource = whs;
            }

            long? whId = _cmbWarehouse.EditValue is long w && w > 0 ? w : null;
            _stockRows = await reportService.GetWarehouseStockOverviewAsync(whId, _txtSearch.Text.Trim(), _chkCritical.Checked, token);

            _gridStock.DataSource = _stockRows.Select(r => new
            {
                r.ProductId,
                r.WarehouseId,
                Depo = r.WarehouseName,
                SKU = r.ProductCode,
                Marka = r.BrandName,
                Ebat = r.TireSize,
                Miktar = r.Quantity,
                MinStok = r.MinimumStock,
                Durum = r.Quantity < 4 ? "KRİTİK" : (r.Quantity == 4 || r.Quantity <= r.MinimumStock ? "UYARI" : "NORMAL")
            }).ToList();

            if (_viewStock.Columns["ProductId"] is { } pc) pc.Visible = false;
            if (_viewStock.Columns["WarehouseId"] is { } wc) wc.Visible = false;
            if (_viewStock.Columns["MinStok"] is { } mc) mc.Caption = "Min. Stok";

            var movResult = await reportService.QueryMovementsAsync(new StockMovementReportFilter(WarehouseId: whId, PageSize: 200), token);
            _gridMovements.DataSource = movResult.PageData.Items.Select(m => new
            {
                Tarih = m.MovedAt.ToLocalTime().DateTime,
                Depo = m.WarehouseName,
                SKU = m.ProductCode,
                Hareket = TurkishDisplayLocalizer.MovementTypeText(m.MovementType),
                Miktar = m.Quantity,
                Kullanici = m.Username,
                Not = m.Note ?? "-"
            }).ToList();

            GridStyleHelper.FormatDateColumn(_viewMovements, "Tarih");
            if (_viewMovements.Columns["Kullanici"] is { } kc) kc.Caption = "Kullanıcı";
            _lblMovementTotals.Text = $"Toplam Giriş: +{movResult.TotalInQuantity:N0}   |   Toplam Çıkış: -{movResult.TotalOutQuantity:N0}   |   Net Değişim: {movResult.NetChange:+#,##0;-#,##0;0}";
        });
    }

    private void OnStockRowCellStyle(object sender, RowCellStyleEventArgs e)
    {
        if (e.Column.FieldName is not ("Miktar" or "Durum")) return;
        var qty = _viewStock.GetRowCellValue(e.RowHandle, "Miktar") is int q ? q : 0;
        if (qty <= 4)
        {
            GridStyleHelper.ApplyCriticalCellAppearance(e, isCritical: qty < 4, isWarning: qty == 4);
        }
        else
        {
            e.Appearance.BackColor = ThemeManager.StatusSuccessBg;
            e.Appearance.ForeColor = ThemeManager.StatusSuccess;
            e.Appearance.Font = DevExpressThemeManager.MonoBoldFont;
            e.Appearance.Options.UseBackColor = true;
            e.Appearance.Options.UseForeColor = true;
            e.Appearance.Options.UseFont = true;
        }
    }

    private async Task AdjustSelectedStockAsync(bool isEntry)
    {
        if (!Session.HasPermission("Stock.*"))
        {
            Notifications.Warning("Yetkisiz İşlem", "Stok düzenleme yetkiniz bulunmuyor.");
            return;
        }
        var handle = _viewStock.FocusedRowHandle;
        if (handle < 0) return;

        var productId = (long)_viewStock.GetRowCellValue(handle, "ProductId");
        var warehouseId = (long)_viewStock.GetRowCellValue(handle, "WarehouseId");
        var sku = _viewStock.GetRowCellValue(handle, "SKU")?.ToString() ?? string.Empty;

        var input = XtraInputBox.Show(
            $"{sku} için {(isEntry ? "eklenecek" : "çıkılacak")} miktarı girin:",
            isEntry ? "Hızlı Stok Girişi" : "Hızlı Stok Çıkışı",
            "1");
        if (string.IsNullOrWhiteSpace(input) || !int.TryParse(input, out var qty) || qty <= 0)
            return;

        var delta = isEntry ? qty : -qty;
        await RunSafeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var engine = scope.ServiceProvider.GetRequiredService<IStockEngine>();
            var newQty = await engine.ApplyMovementAsync(
                productId, warehouseId, Session.UserId,
                StockMovementType.Adjustment, delta,
                isEntry ? "Manuel stok girişi" : "Manuel stok çıkışı",
                allowNegative: false, ct: ct);

            Notifications.Success("Stok Güncellendi", $"{sku} yeni stok miktarı: {newQty} adet.");
            await RefreshDataAsync(ct);
        }, "Stok Güncelleme Hatası");
    }

    private async Task ExportStockPdfAsync()
    {
        using var sfd = new SaveFileDialog { Filter = "PDF Belgesi (*.pdf)|*.pdf", FileName = $"Treadix_Stok_Raporu_{DateTime.Now:yyyyMMdd_HHmm}.pdf" };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        await RunSafeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var pdf = scope.ServiceProvider.GetRequiredService<PdfDocumentGenerator>();
            var rows = _stockRows.Select(r => (r.WarehouseName, r.ProductCode, r.BrandName, r.TireSize, r.Quantity, r.MinimumStock)).ToList();
            var bytes = pdf.GenerateStockSummaryReportPdf("Güncel Depo Stok Raporu", rows);
            await File.WriteAllBytesAsync(sfd.FileName, bytes, ct);
            Notifications.Success("PDF Raporu Hazır", $"Kaydedildi: {Path.GetFileName(sfd.FileName)}");
        });
    }

    public override void OnPrintRequested() => _ = ExportStockPdfAsync();
    public override void ApplyGlobalSearch(string searchText) { _txtSearch.Text = searchText; _ = RefreshDataAsync(); }
}
