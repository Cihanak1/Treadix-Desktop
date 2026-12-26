using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraLayout;
using DevExpress.XtraTab;
using Microsoft.Extensions.DependencyInjection;
using Treadix.Desktop.DevExpress.Services;
using Treadix.Domain.Entities;
using Treadix.Domain.Enums;
using Treadix.Infrastructure.Services;

namespace Treadix.Desktop.DevExpress.Views.Warehouse;

public sealed class WarehouseAndTransferView : BaseModuleControl
{
    private readonly XtraTabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly GridControl _gridTransfers = new();
    private readonly GridView _viewTransfers = new();
    private readonly GridControl _gridWarehouses = new();
    private readonly GridView _viewWarehouses = new();

    public override string ModuleTitle => "Depo ve Transfer Yönetimi";
    public override string ModuleSubtitle => "Depo tanımları, depolar arası stok transferi, onay ve iptal geri alım işlemleri";

    public WarehouseAndTransferView(
        IServiceScopeFactory scopeFactory,
        AppSessionContext session,
        UiNotificationService notifications,
        DevExpressThemeManager themeManager)
        : base(scopeFactory, session, notifications, themeManager)
    {
        var tabTransfers = new XtraTabPage { Text = "Depolar Arası Transferler" };
        var tabWarehouses = new XtraTabPage { Text = "Depo Listesi" };

        // Transfers tab
        var trBar = GridStyleHelper.CreateToolbarPanel(48);
        var trFlow = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, WrapContents = false, BackColor = Color.Transparent };
        trFlow.Controls.Add(TreadixButtonStyles.CreateButton("Yeni Transfer", ButtonVariant.Primary, async (_, _) => await CreateTransferDialogAsync(), "transfer", 128, "Depolar arası yeni transfer başlat"));
        trFlow.Controls.Add(TreadixButtonStyles.CreateButton("Transferi Onayla", ButtonVariant.Secondary, async (s, _) => await TreadixButtonStyles.RunAsync((SimpleButton)s!, ConfirmSelectedTransferAsync, "Onaylanıyor..."), "check", 142, "Seçili transferi onayla ve stokları aktar"));
        trFlow.Controls.Add(TreadixButtonStyles.CreateButton("Transfer İptal", ButtonVariant.Danger, async (s, _) => await TreadixButtonStyles.RunAsync((SimpleButton)s!, CancelSelectedTransferAsync, "İptal ediliyor..."), "close", 130, "Onaylı transferi ters kayıtla iptal et"));
        trFlow.Controls.Add(TreadixButtonStyles.CreateButton("Bekleyeni Sil", ButtonVariant.Danger, async (s, _) => await TreadixButtonStyles.RunAsync((SimpleButton)s!, DeletePendingTransferAsync, "Siliniyor..."), "trash", 124, "Bekleyen transfer taslağını sil"));
        trFlow.Controls.Add(TreadixButtonStyles.CreateButton("Yenile", ButtonVariant.Ghost, async (_, _) => await RefreshDataAsync(), "refresh", 92, "Transfer listesini yenile"));
        trBar.Controls.Add(trFlow);

