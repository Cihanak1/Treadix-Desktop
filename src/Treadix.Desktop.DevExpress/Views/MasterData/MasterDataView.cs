using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraLayout;
using DevExpress.XtraTab;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Treadix.Desktop.DevExpress.Services;
using Treadix.Domain.Entities;
using Treadix.Infrastructure.Services;

namespace Treadix.Desktop.DevExpress.Views.MasterData;

public sealed class MasterDataView : BaseModuleControl
{
    private readonly XtraTabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly GridControl _gridBrands = new(); private readonly GridView _viewBrands = new();
    private readonly GridControl _gridSeasons = new(); private readonly GridView _viewSeasons = new();
    private readonly GridControl _gridPatterns = new(); private readonly GridView _viewPatterns = new();
    private readonly GridControl _gridWarehouses = new(); private readonly GridView _viewWarehouses = new();
    private readonly GridControl _gridSuppliers = new(); private readonly GridView _viewSuppliers = new();
    private readonly GridControl _gridCustomers = new(); private readonly GridView _viewCustomers = new();

    public override string ModuleTitle => "Ana Veri Yönetimi";
    public override string ModuleSubtitle => "Marka, mevsim, desen, depo, tedarikçi ve müşteri kayıtları";

    public MasterDataView(
        IServiceScopeFactory scopeFactory,
        AppSessionContext session,
        UiNotificationService notifications,
        DevExpressThemeManager themeManager)
        : base(scopeFactory, session, notifications, themeManager)
    {
        AddTab("Markalar", "Yeni Marka", _gridBrands, _viewBrands, async () => await AddBrandAsync(), async () => await DeleteBrandAsync());
        AddTab("Mevsimler", "Yeni Mevsim", _gridSeasons, _viewSeasons, async () => await AddSeasonAsync(), null);
        AddTab("Desenler", "Yeni Desen", _gridPatterns, _viewPatterns, async () => await AddPatternAsync(), null);
        AddTab("Depolar", "Yeni Depo", _gridWarehouses, _viewWarehouses, async () => await AddWarehouseAsync(), null);
        AddTab("Tedarikçiler", "Yeni Tedarikçi", _gridSuppliers, _viewSuppliers, async () => await AddSupplierAsync(), null);
        AddTab("Müşteriler", "Yeni Müşteri", _gridCustomers, _viewCustomers, async () => await AddCustomerAsync(), null);

        Controls.Add(_tabs);
    }

    private void AddTab(string title, string addButtonText, GridControl grid, GridView view, Func<Task> onAdd, Func<Task>? onDelete)
    {
        var page = new XtraTabPage { Text = title };
        var bar = GridStyleHelper.CreateToolbarPanel(46);
        var flow = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, WrapContents = false, BackColor = Color.Transparent };
        flow.Controls.Add(TreadixButtonStyles.CreateButton(addButtonText, ButtonVariant.Primary, async (_, _) => await onAdd(), "plus", 136, $"{title} listesine yeni kayıt ekle"));
        if (onDelete is not null)
            flow.Controls.Add(TreadixButtonStyles.CreateButton("Sil", ButtonVariant.Danger, async (_, _) => await onDelete(), "trash", 86, "Seçili kaydı sil"));
        flow.Controls.Add(TreadixButtonStyles.CreateButton("Yenile", ButtonVariant.Ghost, async (_, _) => await RefreshDataAsync(), "refresh", 92, "Listeyi yenile"));
        bar.Controls.Add(flow);

