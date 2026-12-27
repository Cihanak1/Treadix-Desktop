using System.ComponentModel;
using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Microsoft.Extensions.DependencyInjection;
using Treadix.Application.Contracts;
using Treadix.Desktop.DevExpress.Services;
using Treadix.Domain.Finance;
using Treadix.Infrastructure.Services;

namespace Treadix.Desktop.DevExpress.Views.Purchases;

public sealed class PurchaseEditorForm : XtraForm
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly AppSessionContext _session;

    private readonly LookUpEdit _cmbSupplier = new();
    private readonly LookUpEdit _cmbWarehouse = new();
    private readonly LookUpEdit _cmbProduct = new();
    private readonly SpinEdit _spQty = new() { Value = 4 };
    private readonly SpinEdit _spDiscount = new() { Value = 0 };
    private readonly TextEdit _txtNote = new();
    private readonly GridControl _grid = new();
    private readonly GridView _view = new();
    private readonly LabelControl _lblTotals = new();

    private readonly BindingList<PurchaseLineRow> _lines = [];
    private IReadOnlyList<ProductCatalogItemDto> _products = [];
    private SimpleButton _btnConfirm = null!;
    private SimpleButton _btnDraft = null!;
    private SimpleButton _btnCancel = null!;
    private bool _isSaving;

    public long CreatedPurchaseId { get; private set; }
    public bool AutoConfirmed { get; private set; }
    public bool IsSaving => _isSaving;

    public PurchaseEditorForm(IServiceScopeFactory scopeFactory, AppSessionContext session)
    {
        _scopeFactory = scopeFactory;
        _session = session;

        Text = "Yeni Satın Alma Belgesi";
        Icon = BrandAssetProvider.CreateAppIcon();
        Size = new Size(980, 620);
        MinimumSize = new Size(860, 520);
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.Dpi;
        GridStyleHelper.EnableEscapeToClose(this, () => !_isSaving);

        BuildUi();
        Load += async (_, _) => await LoadLookupsAsync();
    }

    private void BuildUi()
    {
        var header = new PanelControl { Dock = DockStyle.Top, Height = 96, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 8, 12, 8) };

        var row1 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 36, WrapContents = false, BackColor = Color.Transparent };
        _cmbSupplier.Width = 260;
        LookUpHelper.ConfigureSupplierLookUp(_cmbSupplier);

        _cmbWarehouse.Width = 190;
        LookUpHelper.ConfigureWarehouseLookUp(_cmbWarehouse);

        _txtNote.Width = 230;
        _txtNote.Properties.NullValuePrompt = "İrsaliye / tedarik notu...";
        _txtNote.Properties.NullValuePromptShowForEmptyValue = true;
        GridStyleHelper.StyleEditor(_txtNote, "İrsaliye numarası veya tedarik notu");

        row1.Controls.Add(new LabelControl { Text = "Tedarikçi:", Margin = new Padding(0, 7, 6, 0) });
        row1.Controls.Add(_cmbSupplier);
        row1.Controls.Add(new LabelControl { Text = "Depo:", Margin = new Padding(12, 7, 6, 0) });
        row1.Controls.Add(_cmbWarehouse);
        row1.Controls.Add(new LabelControl { Text = "Not:", Margin = new Padding(12, 7, 6, 0) });
        row1.Controls.Add(_txtNote);

        var row2 = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 36, WrapContents = false, BackColor = Color.Transparent };
        _cmbProduct.Width = 280;
        LookUpHelper.ConfigureProductLookUp(_cmbProduct, showPurchasePrice: _session.HasPermission("Purchase.*"), showSalePrice: false);

        _spQty.Width = 72; _spQty.Properties.MinValue = 1; _spQty.Properties.MaxValue = 10000; _spQty.Properties.IsFloatValue = false;
        GridStyleHelper.StyleEditor(_spQty, "Satın alınacak lastik adedi");
        _spDiscount.Width = 72; _spDiscount.Properties.MinValue = 0; _spDiscount.Properties.MaxValue = 100; _spDiscount.Properties.EditMask = "n1";
        GridStyleHelper.StyleEditor(_spDiscount, "Satır iskonto oranı (%)");

        row2.Controls.Add(new LabelControl { Text = "Ürün:", Margin = new Padding(0, 7, 4, 0) });
        row2.Controls.Add(_cmbProduct);
        row2.Controls.Add(new LabelControl { Text = "Adet:", Margin = new Padding(8, 7, 4, 0) });
        row2.Controls.Add(_spQty);
        row2.Controls.Add(new LabelControl { Text = "İsk%:", Margin = new Padding(8, 7, 4, 0) });
        row2.Controls.Add(_spDiscount);
        row2.Controls.Add(TreadixButtonStyles.CreateButton("Kalem Ekle", ButtonVariant.Secondary, (_, _) => AddLine(), "plus", 112, "Seçili ürünü alış belgesine ekle"));
        row2.Controls.Add(TreadixButtonStyles.CreateButton("Satır Sil", ButtonVariant.Danger, (_, _) => RemoveLine(), "trash", 102, "Seçili satırı sil"));

        header.Controls.Add(row2);
        header.Controls.Add(row1);

        GridStyleHelper.ConfigureEnterpriseGrid(_grid, _view, editable: true);
        _grid.DataSource = _lines;
        _view.CellValueChanged += (_, _) => Recalc();

        var gridHost = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 4, 12, 4) };
        gridHost.Controls.Add(_grid);

        var footer = new PanelControl { Dock = DockStyle.Bottom, Height = 92, BorderStyle = BorderStyles.Simple, Padding = new Padding(14, 8, 14, 8) };
        _lblTotals.Dock = DockStyle.Top;
        _lblTotals.Height = 28;
        _lblTotals.AutoSizeMode = LabelAutoSizeMode.None;
        _lblTotals.Font = new Font("Consolas", 10.2f, FontStyle.Bold);

        var btnRow = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 36, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Color.Transparent };
        _btnConfirm = TreadixButtonStyles.CreateButton("Kaydet ve Onayla", ButtonVariant.Purchase, async (s, _) =>
            await ExecuteLockedSaveAsync((SimpleButton)s!, confirmImmediately: true, "Onaylanıyor..."), "check", 164, "Alışı kaydet, onayla ve depoya giriş yap");
        _btnDraft = TreadixButtonStyles.CreateButton("Taslak Kaydet", ButtonVariant.Secondary, async (s, _) =>
            await ExecuteLockedSaveAsync((SimpleButton)s!, confirmImmediately: false, "Kaydediliyor..."), "save", 136, "Stok eklemeden taslak olarak kaydet");
        _btnCancel = TreadixButtonStyles.CreateButton("Vazgeç", ButtonVariant.Ghost, (_, _) =>
        {
            if (_isSaving) return;
            DialogResult = DialogResult.Cancel;
            Close();
        }, "close", 98, "Kaydetmeden kapat (Esc)");
        CancelButton = _btnCancel;

        btnRow.Controls.Add(_btnConfirm);
        btnRow.Controls.Add(_btnDraft);
        btnRow.Controls.Add(_btnCancel);

        footer.Controls.Add(btnRow);
        footer.Controls.Add(_lblTotals);

        Controls.Add(gridHost);
        Controls.Add(header);
        Controls.Add(footer);
        Recalc();
    }

    private async Task LoadLookupsAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var master = scope.ServiceProvider.GetRequiredService<MasterDataService>();
        var catalog = scope.ServiceProvider.GetRequiredService<ProductCatalogService>();

        var suppliers = (await master.GetSuppliersAsync(pageSize: 300)).Items;
        var warehouses = await master.GetWarehousesAsync();
        _products = (await catalog.SearchAsync(new ProductFilterQuery(PageSize: 300))).Items;

        _cmbSupplier.Properties.DataSource = suppliers;
        _cmbWarehouse.Properties.DataSource = warehouses;
        _cmbProduct.Properties.DataSource = _products;

        if (suppliers.Count > 0) _cmbSupplier.EditValue = suppliers[0].Id;
        if (warehouses.Count > 0) _cmbWarehouse.EditValue = warehouses[0].Id;
        if (_products.Count > 0) _cmbProduct.EditValue = _products[0].Id;

        if (_view.Columns["ProductId"] is { } pc) pc.Visible = false;
        if (_view.Columns["SKU"] is { } sc) sc.OptionsColumn.AllowEdit = false;
        if (_view.Columns["Ebat"] is { } ec) ec.OptionsColumn.AllowEdit = false;
        if (_view.Columns["SatirToplam"] is { } tc) { tc.OptionsColumn.AllowEdit = false; tc.Caption = "Satır Toplamı (₺)"; GridStyleHelper.FormatCurrencyColumn(_view, "SatirToplam"); }
        if (_view.Columns["BirimMaliyet"] is { } bc) { bc.Caption = "Birim Maliyet (₺)"; GridStyleHelper.FormatCurrencyColumn(_view, "BirimMaliyet"); }
    }

    private void AddLine()
    {
        if (_cmbProduct.EditValue is not long pid) return;
        var p = _products.FirstOrDefault(x => x.Id == pid);
        if (p is null) return;

        var existing = _lines.FirstOrDefault(l => l.ProductId == p.Id);
        if (existing is not null)
        {
            existing.Miktar += (int)_spQty.Value;
            _view.RefreshData();
        }
        else
        {
            _lines.Add(new PurchaseLineRow
            {
                ProductId = p.Id,
                SKU = p.Code,
                Ebat = $"{p.BrandName} {p.TireSize}",
                Miktar = (int)_spQty.Value,
                BirimMaliyet = p.PurchasePrice,
                Iskonto = _spDiscount.Value,
                Kdv = p.VatRate
            });
        }
        Recalc();
    }

    private void RemoveLine()
    {
        if (_view.FocusedRowHandle < 0) return;
        var idx = _view.GetDataSourceRowIndex(_view.FocusedRowHandle);
        if (idx >= 0 && idx < _lines.Count) { _lines.RemoveAt(idx); Recalc(); }
    }

    private void Recalc()
    {
        var calc = FinancialCalculator.CalculateDocumentTotals(
            _lines.Select(l => FinancialCalculator.CalculateLine(l.Miktar, l.BirimMaliyet, l.Iskonto, l.Kdv)));
        _lblTotals.Text = $"Net Maliyet: {calc.NetSubtotal:N2} ₺  |  KDV: {calc.TotalVat:N2} ₺  |  GENEL TOPLAM: {calc.GrandTotal:N2} ₺";
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_isSaving)
        {
            e.Cancel = true;
            return;
        }
        base.OnFormClosing(e);
    }

    private async Task ExecuteLockedSaveAsync(SimpleButton clickedButton, bool confirmImmediately, string loadingText)
    {
        if (_isSaving)
            return;

        _isSaving = true;
        var otherButton = ReferenceEquals(clickedButton, _btnConfirm) ? _btnDraft : _btnConfirm;
        var otherWasEnabled = otherButton.Enabled;
        var cancelWasEnabled = _btnCancel.Enabled;
        otherButton.Enabled = false;
        _btnCancel.Enabled = false;

        try
        {
            await TreadixButtonStyles.RunAsync(
                clickedButton,
                () => SaveAsync(confirmImmediately),
                loadingText,
                showSuccessFeedback: false);
        }
        finally
        {
            _isSaving = false;
            if (!IsDisposed)
            {
                otherButton.Enabled = otherWasEnabled;
                _btnCancel.Enabled = cancelWasEnabled;
            }
        }
    }

    private async Task<ButtonActionOutcome> SaveAsync(bool confirmImmediately)
    {
        _view.CloseEditor();
        _view.UpdateCurrentRow();

        if (_cmbSupplier.EditValue is not long supId || _cmbWarehouse.EditValue is not long whId || _lines.Count == 0)
        {
            XtraMessageBox.Show(this, "Tedarikçi, depo ve en az bir ürün kalemi zorunludur.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return ButtonActionOutcome.NoOperation;
        }

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var crud = scope.ServiceProvider.GetRequiredService<DocumentQueryAndCrudService>();
            var wf = scope.ServiceProvider.GetRequiredService<DocumentWorkflowService>();
            var inputs = _lines.Select(l => new DocumentLineInput(l.ProductId, l.Miktar, l.BirimMaliyet, l.Iskonto, l.Kdv)).ToList();

            var po = await crud.CreatePurchaseOrderAsync(supId, whId, _session.UserId, inputs, _txtNote.Text);
            CreatedPurchaseId = po.Id;
            if (confirmImmediately)
            {
                await wf.ConfirmPurchaseOrderAsync(po.Id, _session.UserId);
                AutoConfirmed = true;
            }

            _isSaving = false;
            DialogResult = DialogResult.OK;
            Close();
            return ButtonActionOutcome.Success;
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(this, UserFriendlyErrorMapper.LogAndFormat(ex, "Alış Belgesi"), "Alış Belgesi Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return ButtonActionOutcome.Error;
        }
    }

    public void SeedSampleLinesForPreview(int count = 3)
    {
        foreach (var p in _products.Take(count))
        {
            _lines.Add(new PurchaseLineRow
            {
                ProductId = p.Id,
                SKU = p.Code,
                Ebat = $"{p.BrandName} {p.TireSize}",
                Miktar = 10,
                BirimMaliyet = p.PurchasePrice,
                Iskonto = 3m,
                Kdv = p.VatRate
            });
        }
        Recalc();
    }

    private sealed class PurchaseLineRow
    {
        [Browsable(false)]
        public long ProductId { get; set; }
        public string SKU { get; set; } = string.Empty;
        public string Ebat { get; set; } = string.Empty;
        public int Miktar { get; set; }
        public decimal BirimMaliyet { get; set; }
        public decimal Iskonto { get; set; }
        public int Kdv { get; set; }
        public decimal SatirToplam => FinancialCalculator.CalculateLine(Miktar, BirimMaliyet, Iskonto, Kdv).TotalAmount;
    }
}