        GridStyleHelper.ConfigureEnterpriseGrid(_gridTransfers, _viewTransfers);
        var trHost = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 4, 12, 8) };
        trHost.Controls.Add(_gridTransfers);
        tabTransfers.Controls.Add(trHost);
        tabTransfers.Controls.Add(trBar);

        // Warehouses tab
        var whBar = GridStyleHelper.CreateToolbarPanel(48);
        var whFlow = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, WrapContents = false, BackColor = Color.Transparent };
        whFlow.Controls.Add(TreadixButtonStyles.CreateButton("Yeni Depo Ekle", ButtonVariant.Primary, async (_, _) => await AddOrEditWarehouseAsync(null), "plus", 136, "Yeni depo tanımı ekle"));
        whFlow.Controls.Add(TreadixButtonStyles.CreateButton("Depo Düzenle", ButtonVariant.Secondary, async (_, _) => await EditSelectedWarehouseAsync(), "edit", 128, "Seçili depoyu düzenle"));
        whBar.Controls.Add(whFlow);

        GridStyleHelper.ConfigureEnterpriseGrid(_gridWarehouses, _viewWarehouses);
        var whHost = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 4, 12, 8) };
        whHost.Controls.Add(_gridWarehouses);
        tabWarehouses.Controls.Add(whHost);
        tabWarehouses.Controls.Add(whBar);

        _tabs.TabPages.Add(tabTransfers);
        _tabs.TabPages.Add(tabWarehouses);
        Controls.Add(_tabs);
    }

    public override async Task RefreshDataAsync(CancellationToken ct = default)
    {
        await RunSafeAsync(async token =>
        {
            using var scope = ScopeFactory.CreateScope();
            var report = scope.ServiceProvider.GetRequiredService<StockMovementReportService>();
            var master = scope.ServiceProvider.GetRequiredService<MasterDataService>();

            var transfers = await report.GetTransfersAsync(token);
            _gridTransfers.DataSource = transfers.Select(t => new
            {
                t.Id,
                BelgeNo = $"TRF-{t.Id:0000}",
                KaynakDepo = t.SourceWarehouseName,
                HedefDepo = t.DestinationWarehouseName,
                Kalem = t.ItemCount,
                ToplamAdet = t.TotalQuantity,
                Durum = TurkishDisplayLocalizer.DocumentStatusText(t.Status),
                Tarih = t.TransferredAt.ToLocalTime().DateTime,
                Not = t.Note ?? "-"
            }).ToList();
            if (_viewTransfers.Columns["Id"] is { } tid) tid.Visible = false;
            GridStyleHelper.FormatDateColumn(_viewTransfers, "Tarih");

            var warehouses = await master.GetWarehousesAsync(token);
            _gridWarehouses.DataSource = warehouses.Select(w => new
            {
                w.Id,
                Kod = w.Code,
                DepoAdi = w.Name,
                Adres = w.Address ?? "-",
                Varsayilan = w.IsDefault ? "Evet" : "Hayır",
                Aktif = w.Active ? "Aktif" : "Pasif"
            }).ToList();
            if (_viewWarehouses.Columns["Id"] is { } wid) wid.Visible = false;
        });
    }

    private async Task CreateTransferDialogAsync()
    {
        if (!Session.HasPermission("Warehouse.*"))
        {
            Notifications.Warning("Yetkisiz İşlem", "Transfer oluşturma yetkiniz bulunmuyor.");
            return;
        }

        using var scope = ScopeFactory.CreateScope();
        var master = scope.ServiceProvider.GetRequiredService<MasterDataService>();
        var catalog = scope.ServiceProvider.GetRequiredService<ProductCatalogService>();
        var warehouses = await master.GetWarehousesAsync();
        var products = (await catalog.SearchAsync(new Application.Contracts.ProductFilterQuery(PageSize: 200))).Items;

        using var dlg = new XtraForm
        {
            Text = "Yeni Depolar Arası Transfer",
            Size = new Size(520, 340),
            StartPosition = FormStartPosition.CenterParent
        };
        GridStyleHelper.EnableEscapeToClose(dlg);
        var cmbSource = new LookUpEdit();
        LookUpHelper.ConfigureWarehouseLookUp(cmbSource, "Kaynak depo seçin...");
        cmbSource.Properties.DataSource = warehouses;

        var cmbDest = new LookUpEdit();
        LookUpHelper.ConfigureWarehouseLookUp(cmbDest, "Hedef depo seçin...");
        cmbDest.Properties.DataSource = warehouses;

        var cmbProd = new LookUpEdit();
        LookUpHelper.ConfigureProductLookUp(cmbProd, showPurchasePrice: false, showSalePrice: false, nullText: "Transfer edilecek ürünü seçin...");
        cmbProd.Properties.DataSource = products;

        var spQty = new SpinEdit { Value = 1 };
        spQty.Properties.MinValue = 1;
        spQty.Properties.MaxValue = 10000;
        spQty.Properties.IsFloatValue = false;
        GridStyleHelper.StyleEditor(spQty, "Transfer edilecek adet");
        var txtNote = new TextEdit();
        GridStyleHelper.StyleEditor(txtNote, "Transfer açıklaması (isteğe bağlı)");

        if (warehouses.Count >= 2) { cmbSource.EditValue = warehouses[0].Id; cmbDest.EditValue = warehouses[1].Id; }
        if (products.Count > 0) cmbProd.EditValue = products[0].Id;

        var layout = new LayoutControl { Dock = DockStyle.Fill };
        layout.Root.GroupBordersVisible = false;
        layout.Root.AddItem("Kaynak Depo", cmbSource);
        layout.Root.AddItem("Hedef Depo", cmbDest);
        layout.Root.AddItem("Ürün (SKU)", cmbProd);
        layout.Root.AddItem("Transfer Miktarı", spQty);
        layout.Root.AddItem("Açıklama", txtNote);

        var footer = new PanelControl { Dock = DockStyle.Bottom, Height = 46, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(10, 6, 10, 6) };
        var btnOk = GridStyleHelper.CreateToolbarButton("Oluştur", (_, _) => { dlg.DialogResult = DialogResult.OK; dlg.Close(); }, primary: true, width: 100);
        btnOk.Dock = DockStyle.Right;
        footer.Controls.Add(btnOk);
        dlg.Controls.Add(layout);
        dlg.Controls.Add(footer);

        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        if (cmbSource.EditValue is not long src || cmbDest.EditValue is not long dst || cmbProd.EditValue is not long pid) return;

        await RunSafeAsync(async ct =>
        {
            using var s = ScopeFactory.CreateScope();
            var crud = s.ServiceProvider.GetRequiredService<DocumentQueryAndCrudService>();
            var tr = await crud.CreateTransferAsync(src, dst, Session.UserId, [(pid, (int)spQty.Value)], txtNote.Text, ct);
            Notifications.Success("Transfer Oluşturuldu", $"TRF-{tr.Id:0000} beklemede olarak kaydedildi.");
            await RefreshDataAsync(ct);
        });
    }

    private async Task<ButtonActionOutcome> ConfirmSelectedTransferAsync()
    {
        if (_viewTransfers.FocusedRowHandle < 0) return ButtonActionOutcome.NoOperation;
        var id = (long)_viewTransfers.GetRowCellValue(_viewTransfers.FocusedRowHandle, "Id");
        return await RunSafeOutcomeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var wf = scope.ServiceProvider.GetRequiredService<DocumentWorkflowService>();
            await wf.ConfirmTransferAsync(id, Session.UserId, ct);
            Notifications.Success("Transfer Onaylandı", $"TRF-{id:0000} depo stoklarına yansıtıldı.");
            await RefreshDataAsync(ct);
        }, "Transfer Onay Hatası");
    }

    private async Task<ButtonActionOutcome> CancelSelectedTransferAsync()
    {
        if (_viewTransfers.FocusedRowHandle < 0) return ButtonActionOutcome.NoOperation;
        var id = (long)_viewTransfers.GetRowCellValue(_viewTransfers.FocusedRowHandle, "Id");
        if (!Notifications.Confirm("Transfer İptali", $"TRF-{id:0000} transferini iptal edip stokları geri almak istiyor musunuz?"))
            return ButtonActionOutcome.Cancelled;

        return await RunSafeOutcomeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var crud = scope.ServiceProvider.GetRequiredService<DocumentQueryAndCrudService>();
            await crud.CancelTransferAsync(id, Session.UserId, ct);
            Notifications.Info("Transfer İptal Edildi", $"TRF-{id:0000} iptal edildi ve stoklar geri alındı.");
            await RefreshDataAsync(ct);
        }, "Transfer İptal Hatası");
    }

    private async Task<ButtonActionOutcome> DeletePendingTransferAsync()
    {
        if (_viewTransfers.FocusedRowHandle < 0) return ButtonActionOutcome.NoOperation;
        var id = (long)_viewTransfers.GetRowCellValue(_viewTransfers.FocusedRowHandle, "Id");
        return await RunSafeOutcomeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var crud = scope.ServiceProvider.GetRequiredService<DocumentQueryAndCrudService>();
            await crud.DeletePendingTransferAsync(id, ct);
            Notifications.Info("Transfer Silindi", $"TRF-{id:0000} silindi.");
            await RefreshDataAsync(ct);
        });
    }

    private async Task EditSelectedWarehouseAsync()
    {
        if (_viewWarehouses.FocusedRowHandle < 0) return;
        var id = (long)_viewWarehouses.GetRowCellValue(_viewWarehouses.FocusedRowHandle, "Id");
        using var scope = ScopeFactory.CreateScope();
        var master = scope.ServiceProvider.GetRequiredService<MasterDataService>();
        var wh = (await master.GetWarehousesAsync()).FirstOrDefault(w => w.Id == id);
        if (wh is not null) await AddOrEditWarehouseAsync(wh);
    }

    private async Task AddOrEditWarehouseAsync(Domain.Entities.Warehouse? existing)
    {
        using var dlg = new XtraForm
        {
            Text = existing is null ? "Yeni Depo" : $"Depo Düzenle ({existing.Code})",
            Size = new Size(440, 260),
            StartPosition = FormStartPosition.CenterParent
        };
        GridStyleHelper.EnableEscapeToClose(dlg);
        var txtCode = new TextEdit { Text = existing?.Code ?? string.Empty };
        var txtName = new TextEdit { Text = existing?.Name ?? string.Empty };
        var txtAddr = new TextEdit { Text = existing?.Address ?? string.Empty };
        var chkDef = new CheckEdit { Text = "Varsayılan Depo", Checked = existing?.IsDefault ?? false };

        var layout = new LayoutControl { Dock = DockStyle.Fill };
        layout.Root.GroupBordersVisible = false;
        layout.Root.AddItem("Depo Kodu*", txtCode);
        layout.Root.AddItem("Depo Adı*", txtName);
        layout.Root.AddItem("Adres", txtAddr);
        layout.Root.AddItem("", chkDef);

        var footer = new PanelControl { Dock = DockStyle.Bottom, Height = 46, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(10, 6, 10, 6) };
        var btnSave = GridStyleHelper.CreateToolbarButton("Kaydet", (_, _) => { dlg.DialogResult = DialogResult.OK; dlg.Close(); }, primary: true, width: 100);
        btnSave.Dock = DockStyle.Right;
        footer.Controls.Add(btnSave);
        dlg.Controls.Add(layout);
        dlg.Controls.Add(footer);

        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        await RunSafeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var master = scope.ServiceProvider.GetRequiredService<MasterDataService>();
            await master.SaveWarehouseAsync(new Domain.Entities.Warehouse
            {
                Id = existing?.Id ?? 0,
                Code = txtCode.Text,
                Name = txtName.Text,
                Address = txtAddr.Text,
                IsDefault = chkDef.Checked,
                Active = true
            }, ct);
            Notifications.Success("Depo Kaydedildi", $"{txtName.Text} kaydedildi.");
            await RefreshDataAsync(ct);
        });
    }
}
