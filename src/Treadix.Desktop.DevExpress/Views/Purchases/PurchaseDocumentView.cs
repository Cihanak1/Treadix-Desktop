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

namespace Treadix.Desktop.DevExpress.Views.Purchases;

public sealed class PurchaseDocumentView : BaseModuleControl
{
    private readonly GridControl _grid = new();
    private readonly GridView _view = new();
    private readonly LabelControl _lblSummaryStrip = new();

    public override string ModuleTitle => "Alış İşlemleri";
    public override string ModuleSubtitle => "Tedarikçi satın alma siparişleri, maliyet hesaplama, stok girişi ve iptal yönetimi";

    public PurchaseDocumentView(
        IServiceScopeFactory scopeFactory,
        AppSessionContext session,
        UiNotificationService notifications,
        DevExpressThemeManager themeManager)
        : base(scopeFactory, session, notifications, themeManager)
    {
        var toolbar = GridStyleHelper.CreateToolbarPanel(48);
        var flow = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, WrapContents = false, BackColor = Color.Transparent };
        flow.Controls.Add(GridStyleHelper.CreateToolbarButton("Yeni Alış", (_, _) => OnNewRequested(), primary: true, width: 106));
        flow.Controls.Add(GridStyleHelper.CreateToolbarButton("Alışı Onayla", async (_, _) => await ConfirmSelectedAsync(), width: 112));
        flow.Controls.Add(GridStyleHelper.CreateToolbarButton("Alışı İptal Et", async (_, _) => await CancelSelectedAsync(), width: 112));
        flow.Controls.Add(GridStyleHelper.CreateToolbarButton("PDF Belge", async (_, _) => await ExportPdfAsync(), width: 102));
        flow.Controls.Add(GridStyleHelper.CreateToolbarButton("Yenile", async (_, _) => await RefreshDataAsync(), width: 78));
        toolbar.Controls.Add(flow);

        GridStyleHelper.ConfigureEnterpriseGrid(_grid, _view);
        var summaryBar = new PanelControl { Dock = DockStyle.Top, Height = 42, BorderStyle = BorderStyles.Simple, Padding = new Padding(12, 8, 12, 8) };
        _lblSummaryStrip.Dock = DockStyle.Fill;
        _lblSummaryStrip.Font = new Font("Consolas", 9.5f, FontStyle.Bold);
        summaryBar.Controls.Add(_lblSummaryStrip);

