using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraLayout;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Treadix.Desktop.DevExpress.Services;
using Treadix.Domain.Entities;
using Treadix.Domain.Parsing;
using Treadix.Infrastructure.Services;

namespace Treadix.Desktop.DevExpress.Views.Products;

public sealed class ProductEditorForm : XtraForm
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly AppSessionContext _session;
    private readonly long? _productId;

    private readonly DXErrorProvider _errorProvider = new();
    private readonly TextEdit _txtCode = new();
    private readonly LookUpEdit _cmbBrand = new();
    private readonly LookUpEdit _cmbPattern = new();
    private readonly LookUpEdit _cmbSeason = new();
    private readonly TextEdit _txtQuickSize = new();
    private readonly SpinEdit _spWidth = new();
    private readonly SpinEdit _spHeight = new();
    private readonly SpinEdit _spRadius = new();
    private readonly SpinEdit _spLoadIndex = new();
    private readonly TextEdit _txtSpeedIndex = new();
    private readonly TextEdit _txtDot = new();
    private readonly LabelControl _lblDotStatus = new();
    private readonly MemoEdit _txtBarcodes = new();
    private readonly SpinEdit _spPurchasePrice = new();
    private readonly SpinEdit _spWholesalePrice = new();
    private readonly SpinEdit _spSalePrice = new();
    private readonly SpinEdit _spVatRate = new();
    private readonly SpinEdit _spMinStock = new();
    private readonly CheckEdit _chkRunFlat = new() { Text = "RunFlat (Patlamaz)" };
    private readonly CheckEdit _chkXl = new() { Text = "XL (Güçlendirilmiş)" };
    private readonly CheckEdit _chkActive = new() { Text = "Aktif Ürün", Checked = true };
    private readonly LookUpEdit _cmbInitWarehouse = new();
    private readonly SpinEdit _spInitStock = new();
    private readonly LabelControl _lblMarginPreview = new();

    public Product? SavedProduct { get; private set; }

    public ProductEditorForm(IServiceScopeFactory scopeFactory, AppSessionContext session, long? productId = null)
    {
        _scopeFactory = scopeFactory;
        _session = session;
        _productId = productId;

        Text = productId.HasValue ? $"Ürün Düzenle (#{productId.Value})" : "Yeni Lastik Ürünü Ekle";
        Icon = BrandAssetProvider.CreateAppIcon();
        Size = new Size(760, 620);
        MinimumSize = new Size(680, 540);
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.Dpi;
        _errorProvider.ContainerControl = this;
        GridStyleHelper.EnableEscapeToClose(this);

        ConfigureInputs();
        BuildLayout();

        Load += async (_, _) => await LoadLookupsAndEntityAsync();
    }

    private void ConfigureInputs()
    {
        _txtQuickSize.Properties.NullValuePrompt = "Örn: 205/55R16 91V (yazıp Enter'a basın)";
        _txtQuickSize.Properties.NullValuePromptShowForEmptyValue = true;
        _txtQuickSize.EditValueChanged += (_, _) => ParseQuickTireSize();

        _txtDot.Properties.NullValuePrompt = "Örn: 1226 (Hafta + Yıl)";
        _txtDot.Properties.NullValuePromptShowForEmptyValue = true;
        _txtDot.EditValueChanged += (_, _) => ValidateDotPreview();

        _txtBarcodes.Properties.NullValuePrompt = "Her satıra bir barkod yazın (çoklu barkod desteklenir)";
        _txtBarcodes.Height = 62;

        ConfigureSpin(_spWidth, 100, 450, 0, 205);
        ConfigureSpin(_spHeight, 0, 100, 0, 55);
        ConfigureSpin(_spRadius, 10, 30, 1, 16);
        ConfigureSpin(_spLoadIndex, 50, 180, 0, 91);
        ConfigureSpin(_spPurchasePrice, 0, 1000000, 2, 2000);
        ConfigureSpin(_spWholesalePrice, 0, 1000000, 2, 2400);
        ConfigureSpin(_spSalePrice, 0, 1000000, 2, 2800);
        ConfigureSpin(_spVatRate, 0, 100, 0, 20);
        ConfigureSpin(_spMinStock, 0, 10000, 0, 4);
        ConfigureSpin(_spInitStock, 0, 100000, 0, 0);

        _spPurchasePrice.EditValueChanged += (_, _) => UpdateMarginPreview();
        _spSalePrice.EditValueChanged += (_, _) => UpdateMarginPreview();

        _cmbBrand.Properties.DisplayMember = "Name";
        _cmbBrand.Properties.ValueMember = "Id";
        _cmbBrand.Properties.NullText = "Marka seçin...";
        _cmbBrand.EditValueChanged += async (_, _) => await FilterPatternsByBrandAsync();

        _cmbPattern.Properties.DisplayMember = "Name";
        _cmbPattern.Properties.ValueMember = "Id";
        _cmbPattern.Properties.NullText = "Desen seçin...";

        _cmbSeason.Properties.DisplayMember = "Name";
        _cmbSeason.Properties.ValueMember = "Id";
        _cmbSeason.Properties.NullText = "Mevsim seçin...";

        _cmbInitWarehouse.Properties.DisplayMember = "Name";
        _cmbInitWarehouse.Properties.ValueMember = "Id";
        _cmbInitWarehouse.Properties.NullText = "Açılış deposu (isteğe bağlı)...";

        _lblDotStatus.Font = new Font("Segoe UI", 8.5f, FontStyle.Italic);
        _lblMarginPreview.Font = new Font("Consolas", 9.5f, FontStyle.Bold);

        GridStyleHelper.StyleEditor(_txtCode, "Benzersiz stok kodu (SKU)");
        GridStyleHelper.StyleEditor(_txtQuickSize, "Örnek: 205/55R16 91V yazın, ölçü alanları otomatik dolar");
        GridStyleHelper.StyleEditor(_cmbBrand, "Lastik markasını seçin");
        GridStyleHelper.StyleEditor(_cmbPattern, "Markaya ait desen/seri seçin");
        GridStyleHelper.StyleEditor(_cmbSeason, "Yaz, Kış veya 4 Mevsim");
        GridStyleHelper.StyleEditor(_txtDot, "4 haneli üretim haftası ve yılı (Örn: 1226)");
        GridStyleHelper.StyleEditor(_txtBarcodes, "Her satıra bir EAN/barkod girin");
        GridStyleHelper.StyleEditor(_spPurchasePrice, "KDV hariç alış maliyeti");
        GridStyleHelper.StyleEditor(_spWholesalePrice, "Toptan satış birim fiyatı");
        GridStyleHelper.StyleEditor(_spSalePrice, "Perakende satış birim fiyatı");
        GridStyleHelper.StyleEditor(_spMinStock, "Bu seviyenin altındaki stok kritik uyarı üretir");
    }

    private static void ConfigureSpin(SpinEdit sp, decimal min, decimal max, int decimals, decimal def)
    {
        sp.Properties.MinValue = min;
        sp.Properties.MaxValue = max;
        sp.Properties.IsFloatValue = decimals > 0;
        sp.Properties.EditMask = decimals > 0 ? $"n{decimals}" : "n0";
        sp.Properties.UseMaskAsDisplayFormat = true;
        sp.Value = def;
    }

    private void BuildLayout()
    {
        var layout = new LayoutControl { Dock = DockStyle.Fill };
        var root = layout.Root;
        root.EnableIndentsWithoutBorders = global::DevExpress.Utils.DefaultBoolean.True;
        root.GroupBordersVisible = false;

        var gGeneral = root.AddGroup("Genel ve Lastik Ebat Bilgileri");
        gGeneral.LayoutMode = global::DevExpress.XtraLayout.Utils.LayoutMode.Table;
        gGeneral.OptionsTableLayoutGroup.ColumnDefinitions.Clear();
        gGeneral.OptionsTableLayoutGroup.ColumnDefinitions.Add(new ColumnDefinition { SizeType = SizeType.Percent, Width = 50 });
        gGeneral.OptionsTableLayoutGroup.ColumnDefinitions.Add(new ColumnDefinition { SizeType = SizeType.Percent, Width = 50 });

        void AddRow(LayoutControlGroup grp, Control left, string leftText, Control? right, string? rightText, int rowIdx)
        {
            grp.OptionsTableLayoutGroup.RowDefinitions.Add(new RowDefinition { SizeType = SizeType.AutoSize });
            var i1 = grp.AddItem(leftText, left);
            i1.OptionsTableLayoutItem.RowIndex = rowIdx;
            i1.OptionsTableLayoutItem.ColumnIndex = 0;
            if (right is not null)
            {
                var i2 = grp.AddItem(rightText ?? string.Empty, right);
                i2.OptionsTableLayoutItem.RowIndex = rowIdx;
                i2.OptionsTableLayoutItem.ColumnIndex = 1;
            }
            else
            {
                i1.OptionsTableLayoutItem.ColumnSpan = 2;
            }
        }

        AddRow(gGeneral, _txtCode, "Ürün Kodu (SKU)*", _txtQuickSize, "Hızlı Ebat Ayrıştır", 0);
        AddRow(gGeneral, _cmbBrand, "Marka*", _cmbSeason, "Mevsim*", 1);
        AddRow(gGeneral, _cmbPattern, "Desen*", _txtDot, "DOT Kodu (HHYY)", 2);
        AddRow(gGeneral, _spWidth, "Genişlik (mm)", _spHeight, "Yanak Oranı (%)", 3);
        AddRow(gGeneral, _spRadius, "Jant Çapı (R)", _spLoadIndex, "Yük Endeksi", 4);
        AddRow(gGeneral, _txtSpeedIndex, "Hız Endeksi", _lblDotStatus, "DOT Durumu", 5);
        AddRow(gGeneral, _txtBarcodes, "Barkodlar (Satır satır)", null, null, 6);

        var gPrice = root.AddGroup("Fiyatlandırma, Stok ve Özellikler");
        gPrice.LayoutMode = global::DevExpress.XtraLayout.Utils.LayoutMode.Table;
        gPrice.OptionsTableLayoutGroup.ColumnDefinitions.Clear();
        gPrice.OptionsTableLayoutGroup.ColumnDefinitions.Add(new ColumnDefinition { SizeType = SizeType.Percent, Width = 50 });
        gPrice.OptionsTableLayoutGroup.ColumnDefinitions.Add(new ColumnDefinition { SizeType = SizeType.Percent, Width = 50 });

        AddRow(gPrice, _spPurchasePrice, "Alış Fiyatı (₺)", _spWholesalePrice, "Toptan Fiyat (₺)", 0);
        AddRow(gPrice, _spSalePrice, "Satış Fiyatı (₺)", _spVatRate, "KDV Oranı (%)", 1);
        AddRow(gPrice, _spMinStock, "Kritik Stok Eşiği", _lblMarginPreview, "Kâr Marjı Önizleme", 2);
        AddRow(gPrice, _chkRunFlat, "", _chkXl, "", 3);
        AddRow(gPrice, _chkActive, "", null, null, 4);

        if (!_productId.HasValue)
        {
            AddRow(gPrice, _cmbInitWarehouse, "Açılış Deposu", _spInitStock, "Açılış Stok Adedi", 5);
        }

        var footer = new PanelControl
        {
            Dock = DockStyle.Bottom,
            Height = 50,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(12, 8, 12, 8)
        };

        var btnSave = TreadixButtonStyles.CreateButton("Kaydet", ButtonVariant.Primary, async (s, _) =>
            await TreadixButtonStyles.RunAsync((SimpleButton)s!, SaveAsync, "Kaydediliyor...", showSuccessFeedback: false), "save", 128, "Ürün kartını kaydet");
        btnSave.Dock = DockStyle.Right;
        var btnCancel = TreadixButtonStyles.CreateButton("Vazgeç", ButtonVariant.Ghost, (_, _) => { DialogResult = DialogResult.Cancel; Close(); }, "close", 104, "Değişiklikleri kaydetmeden kapat (Esc)");
        btnCancel.Dock = DockStyle.Right;
        AcceptButton = btnSave;
        CancelButton = btnCancel;

        footer.Controls.Add(btnCancel);
        footer.Controls.Add(btnSave);

        Controls.Add(layout);
        Controls.Add(footer);
    }

    private async Task LoadLookupsAndEntityAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var master = scope.ServiceProvider.GetRequiredService<MasterDataService>();
        var catalog = scope.ServiceProvider.GetRequiredService<ProductCatalogService>();

        var brands = (await master.GetBrandsAsync(pageSize: 500)).Items;
        var seasons = await master.GetSeasonsAsync();
        var warehouses = await master.GetWarehousesAsync();

        _cmbBrand.Properties.DataSource = brands;
        _cmbSeason.Properties.DataSource = seasons;
        _cmbInitWarehouse.Properties.DataSource = warehouses;

        if (_productId.HasValue)
        {
            var p = await catalog.GetByIdAsync(_productId.Value);
            if (p is not null)
            {
                _txtCode.Text = p.Code;
                _cmbBrand.EditValue = p.BrandId;
                await FilterPatternsByBrandAsync();
                _cmbPattern.EditValue = p.PatternId;
                _cmbSeason.EditValue = p.SeasonId;
                _spWidth.Value = p.Width;
                _spHeight.Value = p.Height;
                _spRadius.Value = p.Radius;
                _spLoadIndex.Value = p.LoadIndex;
                _txtSpeedIndex.Text = p.SpeedIndex;
                _txtDot.Text = p.Dot ?? string.Empty;
                _txtBarcodes.Text = string.Join(Environment.NewLine, p.Barcodes.Select(b => b.Barcode));
                _spPurchasePrice.Value = p.PurchasePrice;
                _spWholesalePrice.Value = p.WholesalePrice;
                _spSalePrice.Value = p.SalePrice;
                _spVatRate.Value = p.VatRate;
                _spMinStock.Value = p.MinimumStock;
                _chkRunFlat.Checked = p.RunFlat;
                _chkXl.Checked = p.Xl;
                _chkActive.Checked = p.Active;
            }
        }
        else if (brands.Count > 0)
        {
            _cmbBrand.EditValue = brands[0].Id;
            await FilterPatternsByBrandAsync();
            if (seasons.Count > 0) _cmbSeason.EditValue = seasons[0].Id;
            if (warehouses.Count > 0) _cmbInitWarehouse.EditValue = warehouses[0].Id;
        }

        UpdateMarginPreview();
    }

    private async Task FilterPatternsByBrandAsync()
    {
        if (_cmbBrand.EditValue is not long brandId || brandId <= 0) return;
        using var scope = _scopeFactory.CreateScope();
        var master = scope.ServiceProvider.GetRequiredService<MasterDataService>();
        var patterns = await master.GetPatternsAsync(brandId);
        _cmbPattern.Properties.DataSource = patterns;
        if (patterns.Count > 0 && (_cmbPattern.EditValue is null || !patterns.Any(p => p.Id.Equals(_cmbPattern.EditValue))))
        {
            _cmbPattern.EditValue = patterns[0].Id;
        }
    }

    private void ParseQuickTireSize()
    {
        var raw = _txtQuickSize.Text.Trim();
        if (string.IsNullOrWhiteSpace(raw))
        {
            _errorProvider.SetError(_txtQuickSize, string.Empty);
            return;
        }

        var parsed = TireSizeParser.Parse(raw);
        if (!parsed.Ok)
        {
            _errorProvider.SetError(_txtQuickSize, parsed.ErrorMessage ?? "Geçersiz lastik ebatı.");
            return;
        }

        _errorProvider.SetError(_txtQuickSize, string.Empty);
        _spWidth.Value = parsed.Width;
        _spHeight.Value = parsed.Height;
        _spRadius.Value = parsed.Radius;
        if (parsed.LoadIndex > 0) _spLoadIndex.Value = parsed.LoadIndex;
        if (!string.IsNullOrWhiteSpace(parsed.SpeedIndex)) _txtSpeedIndex.Text = parsed.SpeedIndex;
    }

    private void ValidateDotPreview()
    {
        var raw = _txtDot.Text.Trim();
        if (string.IsNullOrEmpty(raw))
        {
            _errorProvider.SetError(_txtDot, string.Empty);
            _lblDotStatus.Text = "Opsiyonel";
            return;
        }

        var parsed = DotCodeParser.Parse(raw);
        if (!parsed.Ok)
        {
            _errorProvider.SetError(_txtDot, parsed.ErrorMessage ?? "Geçersiz DOT formatı.");
            _lblDotStatus.Text = "Hatalı DOT";
            _lblDotStatus.Appearance.ForeColor = DevExpressThemeManager.Current?.StatusDanger ?? Color.FromArgb(179, 52, 50);
            return;
        }

        _errorProvider.SetError(_txtDot, string.Empty);
        _lblDotStatus.Text = $"{parsed.Year} / {parsed.Week:00}. Hafta";
        _lblDotStatus.Appearance.ForeColor = DevExpressThemeManager.Current?.StatusSuccess ?? Color.FromArgb(12, 117, 78);
    }

    private void UpdateMarginPreview()
    {
        var buy = _spPurchasePrice.Value;
        var sell = _spSalePrice.Value;
        var diff = sell - buy;
        var pct = buy > 0 ? Math.Round((diff / buy) * 100m, 1) : 0m;
        _lblMarginPreview.Text = $"Brüt Fark: {diff:N2} ₺  (%{pct:0.0})";
    }

    private async Task SaveAsync()
    {
        _errorProvider.ClearErrors();
        var dot = _txtDot.Text.Trim();
        if (!string.IsNullOrEmpty(dot) && !DotCodeParser.Parse(dot).Ok)
        {
            _errorProvider.SetError(_txtDot, "Geçersiz DOT kodu (örn: 1226).");
            return;
        }

        var product = new Product
        {
            Id = _productId ?? 0,
            Code = _txtCode.Text.Trim(),
            BrandId = _cmbBrand.EditValue is long b ? b : 0,
            PatternId = _cmbPattern.EditValue is long p ? p : 0,
            SeasonId = _cmbSeason.EditValue is long s ? s : 0,
            Width = (int)_spWidth.Value,
            Height = (int)_spHeight.Value,
            Radius = _spRadius.Value,
            LoadIndex = (int)_spLoadIndex.Value,
            SpeedIndex = _txtSpeedIndex.Text.Trim(),
            Dot = string.IsNullOrWhiteSpace(dot) ? null : dot,
            PurchasePrice = _spPurchasePrice.Value,
            WholesalePrice = _spWholesalePrice.Value,
            SalePrice = _spSalePrice.Value,
            VatRate = (int)_spVatRate.Value,
            MinimumStock = (int)_spMinStock.Value,
            RunFlat = _chkRunFlat.Checked,
            Xl = _chkXl.Checked,
            Active = _chkActive.Checked,
            TlTt = "TL"
        };

        var barcodes = _txtBarcodes.Text
            .Split(['\r', '\n', ',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var catalog = scope.ServiceProvider.GetRequiredService<ProductCatalogService>();
            long? initWh = !_productId.HasValue && _cmbInitWarehouse.EditValue is long w ? w : null;
            var initQty = !_productId.HasValue ? (int)_spInitStock.Value : 0;

            SavedProduct = await catalog.SaveProductAsync(product, barcodes, initWh, initQty, _session.UserId);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (ValidationException vex)
        {
            var messages = string.Join(Environment.NewLine, vex.Errors.Select(e => $"• {e.ErrorMessage}"));
            XtraMessageBox.Show(this, messages, "Doğrulama Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(this, ex.Message, "Kayıt Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
