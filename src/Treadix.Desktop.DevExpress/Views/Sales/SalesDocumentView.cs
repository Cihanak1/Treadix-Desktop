using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Microsoft.Extensions.DependencyInjection;
using Treadix.Desktop.DevExpress.Services;
using Treadix.Domain.Enums;
using Treadix.Domain.Parsing;
using Treadix.Infrastructure.Services;
using Treadix.Reporting.Pdf;

namespace Treadix.Desktop.DevExpress.Views.Sales;

public sealed class SalesDocumentView : BaseModuleControl
{
    private readonly GridControl _grid = new();
    private readonly GridView _view = new();
    private readonly GridControl _gridLines = new();
    private readonly GridView _viewLines = new();
    private readonly ComboBoxEdit _cmbStatus = new();
    private readonly LabelControl _lblSummaryStrip = new();

    public override string ModuleTitle => "Satış İşlemleri";
    public override string ModuleSubtitle => "Çok kalemli satış belgeleri, stok yeterlilik kontrolü, atomik onay/iptal ve PDF fatura çıktısı";

    public SalesDocumentView(
        IServiceScopeFactory scopeFactory,
        AppSessionContext session,
        UiNotificationService notifications,
        DevExpressThemeManager themeManager)
        : base(scopeFactory, session, notifications, themeManager)
    {
        var toolbar = GridStyleHelper.CreateToolbarPanel(48);
        var left = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, WrapContents = false, BackColor = Color.Transparent };
        var right = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false, BackColor = Color.Transparent };

        left.Controls.Add(TreadixButtonStyles.CreateButton("Yeni Satış", ButtonVariant.Primary, (_, _) => OnNewRequested(), "plus", 118, "Yeni satış belgesi oluştur (F2)"));
        left.Controls.Add(TreadixButtonStyles.CreateButton("Satışı Onayla", ButtonVariant.Secondary, async (s, _) => await TreadixButtonStyles.RunAsync((SimpleButton)s!, ConfirmSelectedAsync, "Onaylanıyor..."), "check", 128, "Seçili taslak satışı onayla ve stoktan düş"));
        left.Controls.Add(TreadixButtonStyles.CreateButton("Satışı İptal Et", ButtonVariant.Danger, async (s, _) => await TreadixButtonStyles.RunAsync((SimpleButton)s!, CancelSelectedAsync, "İptal ediliyor..."), "close", 132, "Onaylı satışı iptal et ve stoğu iade al"));
        left.Controls.Add(TreadixButtonStyles.CreateButton("Taslağı Sil", ButtonVariant.Danger, async (s, _) => await TreadixButtonStyles.RunAsync((SimpleButton)s!, DeleteSelectedAsync, "Siliniyor..."), "trash", 112, "Bekleyen taslak satışı sil"));
        left.Controls.Add(TreadixButtonStyles.CreateButton("PDF Belge", ButtonVariant.Secondary, async (s, _) => await TreadixButtonStyles.RunAsync((SimpleButton)s!, ExportSelectedPdfAsync, "Hazırlanıyor..."), "file", 114, "Seçili satış faturasını PDF olarak oluştur"));

        _cmbStatus.Width = 148;
        _cmbStatus.Properties.TextEditStyle = global::DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbStatus.Properties.Items.AddRange(new object[] { "Tüm Durumlar", "Bekliyor", "Onaylandı", "İptal Edildi" });
        _cmbStatus.SelectedIndex = 0;
        GridStyleHelper.StyleEditor(_cmbStatus, "Belge durumuna göre filtrele");
        _cmbStatus.SelectedIndexChanged += async (_, _) => await RefreshDataAsync();

        right.Controls.Add(_cmbStatus);
        right.Controls.Add(TreadixButtonStyles.CreateButton("Yenile", ButtonVariant.Ghost, async (_, _) => await RefreshDataAsync(), "refresh", 92, "Satış listesini yenile (F5)"));

        toolbar.Controls.Add(right);
        toolbar.Controls.Add(left);

        GridStyleHelper.ConfigureEnterpriseGrid(_grid, _view);
        _view.RowCellStyle += OnRowCellStyle;
        _view.FocusedRowChanged += async (_, _) => await LoadSelectedSaleLinesAsync();

        var summaryBar = new PanelControl { Dock = DockStyle.Top, Height = 42, BorderStyle = BorderStyles.Simple, Padding = new Padding(12, 8, 12, 8) };
        _lblSummaryStrip.Dock = DockStyle.Fill;
        _lblSummaryStrip.Font = new Font("Consolas", 9.5f, FontStyle.Bold);
        summaryBar.Controls.Add(_lblSummaryStrip);

        var detailBox = new GroupControl { Text = "Seçili Satış Belgesi Kalemleri", Dock = DockStyle.Bottom, Height = 175, Padding = new Padding(6) };
        GridStyleHelper.ConfigureEnterpriseGrid(_gridLines, _viewLines);
        detailBox.Controls.Add(_gridLines);

        var host = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 6, 12, 6) };
        host.Controls.Add(_grid);
        Controls.Add(host);
        Controls.Add(detailBox);
        Controls.Add(summaryBar);
        Controls.Add(toolbar);
    }

    public override async Task RefreshDataAsync(CancellationToken ct = default)
    {
        await RunSafeAsync(async token =>
        {
            using var scope = ScopeFactory.CreateScope();
            var crud = scope.ServiceProvider.GetRequiredService<DocumentQueryAndCrudService>();

            DocumentStatus? status = TurkishDisplayLocalizer.ParseDocumentStatusFilter(_cmbStatus.Text);
            var result = await crud.FilterSalesAsync(new DocumentFilterRequest(Status: status, PageSize: 200), token);

            _grid.DataSource = result.Items.Select(s => new
            {
                s.Id,
                BelgeNo = $"SAT-{s.Id:0000}",
                Musteri = s.CustomerName,
                Depo = s.WarehouseName,
                Kalem = s.ItemCount,
                GenelToplam = s.GrandTotal,
                Durum = TurkishDisplayLocalizer.DocumentStatusText(s.Status),
                Tarih = s.SoldAt.ToLocalTime().DateTime,
                Not = s.Note ?? "-"
            }).ToList();

            if (_view.Columns["Id"] is { } idc) idc.Visible = false;
            if (_view.Columns["Musteri"] is { } mc) mc.Caption = "Müşteri";
            if (_view.Columns["GenelToplam"] is { } tc) { tc.Caption = "Genel Toplam (₺)"; GridStyleHelper.FormatCurrencyColumn(_view, "GenelToplam"); }
            GridStyleHelper.FormatDateColumn(_view, "Tarih");

            var today = DateTime.Today;
            var todayTotal = result.Items.Where(s => s.Status == DocumentStatus.Confirmed && s.SoldAt.ToLocalTime().Date == today).Sum(s => s.GrandTotal);
            var confirmedCount = result.Items.Count(s => s.Status == DocumentStatus.Confirmed);
            var pendingCount = result.Items.Count(s => s.Status == DocumentStatus.Pending);
            var totalRevenue = result.Items.Where(s => s.Status == DocumentStatus.Confirmed).Sum(s => s.GrandTotal);
            _lblSummaryStrip.Text = $"Bugünkü Satış: {todayTotal:N2} ₺   |   Onaylı: {confirmedCount} belge   |   Bekleyen: {pendingCount} belge   |   Listelenen Toplam Ciro: {totalRevenue:N2} ₺";
            await LoadSelectedSaleLinesAsync();
        });
    }

    private async Task LoadSelectedSaleLinesAsync()
    {
        var id = SelectedId;
        if (!id.HasValue) { _gridLines.DataSource = null; return; }
        try
        {
            using var scope = ScopeFactory.CreateScope();
            var crud = scope.ServiceProvider.GetRequiredService<DocumentQueryAndCrudService>();
            var detail = await crud.GetSaleDetailAsync(id.Value);
            if (detail is null) { _gridLines.DataSource = null; return; }

            _gridLines.DataSource = detail.Items.Select(i => new
            {
                SKU = i.Product?.Code ?? "-",
                Marka = i.Product?.Brand?.Name ?? "-",
                Ebat = i.Product is not null ? TireSizeParser.Format(i.Product.Width, i.Product.Height, i.Product.Radius, i.Product.LoadIndex, i.Product.SpeedIndex) : "-",
                Miktar = i.Quantity,
                BirimFiyat = i.UnitPrice,
                Iskonto = i.DiscountRate,
                Kdv = i.VatRate,
                SatirToplam = Domain.Finance.FinancialCalculator.CalculateLine(i.Quantity, i.UnitPrice, i.DiscountRate, i.VatRate).TotalAmount
            }).ToList();
            GridStyleHelper.FormatCurrencyColumn(_viewLines, "BirimFiyat");
            GridStyleHelper.FormatCurrencyColumn(_viewLines, "SatirToplam");
        }
        catch { }
    }

    private void OnRowCellStyle(object sender, RowCellStyleEventArgs e)
    {
        if (e.Column.FieldName != "Durum") return;
        var val = e.CellValue?.ToString();
        if (val == "Onaylandı") e.Appearance.ForeColor = ThemeManager.StatusSuccess;
        else if (val == "Bekliyor") e.Appearance.ForeColor = ThemeManager.StatusWarning;
        else if (val == "İptal Edildi") e.Appearance.ForeColor = ThemeManager.StatusDanger;
    }

    public override void OnNewRequested()
    {
        if (!Session.HasPermission("Sales.*"))
        {
            Notifications.Warning("Yetkisiz İşlem", "Satış oluşturma yetkiniz bulunmuyor.");
            return;
        }
        using var form = new SalesEditorForm(ScopeFactory, Session);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            Notifications.Success("Satış Kaydedildi", form.AutoConfirmed
                ? $"SAT-{form.CreatedSaleId:0000} onaylandı; stok ve cari bakiye güncellendi."
                : $"SAT-{form.CreatedSaleId:0000} taslak olarak kaydedildi.");
            _ = RefreshDataAsync();
        }
    }

    private long? SelectedId => _view.FocusedRowHandle >= 0 && _view.GetRowCellValue(_view.FocusedRowHandle, "Id") is long id ? id : null;

    private async Task<ButtonActionOutcome> ConfirmSelectedAsync()
    {
        var id = SelectedId;
        if (!id.HasValue) return ButtonActionOutcome.NoOperation;
        return await RunSafeOutcomeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var wf = scope.ServiceProvider.GetRequiredService<DocumentWorkflowService>();
            await wf.ConfirmSaleAsync(id.Value, Session.UserId, allowNegative: false, ct);
            Notifications.Success("Satış Onaylandı", $"SAT-{id.Value:0000} onaylandı; stok düşüldü ve müşteri bakiyesi güncellendi.");
            await RefreshDataAsync(ct);
        }, "Satış Onay Hatası");
    }

    private async Task<ButtonActionOutcome> CancelSelectedAsync()
    {
        var id = SelectedId;
        if (!id.HasValue) return ButtonActionOutcome.NoOperation;
        if (!Notifications.Confirm("Satış İptali", $"SAT-{id.Value:0000} belgesini iptal edip stok ve müşteri cari bakiyesini geri almak istiyor musunuz?"))
            return ButtonActionOutcome.Cancelled;

        return await RunSafeOutcomeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var wf = scope.ServiceProvider.GetRequiredService<DocumentWorkflowService>();
            await wf.CancelSaleAsync(id.Value, Session.UserId, ct);
            Notifications.Info("Satış İptal Edildi", $"SAT-{id.Value:0000} iptal edildi; stok ve cari bakiye geri alındı.");
            await RefreshDataAsync(ct);
        }, "Satış İptal Hatası");
    }

    private async Task<ButtonActionOutcome> DeleteSelectedAsync()
    {
        var id = SelectedId;
        if (!id.HasValue) return ButtonActionOutcome.NoOperation;
        return await RunSafeOutcomeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var crud = scope.ServiceProvider.GetRequiredService<DocumentQueryAndCrudService>();
            await crud.DeletePendingSaleAsync(id.Value, ct);
            Notifications.Info("Taslak Silindi", $"SAT-{id.Value:0000} silindi.");
            await RefreshDataAsync(ct);
        });
    }

    private async Task<ButtonActionOutcome> ExportSelectedPdfAsync()
    {
        var id = SelectedId;
        if (!id.HasValue) return ButtonActionOutcome.NoOperation;

        using var sfd = new SaveFileDialog { Filter = "PDF Belgesi (*.pdf)|*.pdf", FileName = $"Treadix_Satis_SAT-{id.Value:0000}.pdf" };
        if (sfd.ShowDialog(this) != DialogResult.OK) return ButtonActionOutcome.Cancelled;

        return await RunSafeOutcomeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var crud = scope.ServiceProvider.GetRequiredService<DocumentQueryAndCrudService>();
            var pdf = scope.ServiceProvider.GetRequiredService<PdfDocumentGenerator>();

            var sale = await crud.GetSaleDetailAsync(id.Value, ct)
                ?? throw new InvalidOperationException("Satış detayı bulunamadı.");

            var items = sale.Items.Select(i => new DocumentPdfItem(
                i.Product?.Code ?? "-",
                i.Product is not null
                    ? $"{i.Product.Brand?.Name} {TireSizeParser.Format(i.Product.Width, i.Product.Height, i.Product.Radius, i.Product.LoadIndex, i.Product.SpeedIndex)}"
                    : "Lastik",
                i.Quantity, i.UnitPrice, i.DiscountRate, i.VatRate)).ToList();

            var bytes = pdf.GenerateCommercialDocumentPdf(new DocumentPdfModel(
                "Satış Faturası / Belgesi",
                $"SAT-{sale.Id:0000}",
                sale.SoldAt,
                "Müşteri",
                sale.Customer?.Name ?? "Perakende Müşteri",
                sale.Warehouse?.Name ?? "-",
                sale.Status.ToString(),
                sale.Note,
                items));

            await File.WriteAllBytesAsync(sfd.FileName, bytes, ct);
            Notifications.Success("PDF Belge Hazır", $"Kaydedildi: {Path.GetFileName(sfd.FileName)}");
        });
    }

    public override void OnPrintRequested() => _ = ExportSelectedPdfAsync();
}
