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

namespace Treadix.Desktop.DevExpress.Views.Sales;

public sealed class SalesEditorForm : XtraForm
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly AppSessionContext _session;

    private readonly LookUpEdit _cmbCustomer = new();
    private readonly LookUpEdit _cmbWarehouse = new();
    private readonly TextEdit _txtBarcode = new();
    private readonly LookUpEdit _cmbProduct = new();
    private readonly SpinEdit _spQty = new() { Value = 1 };
    private readonly SpinEdit _spDiscount = new() { Value = 0 };
    private readonly TextEdit _txtNote = new();
    private readonly GridControl _grid = new();
    private readonly GridView _view = new();
    private readonly LabelControl _lblTotals = new();

    private readonly BindingList<SaleLineRow> _lines = [];
    private IReadOnlyList<ProductCatalogItemDto> _products = [];
    private SimpleButton _btnConfirm = null!;
    private SimpleButton _btnDraft = null!;
    private SimpleButton _btnCancel = null!;
    private bool _isSaving;

    public long CreatedSaleId { get; private set; }
    public bool AutoConfirmed { get; private set; }
    public bool IsSaving => _isSaving;

    public SalesEditorForm(IServiceScopeFactory scopeFactory, AppSessionContext session)
    {
        _scopeFactory = scopeFactory;
        _session = session;

        Text = "Yeni Satış Belgesi Oluştur";
        Icon = BrandAssetProvider.CreateAppIcon();
        Size = new Size(1040, 640);
        MinimumSize = new Size(920, 540);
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
        _cmbCustomer.Width = 260;
        LookUpHelper.ConfigureCustomerLookUp(_cmbCustomer, showBalance: _session.HasPermission("Sales.*"));

        _cmbWarehouse.Width = 190;
        LookUpHelper.ConfigureWarehouseLookUp(_cmbWarehouse);

        _txtNote.Width = 230;
        _txtNote.Properties.NullValuePrompt = "Belge açıklaması / plaka...";
        _txtNote.Properties.NullValuePromptShowForEmptyValue = true;
        GridStyleHelper.StyleEditor(_txtNote, "Belge açıklaması veya araç plakası");

        row1.Controls.Add(new LabelControl { Text = "Müşteri:", Margin = new Padding(0, 7, 6, 0) });
        row1.Controls.Add(_cmbCustomer);
        row1.Controls.Add(new LabelControl { Text = "Depo:", Margin = new Padding(12, 7, 6, 0) });
        row1.Controls.Add(_cmbWarehouse);
        row1.Controls.Add(new LabelControl { Text = "Not:", Margin = new Padding(12, 7, 6, 0) });
        row1.Controls.Add(_txtNote);

        var row2 = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 36, WrapContents = false, BackColor = Color.Transparent };
        _txtBarcode.Width = 155;
        _txtBarcode.Properties.NullValuePrompt = "Barkod / SKU + Enter";
        _txtBarcode.Properties.NullValuePromptShowForEmptyValue = true;
        GridStyleHelper.StyleEditor(_txtBarcode, "Barkod veya SKU yazıp Enter'a basın");
        _txtBarcode.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                AddByBarcodeOrCode(_txtBarcode.Text);
            }
        };

        _cmbProduct.Width = 240;
        LookUpHelper.ConfigureProductLookUp(_cmbProduct, showPurchasePrice: false, showSalePrice: true);

        _spQty.Width = 64;
        _spQty.Properties.MinValue = 1;
        _spQty.Properties.MaxValue = 10000;
        _spQty.Properties.IsFloatValue = false;
        GridStyleHelper.StyleEditor(_spQty, "Eklenecek lastik adedi");

        _spDiscount.Width = 64;
        _spDiscount.Properties.MinValue = 0;
        _spDiscount.Properties.MaxValue = 100;
        _spDiscount.Properties.EditMask = "n1";
        GridStyleHelper.StyleEditor(_spDiscount, "Satır iskonto oranı (%)");

        row2.Controls.Add(new LabelControl { Text = "Barkod:", Margin = new Padding(0, 7, 4, 0) });
        row2.Controls.Add(_txtBarcode);
        row2.Controls.Add(new LabelControl { Text = "Ürün:", Margin = new Padding(8, 7, 4, 0) });
        row2.Controls.Add(_cmbProduct);
        row2.Controls.Add(new LabelControl { Text = "Adet:", Margin = new Padding(8, 7, 4, 0) });
        row2.Controls.Add(_spQty);
        row2.Controls.Add(new LabelControl { Text = "İsk%:", Margin = new Padding(8, 7, 4, 0) });
        row2.Controls.Add(_spDiscount);
        row2.Controls.Add(TreadixButtonStyles.CreateButton("Kalem Ekle", ButtonVariant.Secondary, (_, _) => AddSelectedProductLine(), "plus", 112, "Seçili ürünü belgeye ekle"));
        row2.Controls.Add(TreadixButtonStyles.CreateButton("Satır Sil", ButtonVariant.Danger, (_, _) => RemoveSelectedLine(), "trash", 102, "Seçili kalemi belgeden çıkar"));

        header.Controls.Add(row2);
        header.Controls.Add(row1);

        GridStyleHelper.ConfigureEnterpriseGrid(_grid, _view, editable: true);
        _grid.DataSource = _lines;
        _view.CellValueChanged += (_, _) => RecalculateTotals();

        var gridHost = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 4, 12, 4) };
        gridHost.Controls.Add(_grid);

        var footer = new PanelControl { Dock = DockStyle.Bottom, Height = 92, BorderStyle = BorderStyles.Simple, Padding = new Padding(14, 8, 14, 8) };
        _lblTotals.Dock = DockStyle.Top;
        _lblTotals.Height = 28;
        _lblTotals.AutoSizeMode = LabelAutoSizeMode.None;
        _lblTotals.Font = new Font("Consolas", 10.2f, FontStyle.Bold);

        var btnRow = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 36, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Color.Transparent };
        _btnConfirm = TreadixButtonStyles.CreateButton("Kaydet ve Onayla", ButtonVariant.Primary, async (s, _) =>
            await ExecuteLockedSaveAsync((SimpleButton)s!, confirmImmediately: true, "Onaylanıyor..."), "check", 164, "Satışı kaydet, onayla ve stoktan düş");
        _btnDraft = TreadixButtonStyles.CreateButton("Taslak Kaydet", ButtonVariant.Secondary, async (s, _) =>
            await ExecuteLockedSaveAsync((SimpleButton)s!, confirmImmediately: false, "Kaydediliyor..."), "save", 136, "Stok düşmeden taslak olarak kaydet");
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
        RecalculateTotals();
    }

    private async Task LoadLookupsAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var master = scope.ServiceProvider.GetRequiredService<MasterDataService>();
        var catalog = scope.ServiceProvider.GetRequiredService<ProductCatalogService>();

        var customers = (await master.GetCustomersAsync(pageSize: 300)).Items;
        var warehouses = await master.GetWarehousesAsync();
        _products = (await catalog.SearchAsync(new ProductFilterQuery(PageSize: 300))).Items;

        _cmbCustomer.Properties.DataSource = customers;
        _cmbWarehouse.Properties.DataSource = warehouses;
        _cmbProduct.Properties.DataSource = _products;

        if (customers.Count > 0) _cmbCustomer.EditValue = customers[0].Id;
        if (warehouses.Count > 0) _cmbWarehouse.EditValue = warehouses[0].Id;
        if (_products.Count > 0) _cmbProduct.EditValue = _products[0].Id;

        ConfigureLineColumns();
    }

    private void ConfigureLineColumns()
    {
        if (_view.Columns["ProductId"] is { } pc) pc.Visible = false;
        if (_view.Columns["SKU"] is { } sc) sc.OptionsColumn.AllowEdit = false;
        if (_view.Columns["Ebat"] is { } ec) ec.OptionsColumn.AllowEdit = false;
        if (_view.Columns["SatirToplam"] is { } tc) { tc.OptionsColumn.AllowEdit = false; tc.Caption = "Satır Toplamı (₺)"; GridStyleHelper.FormatCurrencyColumn(_view, "SatirToplam"); }
        GridStyleHelper.FormatCurrencyColumn(_view, "BirimFiyat");
    }

    private void AddByBarcodeOrCode(string raw)
    {
        var term = (raw ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(term)) return;

        var match = _products.FirstOrDefault(p =>
            p.Code.Equals(term, StringComparison.OrdinalIgnoreCase)
            || p.Barcodes.Any(b => b.Equals(term, StringComparison.OrdinalIgnoreCase)));

        if (match is null)
        {
            XtraMessageBox.Show(this, $"'{term}' barkodu veya SKU ile eşleşen ürün bulunamadı.", "Barkod Bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        AddOrIncrementProduct(match, (int)_spQty.Value, _spDiscount.Value);
        _txtBarcode.Text = string.Empty;
        _txtBarcode.Focus();
    }

    private void AddSelectedProductLine()
    {
        if (_cmbProduct.EditValue is not long pid) return;
        var match = _products.FirstOrDefault(p => p.Id == pid);
        if (match is null) return;
        AddOrIncrementProduct(match, (int)_spQty.Value, _spDiscount.Value);
    }

    private void AddOrIncrementProduct(ProductCatalogItemDto p, int qty, decimal discount)
    {
        var existing = _lines.FirstOrDefault(l => l.ProductId == p.Id);
        if (existing is not null)
        {
            existing.Miktar += qty;
            _view.RefreshData();
        }
        else
        {
            _lines.Add(new SaleLineRow
            {
                ProductId = p.Id,
                SKU = p.Code,
                Ebat = $"{p.BrandName} {p.TireSize}",
                Miktar = qty,
                BirimFiyat = p.SalePrice,
                Iskonto = discount,
                Kdv = p.VatRate
            });
        }
        RecalculateTotals();
    }

    private void RemoveSelectedLine()
    {
        if (_view.FocusedRowHandle < 0) return;
        var idx = _view.GetDataSourceRowIndex(_view.FocusedRowHandle);
        if (idx >= 0 && idx < _lines.Count)
        {
            _lines.RemoveAt(idx);
            RecalculateTotals();
        }
    }

    private void RecalculateTotals()
    {
        var calc = FinancialCalculator.CalculateDocumentTotals(
            _lines.Select(l => FinancialCalculator.CalculateLine(l.Miktar, l.BirimFiyat, l.Iskonto, l.Kdv)));
        _lblTotals.Text = $"Ara Toplam: {calc.GrossSubtotal:N2} ₺  |  İskonto: -{calc.TotalDiscount:N2} ₺  |  KDV: {calc.TotalVat:N2} ₺  |  GENEL TOPLAM: {calc.GrandTotal:N2} ₺";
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

        if (_cmbWarehouse.EditValue is not long whId)
        {
            XtraMessageBox.Show(this, "Lütfen depo seçin.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return ButtonActionOutcome.NoOperation;
        }
        if (_lines.Count == 0)
        {
            XtraMessageBox.Show(this, "Satış belgesine en az bir ürün kalemi ekleyin.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return ButtonActionOutcome.NoOperation;
        }

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var crud = scope.ServiceProvider.GetRequiredService<DocumentQueryAndCrudService>();
            var wf = scope.ServiceProvider.GetRequiredService<DocumentWorkflowService>();

            long? customerId = _cmbCustomer.EditValue is long cid && cid > 0 ? cid : null;
            var inputs = _lines.Select(l => new DocumentLineInput(l.ProductId, l.Miktar, l.BirimFiyat, l.Iskonto, l.Kdv)).ToList();

            var sale = await crud.CreateSaleAsync(customerId, whId, _session.UserId, inputs, _txtNote.Text);
            CreatedSaleId = sale.Id;

            if (confirmImmediately)
            {
                await wf.ConfirmSaleAsync(sale.Id, _session.UserId, allowNegative: false);
                AutoConfirmed = true;
            }

            _isSaving = false;
            DialogResult = DialogResult.OK;
            Close();
            return ButtonActionOutcome.Success;
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(this, UserFriendlyErrorMapper.LogAndFormat(ex, "Satış Belgesi"), "Satış İşlemi Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return ButtonActionOutcome.Error;
        }
    }

    public void SeedSampleLinesForPreview(int count = 3)
    {
        foreach (var p in _products.Take(count))
            AddOrIncrementProduct(p, 4, 5m);
    }

    private sealed class SaleLineRow
    {
        [Browsable(false)]
        public long ProductId { get; set; }
        public string SKU { get; set; } = string.Empty;
        public string Ebat { get; set; } = string.Empty;
        public int Miktar { get; set; }
        public decimal BirimFiyat { get; set; }
        public decimal Iskonto { get; set; }
        public int Kdv { get; set; }
        public decimal SatirToplam => FinancialCalculator.CalculateLine(Miktar, BirimFiyat, Iskonto, Kdv).TotalAmount;
    }
}
