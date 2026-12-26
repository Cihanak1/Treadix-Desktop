using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Microsoft.Extensions.DependencyInjection;
using Treadix.Desktop.DevExpress.Services;
using Treadix.Infrastructure.Services;

namespace Treadix.Desktop.DevExpress.Views.Warehouse;

public sealed class InventoryCountView : BaseModuleControl
{
    private readonly GridControl _grid = new();
    private readonly GridView _view = new();

    public override string ModuleTitle => "Fiziksel Stok Sayımı";
    public override string ModuleSubtitle => "Depo bazlı fiziksel sayım, sistem-sayım fark tespiti ve otomatik stok düzeltme";

    public InventoryCountView(
        IServiceScopeFactory scopeFactory,
        AppSessionContext session,
        UiNotificationService notifications,
        DevExpressThemeManager themeManager)
        : base(scopeFactory, session, notifications, themeManager)
    {
        var toolbar = GridStyleHelper.CreateToolbarPanel(48);
        var flow = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, WrapContents = false, BackColor = Color.Transparent };
        flow.Controls.Add(TreadixButtonStyles.CreateButton("Yeni Sayım Başlat", ButtonVariant.Primary, async (_, _) => await CreateCountAsync(), "count", 148, "Depo için yeni fiziksel sayım başlat"));
        flow.Controls.Add(TreadixButtonStyles.CreateButton("Sayımı Onayla", ButtonVariant.Secondary, async (s, _) => await TreadixButtonStyles.RunAsync((SimpleButton)s!, ConfirmSelectedCountAsync, "Onaylanıyor..."), "check", 134, "Sayım farklarını stoklara yansıt"));
        flow.Controls.Add(TreadixButtonStyles.CreateButton("Bekleyeni Sil", ButtonVariant.Danger, async (s, _) => await TreadixButtonStyles.RunAsync((SimpleButton)s!, DeleteSelectedCountAsync, "Siliniyor..."), "trash", 124, "Bekleyen sayım taslağını sil"));
        flow.Controls.Add(TreadixButtonStyles.CreateButton("Yenile", ButtonVariant.Ghost, async (_, _) => await RefreshDataAsync(), "refresh", 92, "Sayım listesini yenile"));
        toolbar.Controls.Add(flow);

        GridStyleHelper.ConfigureEnterpriseGrid(_grid, _view);
        _view.RowCellStyle += OnRowCellStyle;

