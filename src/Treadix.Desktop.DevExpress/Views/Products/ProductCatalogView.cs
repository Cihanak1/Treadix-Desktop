using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Microsoft.Extensions.DependencyInjection;
using Treadix.Application.Contracts;
using Treadix.Desktop.DevExpress.Services;
using Treadix.Infrastructure.Services;
using Treadix.Reporting.Import;
using Treadix.Reporting.Tabular;

namespace Treadix.Desktop.DevExpress.Views.Products;

public sealed class ProductCatalogView : BaseModuleControl
{
    private readonly GridControl _grid = new();
    private readonly GridView _view = new();
    private readonly TextEdit _txtSearch = new();
    private readonly LookUpEdit _cmbBrand = new();
    private readonly LookUpEdit _cmbSeason = new();
    private readonly CheckEdit _chkCriticalOnly = new() { Text = "Sadece Kritik Stok" };
    private readonly LabelControl _lblPageInfo = new();
    private readonly LabelControl _lblDetailSummary = new();
    private readonly SimpleButton _btnPrev;
    private readonly SimpleButton _btnNext;

    private int _currentPage = 1;
    private int _totalPages = 1;
    private const int PageSize = 50;
    private IReadOnlyList<ProductCatalogItemDto> _currentRows = [];

    public override string ModuleTitle => "Ürün Kataloğu";
    public override string ModuleSubtitle => "Lastik ebat, DOT, çoklu barkod, fiyatlandırma ve Excel aktarım yönetimi";