        GridStyleHelper.ConfigureEnterpriseGrid(grid, view);
        var host = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 4, 12, 8) };
        host.Controls.Add(grid);
        page.Controls.Add(host);
        page.Controls.Add(bar);
        _tabs.TabPages.Add(page);
    }

    public override async Task RefreshDataAsync(CancellationToken ct = default)
    {
        await RunSafeAsync(async token =>
        {
            using var scope = ScopeFactory.CreateScope();
            var master = scope.ServiceProvider.GetRequiredService<MasterDataService>();

            var brands = (await master.GetBrandsAsync(pageSize: 200, ct: token)).Items;
            _gridBrands.DataSource = brands.Select(b => new { b.Id, Marka = b.Name, Durum = b.Active ? "Aktif" : "Pasif" }).ToList();
            HideId(_viewBrands);

            var seasons = await master.GetSeasonsAsync(token);
            _gridSeasons.DataSource = seasons.Select(s => new { s.Id, Mevsim = s.Name }).ToList();
            HideId(_viewSeasons);

            var patterns = await master.GetPatternsAsync(ct: token);
            _gridPatterns.DataSource = patterns.Select(p => new { p.Id, Marka = p.Brand?.Name ?? "-", Desen = p.Name, Mevsim = p.Season?.Name ?? "-" }).ToList();
            HideId(_viewPatterns);

            var warehouses = await master.GetWarehousesAsync(token);
            _gridWarehouses.DataSource = warehouses.Select(w => new { w.Id, Kod = w.Code, Ad = w.Name, Adres = w.Address ?? "-", Varsayilan = w.IsDefault ? "Evet" : "Hayır" }).ToList();
            HideId(_viewWarehouses);

            var suppliers = (await master.GetSuppliersAsync(pageSize: 200, ct: token)).Items;
            _gridSuppliers.DataSource = suppliers.Select(s => new { s.Id, Kod = s.Code, Unvan = s.Name, VergiNo = s.TaxNumber, Telefon = s.Phone ?? "-", Eposta = s.Email ?? "-" }).ToList();
            HideId(_viewSuppliers);

            var customers = (await master.GetCustomersAsync(pageSize: 200, ct: token)).Items;
            _gridCustomers.DataSource = customers.Select(c => new { c.Id, Kod = c.Code, Unvan = c.Name, VergiNo = c.TaxNumber, Telefon = c.Phone ?? "-", Bakiye = c.Balance }).ToList();
            HideId(_viewCustomers);
            GridStyleHelper.FormatCurrencyColumn(_viewCustomers, "Bakiye");
        });
    }

    private static void HideId(GridView view)
    {
        if (view.Columns["Id"] is { } c) c.Visible = false;
    }

    private async Task AddBrandAsync()
    {
        var name = XtraInputBox.Show("Yeni marka adını girin:", "Yeni Marka", "");
        if (string.IsNullOrWhiteSpace(name)) return;
        await SaveValidatedAsync(async (m, ct) => await m.SaveBrandAsync(new Brand { Name = name, Active = true }, ct), "Marka eklendi.");
    }

    private async Task DeleteBrandAsync()
    {
        if (_viewBrands.FocusedRowHandle < 0) return;
        var id = (long)_viewBrands.GetRowCellValue(_viewBrands.FocusedRowHandle, "Id");
        if (!Notifications.Confirm("Marka Sil", "Seçili markayı silmek istiyor musunuz?")) return;
        await SaveValidatedAsync(async (m, ct) => await m.DeleteBrandAsync(id, ct), "Marka silindi.");
    }

    private async Task AddSeasonAsync()
    {
        var name = XtraInputBox.Show("Yeni mevsim adını girin:", "Yeni Mevsim", "");
        if (string.IsNullOrWhiteSpace(name)) return;
        await SaveValidatedAsync(async (m, ct) => await m.SaveSeasonAsync(new Season { Name = name }, ct), "Mevsim eklendi.");
    }

    private async Task AddPatternAsync()
    {
        using var scope = ScopeFactory.CreateScope();
        var master = scope.ServiceProvider.GetRequiredService<MasterDataService>();
        var brands = (await master.GetBrandsAsync(pageSize: 200)).Items;
        var seasons = await master.GetSeasonsAsync();

        var cmbBrand = new LookUpEdit();
        LookUpHelper.ConfigureSimpleNameLookUp(cmbBrand, "Marka", "Marka seçin...", popupWidth: 240);
        cmbBrand.Properties.DataSource = brands;

        var cmbSeason = new LookUpEdit();
        LookUpHelper.ConfigureSimpleNameLookUp(cmbSeason, "Mevsim", "Mevsim seçin...", popupWidth: 220);
        cmbSeason.Properties.DataSource = seasons;

        var txtName = new TextEdit();
        GridStyleHelper.StyleEditor(txtName, "Desen / seri adı");
        if (brands.Count > 0) cmbBrand.EditValue = brands[0].Id;
        if (seasons.Count > 0) cmbSeason.EditValue = seasons[0].Id;

        if (!ShowSimpleDialog("Yeni Desen", [("Marka", cmbBrand), ("Mevsim", cmbSeason), ("Desen Adı*", txtName)])) return;
        if (cmbBrand.EditValue is not long bid || cmbSeason.EditValue is not long sid) return;

        await SaveValidatedAsync(async (m, ct) => await m.SavePatternAsync(new Pattern { BrandId = bid, SeasonId = sid, Name = txtName.Text, Active = true }, ct), "Desen eklendi.");
    }

    private async Task AddWarehouseAsync()
    {
        var txtCode = new TextEdit(); var txtName = new TextEdit(); var txtAddr = new TextEdit();
        if (!ShowSimpleDialog("Yeni Depo", [("Kod*", txtCode), ("Depo Adı*", txtName), ("Adres", txtAddr)])) return;
        await SaveValidatedAsync(async (m, ct) => await m.SaveWarehouseAsync(new Domain.Entities.Warehouse { Code = txtCode.Text, Name = txtName.Text, Address = txtAddr.Text, Active = true }, ct), "Depo eklendi.");
    }

    private async Task AddSupplierAsync()
    {
        var txtCode = new TextEdit(); var txtName = new TextEdit(); var txtTax = new TextEdit(); var txtPhone = new TextEdit(); var txtMail = new TextEdit();
        if (!ShowSimpleDialog("Yeni Tedarikçi", [("Kod*", txtCode), ("Unvan*", txtName), ("Vergi No (10-11 hane)*", txtTax), ("Telefon", txtPhone), ("E-posta", txtMail)])) return;
        await SaveValidatedAsync(async (m, ct) => await m.SaveSupplierAsync(new Supplier { Code = txtCode.Text, Name = txtName.Text, TaxNumber = txtTax.Text, Phone = txtPhone.Text, Email = txtMail.Text, Active = true }, ct), "Tedarikçi eklendi.");
    }

    private async Task AddCustomerAsync()
    {
        var txtCode = new TextEdit(); var txtName = new TextEdit(); var txtTax = new TextEdit(); var txtPhone = new TextEdit(); var txtMail = new TextEdit();
        if (!ShowSimpleDialog("Yeni Müşteri", [("Kod*", txtCode), ("Unvan*", txtName), ("Vergi / TCKN*", txtTax), ("Telefon", txtPhone), ("E-posta", txtMail)])) return;
        await SaveValidatedAsync(async (m, ct) => await m.SaveCustomerAsync(new Customer { Code = txtCode.Text, Name = txtName.Text, TaxNumber = txtTax.Text, Phone = txtPhone.Text, Email = txtMail.Text, Active = true }, ct), "Müşteri eklendi.");
    }

    private bool ShowSimpleDialog(string title, (string Label, Control Editor)[] fields)
    {
        using var dlg = new XtraForm { Text = title, Size = new Size(440, 120 + fields.Length * 42), StartPosition = FormStartPosition.CenterParent };
        GridStyleHelper.EnableEscapeToClose(dlg);
        var layout = new LayoutControl { Dock = DockStyle.Fill };
        layout.Root.GroupBordersVisible = false;
        foreach (var (lbl, ed) in fields) layout.Root.AddItem(lbl, ed);
        var footer = new PanelControl { Dock = DockStyle.Bottom, Height = 46, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(10, 6, 10, 6) };
        var btnOk = GridStyleHelper.CreateToolbarButton("Kaydet", (_, _) => { dlg.DialogResult = DialogResult.OK; dlg.Close(); }, primary: true, width: 100);
        btnOk.Dock = DockStyle.Right;
        footer.Controls.Add(btnOk);
        dlg.Controls.Add(layout);
        dlg.Controls.Add(footer);
        return dlg.ShowDialog(this) == DialogResult.OK;
    }

    private async Task SaveValidatedAsync(Func<MasterDataService, CancellationToken, Task> op, string successMsg)
    {
        await RunSafeAsync(async ct =>
        {
            try
            {
                using var scope = ScopeFactory.CreateScope();
                var master = scope.ServiceProvider.GetRequiredService<MasterDataService>();
                await op(master, ct);
                Notifications.Success("Ana Veri", successMsg);
                await RefreshDataAsync(ct);
            }
            catch (ValidationException vex)
            {
                Notifications.Error("Doğrulama Hatası", string.Join(Environment.NewLine, vex.Errors.Select(e => $"• {e.ErrorMessage}")));
            }
        });
    }
}