        var host = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 6, 12, 8) };
        host.Controls.Add(_grid);
        Controls.Add(host);
        Controls.Add(summaryBar);
        Controls.Add(toolbar);
    }

    public override async Task RefreshDataAsync(CancellationToken ct = default)
    {
        await RunSafeAsync(async token =>
        {
            using var scope = ScopeFactory.CreateScope();
            var crud = scope.ServiceProvider.GetRequiredService<DocumentQueryAndCrudService>();
            var result = await crud.FilterPurchaseOrdersAsync(new DocumentFilterRequest(PageSize: 200), token);

            _grid.DataSource = result.Items.Select(p => new
            {
                p.Id,
                BelgeNo = $"ALS-{p.Id:0000}",
                Tedarikci = p.SupplierName,
                Depo = p.WarehouseName,
                Kalem = p.ItemCount,
                GenelToplam = p.GrandTotal,
                Durum = TurkishDisplayLocalizer.DocumentStatusText(p.Status),
                Tarih = p.OrderedAt.ToLocalTime().DateTime,
                Not = p.Note ?? "-"
            }).ToList();

            if (_view.Columns["Id"] is { } idc) idc.Visible = false;
            if (_view.Columns["Tedarikci"] is { } sc) sc.Caption = "Tedarikçi";
            if (_view.Columns["GenelToplam"] is { } tc) { tc.Caption = "Genel Toplam (₺)"; GridStyleHelper.FormatCurrencyColumn(_view, "GenelToplam"); }
            GridStyleHelper.FormatDateColumn(_view, "Tarih");

            var confirmed = result.Items.Count(p => p.Status is DocumentStatus.Confirmed or DocumentStatus.Received);
            var pending = result.Items.Count(p => p.Status == DocumentStatus.Pending);
            var total = result.Items.Where(p => p.Status is DocumentStatus.Confirmed or DocumentStatus.Received).Sum(p => p.GrandTotal);
            _lblSummaryStrip.Text = $"Toplam Belge: {result.TotalCount}   |   Onaylı: {confirmed}   |   Bekleyen: {pending}   |   Onaylı Alış Toplamı: {total:N2} ₺";
        });
    }

    public override void OnNewRequested()
    {
        if (!Session.HasPermission("Purchase.*"))
        {
            Notifications.Warning("Yetkisiz İşlem", "Alış belgesi oluşturma yetkiniz bulunmuyor.");
            return;
        }
        using var form = new PurchaseEditorForm(ScopeFactory, Session);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            Notifications.Success("Alış Belgesi", form.AutoConfirmed
                ? $"ALS-{form.CreatedPurchaseId:0000} onaylandı ve stoklara eklendi."
                : $"ALS-{form.CreatedPurchaseId:0000} taslak olarak kaydedildi.");
            _ = RefreshDataAsync();
        }
    }

    private long? SelectedId => _view.FocusedRowHandle >= 0 && _view.GetRowCellValue(_view.FocusedRowHandle, "Id") is long id ? id : null;

    private async Task ConfirmSelectedAsync()
    {
        var id = SelectedId;
        if (!id.HasValue) return;
        await RunSafeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var wf = scope.ServiceProvider.GetRequiredService<DocumentWorkflowService>();
            await wf.ConfirmPurchaseOrderAsync(id.Value, Session.UserId, ct);
            Notifications.Success("Alış Onaylandı", $"ALS-{id.Value:0000} onaylandı ve stok güncellendi.");
            await RefreshDataAsync(ct);
        }, "Alış Onay Hatası");
    }

    private async Task CancelSelectedAsync()
    {
        var id = SelectedId;
        if (!id.HasValue) return;
        if (!Notifications.Confirm("Alış İptali", $"ALS-{id.Value:0000} belgesini iptal edip stok girişini geri almak istiyor musunuz?"))
            return;

        await RunSafeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var crud = scope.ServiceProvider.GetRequiredService<DocumentQueryAndCrudService>();
            await crud.CancelPurchaseOrderAsync(id.Value, Session.UserId, ct);
            Notifications.Info("Alış İptal Edildi", $"ALS-{id.Value:0000} iptal edildi ve stok geri alındı.");
            await RefreshDataAsync(ct);
        }, "Alış İptal Hatası");
    }

    private async Task ExportPdfAsync()
    {
        var id = SelectedId;
        if (!id.HasValue) return;
        using var sfd = new SaveFileDialog { Filter = "PDF Belgesi (*.pdf)|*.pdf", FileName = $"Treadix_Alis_ALS-{id.Value:0000}.pdf" };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        await RunSafeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var crud = scope.ServiceProvider.GetRequiredService<DocumentQueryAndCrudService>();
            var pdf = scope.ServiceProvider.GetRequiredService<PdfDocumentGenerator>();
            var po = await crud.GetPurchaseDetailAsync(id.Value, ct) ?? throw new InvalidOperationException("Alış belgesi bulunamadı.");

            var items = po.Items.Select(i => new DocumentPdfItem(
                i.Product?.Code ?? "-",
                i.Product is not null
                    ? $"{i.Product.Brand?.Name} {TireSizeParser.Format(i.Product.Width, i.Product.Height, i.Product.Radius, i.Product.LoadIndex, i.Product.SpeedIndex)}"
                    : "Lastik",
                i.Quantity, i.UnitPrice, i.DiscountRate, i.VatRate)).ToList();

            var bytes = pdf.GenerateCommercialDocumentPdf(new DocumentPdfModel(
                "Satın Alma Belgesi", $"ALS-{po.Id:0000}", po.OrderedAt,
                "Tedarikçi", po.Supplier?.Name ?? "-", po.Warehouse?.Name ?? "-",
                po.Status.ToString(), po.Note, items));
            await File.WriteAllBytesAsync(sfd.FileName, bytes, ct);
            Notifications.Success("PDF Hazır", $"Kaydedildi: {Path.GetFileName(sfd.FileName)}");
        });
    }

    public override void OnPrintRequested() => _ = ExportPdfAsync();
}