    public ProductCatalogView(
        IServiceScopeFactory scopeFactory,
        AppSessionContext session,
        UiNotificationService notifications,
        DevExpressThemeManager themeManager)
        : base(scopeFactory, session, notifications, themeManager)
    {
        // 2-row clean command + filter header (never clips at 1366x768)
        var headerHost = new PanelControl { Dock = DockStyle.Top, Height = 88, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 6, 12, 4) };
        var cmdRow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 38, WrapContents = false, BackColor = Color.Transparent };
        var filterRow = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 38, WrapContents = false, BackColor = Color.Transparent };

        cmdRow.Controls.Add(TreadixButtonStyles.CreateButton("Yeni Ürün", ButtonVariant.Primary, (_, _) => OnNewRequested(), "plus", 118, "Kataloğa yeni lastik ekle (Ctrl+N)"));
        cmdRow.Controls.Add(TreadixButtonStyles.CreateButton("Düzenle", ButtonVariant.Secondary, (_, _) => OnEditRequested(), "edit", 102, "Seçili ürünü düzenle (Ctrl+E)"));
        cmdRow.Controls.Add(TreadixButtonStyles.CreateButton("Sil / Pasifleştir", ButtonVariant.Danger, (_, _) => OnDeleteRequested(), "trash", 136, "Seçili ürünü sil veya pasife al"));
        cmdRow.Controls.Add(TreadixButtonStyles.CreateButton("Stok Analitiği", ButtonVariant.Secondary, async (s, _) => await TreadixButtonStyles.RunAsync((SimpleButton)s!, ShowSelectedAnalyticsAsync, "Yükleniyor...", false), "chart", 126, "Seçili ürünün depo dağılımı ve satış özeti"));
        cmdRow.Controls.Add(TreadixButtonStyles.CreateButton("Excel İçe Aktar", ButtonVariant.Secondary, async (s, _) => await TreadixButtonStyles.RunAsync((SimpleButton)s!, ImportExcelAsync, "Aktarılıyor..."), "upload", 134, "Excel dosyasından toplu ürün aktar"));
        cmdRow.Controls.Add(TreadixButtonStyles.CreateButton("Excel Dışa Aktar", ButtonVariant.Secondary, async (s, _) => await TreadixButtonStyles.RunAsync((SimpleButton)s!, ExportExcelAsync, "Hazırlanıyor..."), "excel", 138, "Filtrelenen ürün listesini Excel olarak dışa aktar"));

        _txtSearch.Width = 240;
        _txtSearch.Height = 32;
        _txtSearch.Properties.NullValuePrompt = "SKU, ebat (205/55R16), barkod ara...";
        _txtSearch.Properties.NullValuePromptShowForEmptyValue = true;
        GridStyleHelper.StyleEditor(_txtSearch, "SKU, ebat (205/55R16, 2055516) veya barkod yazıp Enter'a basın");
        _txtSearch.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                _currentPage = 1;
                await RefreshDataAsync();
            }
        };

        _cmbBrand.Width = 148;
        _cmbBrand.Properties.NullText = "Tüm Markalar";
        _cmbBrand.Properties.DisplayMember = "Name";
        _cmbBrand.Properties.ValueMember = "Id";
        GridStyleHelper.StyleEditor(_cmbBrand, "Markaya göre filtrele");
        _cmbBrand.EditValueChanged += async (_, _) => { _currentPage = 1; await RefreshDataAsync(); };

        _cmbSeason.Width = 136;
        _cmbSeason.Properties.NullText = "Tüm Mevsimler";
        _cmbSeason.Properties.DisplayMember = "Name";
        _cmbSeason.Properties.ValueMember = "Id";
        GridStyleHelper.StyleEditor(_cmbSeason, "Mevsime göre filtrele");
        _cmbSeason.EditValueChanged += async (_, _) => { _currentPage = 1; await RefreshDataAsync(); };

        _chkCriticalOnly.Properties.AutoWidth = true;
        _chkCriticalOnly.Width = 148;
        _chkCriticalOnly.Margin = new Padding(8, 6, 8, 0);
        _chkCriticalOnly.CheckedChanged += async (_, _) => { _currentPage = 1; await RefreshDataAsync(); };

        filterRow.Controls.Add(_txtSearch);
        filterRow.Controls.Add(_cmbBrand);
        filterRow.Controls.Add(_cmbSeason);
        filterRow.Controls.Add(_chkCriticalOnly);
        filterRow.Controls.Add(TreadixButtonStyles.CreateButton("Filtrele", ButtonVariant.Secondary, async (_, _) => { _currentPage = 1; await RefreshDataAsync(); }, "filter", 98, "Filtreleri uygula"));

        headerHost.Controls.Add(filterRow);
        headerHost.Controls.Add(cmdRow);

        GridStyleHelper.ConfigureEnterpriseGrid(_grid, _view, editable: false, emptyText: "Arama kriterlerine uygun ürün bulunamadı.");
        _view.DoubleClick += (_, _) => OnEditRequested();
        _view.RowCellStyle += OnRowCellStyle;
        _view.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column.FieldName == "Stok" && e.Value is int q && q <= 4)
                e.DisplayText = $"! {q} · Kritik";
        };
        _view.FocusedRowChanged += async (_, _) => await LoadSelectedProductDetailBarAsync();

        var detailPanel = new PanelControl { Dock = DockStyle.Bottom, Height = 44, BorderStyle = BorderStyles.Simple, Padding = new Padding(12, 8, 12, 8) };
        _lblDetailSummary.Dock = DockStyle.Fill;
        _lblDetailSummary.AutoSizeMode = LabelAutoSizeMode.None;
        _lblDetailSummary.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
        _lblDetailSummary.Text = "Seçili ürün depo stok dağılımı ve maliyet özeti burada görüntülenir.";
        detailPanel.Controls.Add(_lblDetailSummary);

        var pager = new PanelControl { Dock = DockStyle.Bottom, Height = 38, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 4, 12, 4) };
        _lblPageInfo.Dock = DockStyle.Left;
        _lblPageInfo.AutoSizeMode = LabelAutoSizeMode.Default;
        _lblPageInfo.Font = new Font("Segoe UI", 9f);

        _btnNext = TreadixButtonStyles.CreateButton("Sonraki >", ButtonVariant.Ghost, async (_, _) =>
        {
            if (_currentPage < _totalPages) { _currentPage++; await RefreshDataAsync(); }
        }, width: 96);
        _btnNext.Dock = DockStyle.Right;

        _btnPrev = TreadixButtonStyles.CreateButton("< Önceki", ButtonVariant.Ghost, async (_, _) =>
        {
            if (_currentPage > 1) { _currentPage--; await RefreshDataAsync(); }
        }, width: 96);
        _btnPrev.Dock = DockStyle.Right;

        pager.Controls.Add(_lblPageInfo);
        pager.Controls.Add(_btnPrev);
        pager.Controls.Add(_btnNext);

        var gridHost = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 4, 12, 4) };
        gridHost.Controls.Add(_grid);

        Controls.Add(gridHost);
        Controls.Add(headerHost);
        Controls.Add(detailPanel);
        Controls.Add(pager);
    }

    public override async Task RefreshDataAsync(CancellationToken ct = default)
    {
        await RunSafeAsync(async token =>
        {
            using var scope = ScopeFactory.CreateScope();
            var master = scope.ServiceProvider.GetRequiredService<MasterDataService>();
            var catalog = scope.ServiceProvider.GetRequiredService<ProductCatalogService>();

            if (_cmbBrand.Properties.DataSource is null)
            {
                var brands = (await master.GetBrandsAsync(pageSize: 200, ct: token)).Items.ToList();
                brands.Insert(0, new Domain.Entities.Brand { Id = 0, Name = "Tüm Markalar" });
                _cmbBrand.Properties.DataSource = brands;

                var seasons = (await master.GetSeasonsAsync(token)).ToList();
                seasons.Insert(0, new Domain.Entities.Season { Id = 0, Name = "Tüm Mevsimler" });
                _cmbSeason.Properties.DataSource = seasons;
            }

            long? brandId = _cmbBrand.EditValue is long b && b > 0 ? b : null;
            long? seasonId = _cmbSeason.EditValue is long s && s > 0 ? s : null;

            var sw = System.Diagnostics.Stopwatch.StartNew();
            var pageResult = await catalog.SearchAsync(new ProductFilterQuery(
                SearchText: _txtSearch.Text.Trim(),
                BrandId: brandId,
                SeasonId: seasonId,
                ActiveOnly: true,
                CriticalStockOnly: _chkCriticalOnly.Checked,
                Page: _currentPage,
                PageSize: PageSize), token);
            sw.Stop();

            _currentRows = pageResult.Items;
            _totalPages = pageResult.TotalPages;

            var displayRows = pageResult.Items.Select(x => new
            {
                x.Id,
                SKU = x.Code,
                Marka = x.BrandName,
                Desen = x.PatternName,
                Mevsim = x.SeasonName,
                Ebat = x.TireSize,
                DOT = string.IsNullOrEmpty(x.Dot) ? "-" : x.Dot,
                Barkod = x.Barcodes.Count > 0 ? string.Join(", ", x.Barcodes) : "-",
                Alis = x.PurchasePrice,
                Satis = x.SalePrice,
                KDV = $"%{x.VatRate}",
                Stok = x.TotalStock,
                MinStok = x.MinimumStock
            }).ToList();

            _grid.DataSource = displayRows;
            ConfigureColumns();

            _lblPageInfo.Text = $"Toplam {pageResult.TotalCount:N0} ürün  |  Sayfa {_currentPage} / {_totalPages}  |  Sorgu: {sw.ElapsedMilliseconds} ms";
            _btnPrev.Enabled = _currentPage > 1;
            _btnNext.Enabled = _currentPage < _totalPages;
        });
    }

    private void ConfigureColumns()
    {
        if (_view.Columns.Count == 0) return;
        _view.OptionsCustomization.AllowColumnResizing = true;
        _view.OptionsView.ColumnAutoWidth = false;

        if (_view.Columns["Id"] is { } idCol) idCol.Visible = false;
        if (_view.Columns["SKU"] is { } sku) { sku.Width = 148; sku.AppearanceCell.Font = DevExpressThemeManager.MonoFont; }
        if (_view.Columns["Marka"] is { } marka) marka.Width = 122;
        if (_view.Columns["Desen"] is { } desen) desen.Width = 148;
        if (_view.Columns["Mevsim"] is { } mev) mev.Width = 96;
        if (_view.Columns["Ebat"] is { } ebat) { ebat.Width = 136; ebat.AppearanceCell.Font = DevExpressThemeManager.MonoFont; }
        if (_view.Columns["DOT"] is { } dot) dot.Width = 64;
        if (_view.Columns["Barkod"] is { } bc) { bc.Width = 132; bc.AppearanceCell.Font = DevExpressThemeManager.MonoFont; }
        if (_view.Columns["Alis"] is { } alis) { alis.Width = 98; alis.Caption = "Alış (₺)"; GridStyleHelper.FormatCurrencyColumn(_view, "Alis"); }
        if (_view.Columns["Satis"] is { } satis) { satis.Width = 98; satis.Caption = "Satış (₺)"; GridStyleHelper.FormatCurrencyColumn(_view, "Satis"); }
        if (_view.Columns["KDV"] is { } kdv) kdv.Width = 62;
        if (_view.Columns["Stok"] is { } stk) stk.Width = 72;
        if (_view.Columns["MinStok"] is { } ms) { ms.Width = 76; ms.Caption = "Min. Stok"; }
    }

    private void OnRowCellStyle(object sender, RowCellStyleEventArgs e)
    {
        if (e.Column.FieldName != "Stok") return;
        if (e.CellValue is not int qty) return;
        var minStock = _view.GetRowCellValue(e.RowHandle, "MinStok") is int m ? m : 4;

        if (qty <= 4 || qty < minStock)
        {
            GridStyleHelper.ApplyCriticalCellAppearance(e, isCritical: true);
        }
        else if (qty == minStock)
        {
            GridStyleHelper.ApplyCriticalCellAppearance(e, isCritical: false, isWarning: true);
        }
        else
        {
            e.Appearance.ForeColor = ThemeManager.StatusSuccess;
            e.Appearance.Font = DevExpressThemeManager.MonoBoldFont;
            e.Appearance.Options.UseForeColor = true;
            e.Appearance.Options.UseFont = true;
        }
    }

    public override void ApplyGlobalSearch(string searchText)
    {
        _txtSearch.Text = searchText;
        _currentPage = 1;
        _ = RefreshDataAsync();
    }

    public override void OnNewRequested()
    {
        if (!Session.HasPermission("Stock.*"))
        {
            Notifications.Warning("Yetkisiz İşlem", "Ürün ekleme yetkiniz bulunmuyor.");
            return;
        }
        using var form = new ProductEditorForm(ScopeFactory, Session);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            Notifications.Success("Ürün Eklendi", $"{form.SavedProduct?.Code} kataloğa kaydedildi.");
            _ = RefreshDataAsync();
        }
    }

    public override void OnEditRequested()
    {
        var id = GetSelectedProductId();
        if (!id.HasValue) return;
        if (!Session.HasPermission("Stock.*"))
        {
            Notifications.Warning("Yetkisiz İşlem", "Ürün düzenleme yetkiniz bulunmuyor.");
            return;
        }

        using var form = new ProductEditorForm(ScopeFactory, Session, id.Value);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            Notifications.Success("Ürün Güncellendi", $"{form.SavedProduct?.Code} güncellendi.");
            _ = RefreshDataAsync();
        }
    }

    public override void OnDeleteRequested()
    {
        var id = GetSelectedProductId();
        if (!id.HasValue) return;
        if (!Session.HasPermission("Stock.*"))
        {
            Notifications.Warning("Yetkisiz İşlem", "Ürün silme yetkiniz bulunmuyor.");
            return;
        }
        if (!Notifications.Confirm("Ürün Silme Onayı", "Seçili ürünü silmek/pasife almak istiyor musunuz?"))
            return;

        _ = RunSafeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var catalog = scope.ServiceProvider.GetRequiredService<ProductCatalogService>();
            var deleted = await catalog.DeleteOrDeactivateAsync(id.Value, Session.UserId, ct);
            Notifications.Info("Ürün İşlemi", deleted ? "Ürün kalıcı olarak silindi." : "Hareket geçmişi olduğu için ürün pasife alındı.");
            await RefreshDataAsync(ct);
        });
    }

    private long? GetSelectedProductId()
    {
        var handle = _view.FocusedRowHandle;
        if (handle < 0) return null;
        return _view.GetRowCellValue(handle, "Id") is long id ? id : null;
    }

    private async Task LoadSelectedProductDetailBarAsync()
    {
        var id = GetSelectedProductId();
        if (!id.HasValue) return;
        try
        {
            using var scope = ScopeFactory.CreateScope();
            var catalog = scope.ServiceProvider.GetRequiredService<ProductCatalogService>();
            var a = await catalog.GetAnalyticsAsync(id.Value);
            var whs = a.WarehouseBreakdown.Count > 0
                ? string.Join("  |  ", a.WarehouseBreakdown.Select(w => $"{w.WarehouseName}: {w.Quantity} ad."))
                : "Depo stoğu yok";
            _lblDetailSummary.Text = $"Seçili Ürün Özeti — Toplam Stok: {a.TotalStock} ad.  •  Maliyet Değeri: {a.TotalStockValue:N2} ₺  •  Toplam Satılan: {a.TotalSoldQuantity} ad.  •  Depolar: {whs}";
        }
        catch
        {
            // Sessizce geçilir
        }
    }

    protected override void OnThemeChanged(bool isDark) => _view.RefreshData();

    private async Task ShowSelectedAnalyticsAsync()
    {
        var id = GetSelectedProductId();
        if (!id.HasValue) return;
        await RunSafeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var catalog = scope.ServiceProvider.GetRequiredService<ProductCatalogService>();
            var a = await catalog.GetAnalyticsAsync(id.Value, ct);
            var whLines = string.Join(Environment.NewLine, a.WarehouseBreakdown.Select(w => $"  • {w.WarehouseName}: {w.Quantity} adet"));
            var msg = $"Toplam Stok: {a.TotalStock} adet\nStok Maliyet Değeri: {a.TotalStockValue:N2} ₺\nToplam Satılan: {a.TotalSoldQuantity} adet\n\nDepo Dağılımı:\n{(string.IsNullOrEmpty(whLines) ? "  Stok kaydı yok" : whLines)}";
            XtraMessageBox.Show(this, msg, "Ürün Stok Analitiği", MessageBoxButtons.OK, MessageBoxIcon.Information);
        });
    }

    private async Task<ButtonActionOutcome> ExportExcelAsync()
    {
        using var sfd = new SaveFileDialog { Filter = "Excel Dosyası (*.xlsx)|*.xlsx", FileName = $"Treadix_Urunler_{DateTime.Now:yyyyMMdd_HHmm}.xlsx" };
        if (sfd.ShowDialog(this) != DialogResult.OK) return ButtonActionOutcome.Cancelled;

        await RunSafeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var exporter = scope.ServiceProvider.GetRequiredService<TabularExportImportService>();
            var headers = new[] { "SKU", "Marka", "Desen", "Mevsim", "Ebat", "DOT", "Barkod", "Alış Fiyatı", "Satış Fiyatı", "KDV %", "Stok", "Min. Stok" };
            var rows = _currentRows.Select(x => (IReadOnlyList<object?>)[
                x.Code, x.BrandName, x.PatternName, x.SeasonName, x.TireSize, x.Dot,
                string.Join(", ", x.Barcodes), x.PurchasePrice, x.SalePrice, x.VatRate, x.TotalStock, x.MinimumStock]);

            await exporter.ExportToExcelAsync(sfd.FileName, "Ürünler", headers, rows, ct);
            Notifications.Success("Excel Aktarımı", $"Dosya kaydedildi: {Path.GetFileName(sfd.FileName)}");
        });
        return ButtonActionOutcome.Success;
    }

    private async Task<ButtonActionOutcome> ImportExcelAsync()
    {
        if (!Session.HasPermission("Stock.*"))
        {
            Notifications.Warning("Yetkisiz İşlem", "Toplu ürün aktarım yetkiniz bulunmuyor.");
            return ButtonActionOutcome.NoOperation;
        }
        using var ofd = new OpenFileDialog { Filter = "Excel Dosyası (*.xlsx)|*.xlsx" };
        if (ofd.ShowDialog(this) != DialogResult.OK) return ButtonActionOutcome.Cancelled;

        await RunSafeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var importer = scope.ServiceProvider.GetRequiredService<ProductBulkImportService>();
            var report = await importer.ImportFromExcelAsync(ofd.FileName, Session.UserId, ct);
            var errSummary = report.Errors.Count > 0 ? $"\n\nİlk hatalar:\n{string.Join(Environment.NewLine, report.Errors.Take(8))}" : string.Empty;
            XtraMessageBox.Show(this,
                $"Mod: {report.Mode}\nToplam Satır: {report.TotalRows}\nYeni Ürün: {report.CreatedProducts}\nGüncellenen Stok: {report.UpdatedStocks}\nAtlanan: {report.SkippedRows}{errSummary}",
                "Excel İçe Aktarım Raporu", MessageBoxButtons.OK, MessageBoxIcon.Information);
            await RefreshDataAsync(ct);
        });
        return ButtonActionOutcome.Success;
    }
}