        var host = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 4, 12, 8) };
        host.Controls.Add(_grid);
        Controls.Add(host);
        Controls.Add(toolbar);
    }

    public override async Task RefreshDataAsync(CancellationToken ct = default)
    {
        await RunSafeAsync(async token =>
        {
            using var scope = ScopeFactory.CreateScope();
            var report = scope.ServiceProvider.GetRequiredService<StockMovementReportService>();
            var counts = await report.GetInventoryCountsAsync(token);

            _grid.DataSource = counts.Select(c => new
            {
                c.Id,
                BelgeNo = $"SYM-{c.Id:0000}",
                Depo = c.WarehouseName,
                Kalem = c.ItemCount,
                ToplamFark = c.TotalDifference,
                Durum = TurkishDisplayLocalizer.DocumentStatusText(c.Status),
                Tarih = c.CountedAt.ToLocalTime().DateTime,
                Not = c.Note ?? "-"
            }).ToList();

            if (_view.Columns["Id"] is { } idc) idc.Visible = false;
            if (_view.Columns["ToplamFark"] is { } fc) fc.Caption = "Toplam Fark";
            GridStyleHelper.FormatDateColumn(_view, "Tarih");
        });
    }

    private void OnRowCellStyle(object sender, RowCellStyleEventArgs e)
    {
        if (e.Column.FieldName != "ToplamFark" || e.CellValue is not int diff) return;
        if (diff < 0) e.Appearance.ForeColor = ThemeManager.StatusDanger;
        else if (diff > 0) e.Appearance.ForeColor = ThemeManager.StatusSuccess;
    }

    private async Task CreateCountAsync()
    {
        if (!Session.HasPermission("Warehouse.*"))
        {
            Notifications.Warning("Yetkisiz İşlem", "Sayım başlatma yetkiniz bulunmuyor.");
            return;
        }

        using var scope = ScopeFactory.CreateScope();
        var master = scope.ServiceProvider.GetRequiredService<MasterDataService>();
        var report = scope.ServiceProvider.GetRequiredService<StockMovementReportService>();
        var warehouses = await master.GetWarehousesAsync();
        if (warehouses.Count == 0) return;

        using var dlg = new XtraForm
        {
            Text = "Yeni Fiziksel Stok Sayımı",
            Size = new Size(700, 480),
            StartPosition = FormStartPosition.CenterParent
        };
        GridStyleHelper.EnableEscapeToClose(dlg);

        var top = GridStyleHelper.CreateToolbarPanel(44);
        var cmbWh = new LookUpEdit { Width = 240 };
        LookUpHelper.ConfigureWarehouseLookUp(cmbWh, "Sayım yapılacak depoyu seçin...");
        cmbWh.Properties.DataSource = warehouses;
        var txtNote = new TextEdit { Width = 260 };
        txtNote.Properties.NullValuePrompt = "Sayım açıklaması...";
        txtNote.Properties.NullValuePromptShowForEmptyValue = true;
        GridStyleHelper.StyleEditor(txtNote, "Sayım notu (isteğe bağlı)");
        var flow = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, WrapContents = false, BackColor = Color.Transparent };
        flow.Controls.Add(new LabelControl { Text = "Depo:", Margin = new Padding(0, 8, 6, 0) });
        flow.Controls.Add(cmbWh);
        flow.Controls.Add(txtNote);
        top.Controls.Add(flow);

        var grid = new GridControl();
        var view = new GridView();
        GridStyleHelper.ConfigureEnterpriseGrid(grid, view, editable: true);

        var rows = new System.ComponentModel.BindingList<CountEntryRow>();
        async Task LoadWarehouseRows(long whId)
        {
            rows.Clear();
            var stockRows = await report.GetWarehouseStockOverviewAsync(whId);
            foreach (var r in stockRows)
                rows.Add(new CountEntryRow { ProductId = r.ProductId, SKU = r.ProductCode, Ebat = r.TireSize, SistemStok = r.Quantity, SayilanStok = r.Quantity });
            grid.DataSource = rows;
            if (view.Columns["ProductId"] is { } pc) pc.Visible = false;
            if (view.Columns["SKU"] is { } sc) sc.OptionsColumn.AllowEdit = false;
            if (view.Columns["Ebat"] is { } ec) ec.OptionsColumn.AllowEdit = false;
            if (view.Columns["SistemStok"] is { } stc) stc.OptionsColumn.AllowEdit = false;
            if (view.Columns["Fark"] is { } fc) fc.OptionsColumn.AllowEdit = false;
        }

        cmbWh.EditValueChanged += async (_, _) =>
        {
            if (cmbWh.EditValue is long whId) await LoadWarehouseRows(whId);
        };
        cmbWh.EditValue = warehouses[0].Id;

        var footer = new PanelControl { Dock = DockStyle.Bottom, Height = 46, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(10, 6, 10, 6) };
        var btnSave = GridStyleHelper.CreateToolbarButton("Sayımı Kaydet", (_, _) => { dlg.DialogResult = DialogResult.OK; dlg.Close(); }, primary: true, width: 120);
        btnSave.Dock = DockStyle.Right;
        footer.Controls.Add(btnSave);

        dlg.Controls.Add(grid);
        dlg.Controls.Add(top);
        dlg.Controls.Add(footer);

        if (dlg.ShowDialog(this) != DialogResult.OK || cmbWh.EditValue is not long selectedWh || rows.Count == 0)
            return;

        await RunSafeAsync(async ct =>
        {
            using var s = ScopeFactory.CreateScope();
            var crud = s.ServiceProvider.GetRequiredService<DocumentQueryAndCrudService>();
            var items = rows.Select(r => (r.ProductId, r.SayilanStok)).ToList();
            var created = await crud.CreateInventoryCountAsync(selectedWh, Session.UserId, items, txtNote.Text, ct);
            Notifications.Success("Sayım Oluşturuldu", $"SYM-{created.Id:0000} beklemede olarak kaydedildi.");
            await RefreshDataAsync(ct);
        });
    }

    private async Task<ButtonActionOutcome> ConfirmSelectedCountAsync()
    {
        if (_view.FocusedRowHandle < 0) return ButtonActionOutcome.NoOperation;
        var id = (long)_view.GetRowCellValue(_view.FocusedRowHandle, "Id");
        return await RunSafeOutcomeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var wf = scope.ServiceProvider.GetRequiredService<DocumentWorkflowService>();
            await wf.ConfirmInventoryCountAsync(id, Session.UserId, ct);
            Notifications.Success("Sayım Onaylandı", $"SYM-{id:0000} farkları stoklara işlendi.");
            await RefreshDataAsync(ct);
        }, "Sayım Onay Hatası");
    }

    private async Task<ButtonActionOutcome> DeleteSelectedCountAsync()
    {
        if (_view.FocusedRowHandle < 0) return ButtonActionOutcome.NoOperation;
        var id = (long)_view.GetRowCellValue(_view.FocusedRowHandle, "Id");
        return await RunSafeOutcomeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var crud = scope.ServiceProvider.GetRequiredService<DocumentQueryAndCrudService>();
            await crud.DeletePendingInventoryCountAsync(id, ct);
            Notifications.Info("Sayım Silindi", $"SYM-{id:0000} silindi.");
            await RefreshDataAsync(ct);
        });
    }

    private sealed class CountEntryRow
    {
        [System.ComponentModel.Browsable(false)]
        public long ProductId { get; set; }
        public string SKU { get; set; } = string.Empty;
        public string Ebat { get; set; } = string.Empty;
        public int SistemStok { get; set; }
        public int SayilanStok { get; set; }
        public int Fark => SayilanStok - SistemStok;
    }
}
