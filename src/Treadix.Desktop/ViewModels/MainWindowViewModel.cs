using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Treadix.Backup;
using Treadix.Desktop.Services;
using Treadix.Domain.Entities;
using Treadix.Domain.Enums;
using Treadix.Domain.Finance;
using Treadix.Domain.Parsing;
using Treadix.Hardware.Barcodes;
using Treadix.Hardware.Printing;
using Treadix.Infrastructure.Configuration;
using Treadix.Infrastructure.Database;
using Treadix.Infrastructure.Services;
using Treadix.Reporting.Pdf;
using Treadix.Reporting.Tabular;

namespace Treadix.Desktop.ViewModels;

public sealed record NavModuleItem(string Id, string Title, string Category, string IconKey);

public sealed record ProductGridRow(
    long Id,
    string Code,
    string Brand,
    string Pattern,
    string Season,
    string TireSize,
    string Dot,
    string Barcode,
    decimal PurchasePrice,
    decimal SalePrice,
    int TotalStock,
    int MinStock,
    string StockStatus);

public sealed record StockGridRow(
    long StockId,
    long ProductId,
    long WarehouseId,
    string WarehouseName,
    string ProductCode,
    string BrandName,
    string TireSize,
    int Quantity,
    int MinStock,
    string Status);

public sealed record OperationDocRow(
    long Id,
    string DocType,
    string Counterparty,
    string Warehouse,
    string Status,
    int ItemCount,
    decimal TotalAmount,
    DateTimeOffset Date,
    string? Note);

public sealed partial class MainWindowViewModel : ObservableObject
{
    private readonly TreadixDbContext _db;
    private readonly DashboardService _dashboardService;
    private readonly StockEngine _stockEngine;
    private readonly DocumentWorkflowService _workflowService;
    private readonly PdfDocumentGenerator _pdfGenerator;
    private readonly TabularExportImportService _tabularService;
    private readonly BarcodeHardwareService _barcodeHardware;
    private readonly LabelDesignerEngine _labelEngine;
    private readonly IRawPrinter _rawPrinter;
    private readonly BackupArchiveService _backupService;
    private readonly ThemeService _themeService;
    private readonly DispatcherTimer _clockTimer;

    public MainWindowViewModel(
        TreadixDbContext db,
        DashboardService dashboardService,
        StockEngine stockEngine,
        DocumentWorkflowService workflowService,
        PdfDocumentGenerator pdfGenerator,
        TabularExportImportService tabularService,
        BarcodeHardwareService barcodeHardware,
        LabelDesignerEngine labelEngine,
        IRawPrinter rawPrinter,
        BackupArchiveService backupService,
        ThemeService themeService)
    {
        _db = db;
        _dashboardService = dashboardService;
        _stockEngine = stockEngine;
        _workflowService = workflowService;
        _pdfGenerator = pdfGenerator;
        _tabularService = tabularService;
        _barcodeHardware = barcodeHardware;
        _labelEngine = labelEngine;
        _rawPrinter = rawPrinter;
        _backupService = backupService;
        _themeService = themeService;

        NavigationModules =
        [
            new("Dashboard", "Kontrol Paneli", "GENEL", "Icon.Dashboard"),
            new("Products", "Ürünler (Lastik)", "STOK VE ÜRÜN", "Icon.Product"),
            new("Stock", "Stok Yönetimi", "STOK VE ÜRÜN", "Icon.Stock"),
            new("Brands", "Markalar", "ANA VERİ", "Icon.MasterData"),
            new("Warehouses", "Depolar", "ANA VERİ", "Icon.MasterData"),
            new("Customers", "Müşteriler", "ANA VERİ", "Icon.MasterData"),
            new("Suppliers", "Tedarikçiler", "ANA VERİ", "Icon.MasterData"),
            new("Sales", "Satış İşlemleri", "OPERASYONLAR", "Icon.Sales"),
            new("Purchase", "Satın Alma", "OPERASYONLAR", "Icon.Purchase"),
            new("Transfer", "Depo Transfer", "OPERASYONLAR", "Icon.Transfer"),
            new("InventoryCount", "Fiziksel Sayım", "OPERASYONLAR", "Icon.Inventory"),
            new("Hardware", "Barkod & Etiket", "DONANIM", "Icon.Hardware"),
            new("Admin", "Yönetim & Yedekleme", "SİSTEM", "Icon.Admin")
        ];

        _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _clockTimer.Tick += (_, _) => CurrentTimeText = DateTime.Now.ToString("dd.MM.yyyy  HH:mm:ss");
        _clockTimer.Start();
        CurrentTimeText = DateTime.Now.ToString("dd.MM.yyyy  HH:mm:ss");

        SelectedModule = NavigationModules[0];
        UpdateThemeLabel();
    }

    public ObservableCollection<NavModuleItem> NavigationModules { get; }
    public ObservableCollection<ProductGridRow> Products { get; } = [];
    public ObservableCollection<StockGridRow> Stocks { get; } = [];
    public ObservableCollection<CriticalStockRow> CriticalStocks { get; } = [];
    public ObservableCollection<DailyTrendPoint> WeeklyTrend { get; } = [];
    public ObservableCollection<RecentActivityRow> RecentActivities { get; } = [];
    public ObservableCollection<OperationDocRow> OperationDocs { get; } = [];
    public ObservableCollection<Brand> Brands { get; } = [];
    public ObservableCollection<Warehouse> Warehouses { get; } = [];
    public ObservableCollection<Customer> Customers { get; } = [];
    public ObservableCollection<Supplier> Suppliers { get; } = [];
    public ObservableCollection<HardwareDeviceInfo> HardwareDevices { get; } = [];
    public ObservableCollection<string> InstalledPrinters { get; } = [];
    public ObservableCollection<AuditLog> AuditLogs { get; } = [];

    [ObservableProperty] private NavModuleItem? _selectedModule;
    [ObservableProperty] private string _activeModuleId = "Dashboard";
    [ObservableProperty] private string _activeModuleTitle = "Kontrol Paneli";
    [ObservableProperty] private string _activeModuleCategory = "GENEL";
    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private string _statusMessage = "Sistem hazır.";
    [ObservableProperty] private string _currentUserText = "admin (Sistem Yöneticisi)";
    [ObservableProperty] private string _databaseStatusText = "Veritabanı: BAĞLI (İzole SQLite Demo)";
    [ObservableProperty] private string _currentTimeText = string.Empty;
    [ObservableProperty] private string _themeButtonText = "Tema: Sistem";
    [ObservableProperty] private bool _isBusy;

    // Dashboard KPIs
    [ObservableProperty] private int _kpiTotalProducts;
    [ObservableProperty] private int _kpiTotalStockUnits;
    [ObservableProperty] private int _kpiCriticalStock;
    [ObservableProperty] private int _kpiTotalCustomers;
    [ObservableProperty] private int _kpiTotalWarehouses;
    [ObservableProperty] private decimal _kpiTodaySales;
    [ObservableProperty] private decimal _kpiTodayPurchases;

    // Hardware & Label Designer state
    [ObservableProperty] private string _selectedPrinter = string.Empty;
    [ObservableProperty] private PrinterProtocol _selectedProtocol = PrinterProtocol.Zpl2;
    [ObservableProperty] private string _labelPreviewCommand = string.Empty;

    // Quick Add Product inline fields
    [ObservableProperty] private string _newProductCode = string.Empty;
    [ObservableProperty] private string _newProductSize = "205/55R16 91V";
    [ObservableProperty] private string _newProductDot = "1226";
    [ObservableProperty] private decimal _newProductPrice = 2950m;

    partial void OnSelectedModuleChanged(NavModuleItem? value)
    {
        if (value is null) return;
        ActiveModuleId = value.Id;
        ActiveModuleTitle = value.Title;
        ActiveModuleCategory = value.Category;
        _ = LoadActiveModuleAsync();
    }

    partial void OnSearchQueryChanged(string value)
    {
        if (ActiveModuleId is "Products" or "Stock")
        {
            _ = LoadActiveModuleAsync();
        }
    }

    [RelayCommand]
    public async Task InitializeAsync()
    {
        await LoadActiveModuleAsync();
    }

    [RelayCommand]
    public void NavigateTo(string moduleId)
    {
        var target = NavigationModules.FirstOrDefault(m => m.Id == moduleId);
        if (target is not null)
        {
            SelectedModule = target;
        }
    }

    [RelayCommand]
    public void CycleTheme()
    {
        _themeService.CycleTheme();
        UpdateThemeLabel();
        StatusMessage = $"Görünüm teması güncellendi ({ThemeButtonText}).";
    }

    private void UpdateThemeLabel()
    {
        ThemeButtonText = _themeService.CurrentPreference switch
        {
            ThemePreference.Light => "Tema: Açık",
            ThemePreference.Dark => "Tema: Koyu",
            _ => "Tema: Sistem"
        };
    }

    [RelayCommand]
    public async Task LoadActiveModuleAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            switch (ActiveModuleId)
            {
                case "Dashboard":
                    await LoadDashboardAsync();
                    break;
                case "Products":
                    await LoadProductsAsync();
                    break;
                case "Stock":
                    await LoadStocksAsync();
                    break;
                case "Brands":
                    Brands.Clear();
                    foreach (var b in await _db.Brands.AsNoTracking().OrderBy(x => x.Name).ToListAsync()) Brands.Add(b);
                    break;
                case "Warehouses":
                    Warehouses.Clear();
                    foreach (var w in await _db.Warehouses.AsNoTracking().OrderBy(x => x.Name).ToListAsync()) Warehouses.Add(w);
                    break;
                case "Customers":
                    Customers.Clear();
                    foreach (var c in await _db.Customers.AsNoTracking().OrderBy(x => x.Name).ToListAsync()) Customers.Add(c);
                    break;
                case "Suppliers":
                    Suppliers.Clear();
                    foreach (var s in await _db.Suppliers.AsNoTracking().OrderBy(x => x.Name).ToListAsync()) Suppliers.Add(s);
                    break;
                case "Sales":
                case "Purchase":
                case "Transfer":
                case "InventoryCount":
                    await LoadOperationsAsync(ActiveModuleId);
                    break;
                case "Hardware":
                    LoadHardware();
                    break;
                case "Admin":
                    AuditLogs.Clear();
                    foreach (var a in await _db.AuditLogs.AsNoTracking().OrderByDescending(x => x.Timestamp).Take(50).ToListAsync()) AuditLogs.Add(a);
                    break;
            }
            StatusMessage = $"{ActiveModuleTitle} verileri yüklendi.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Hata: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadDashboardAsync()
    {
        var summary = await _dashboardService.GetSummaryAsync();
        KpiTotalProducts = summary.TotalProducts;
        KpiTotalStockUnits = summary.TotalStockUnits;
        KpiCriticalStock = summary.CriticalStockCount;
        KpiTotalCustomers = summary.TotalCustomers;
        KpiTotalWarehouses = summary.TotalWarehouses;
        KpiTodaySales = summary.TodaySalesTotal;
        KpiTodayPurchases = summary.TodayPurchaseTotal;

        CriticalStocks.Clear();
        foreach (var c in summary.CriticalItems) CriticalStocks.Add(c);

        WeeklyTrend.Clear();
        foreach (var t in summary.WeeklySalesTrend) WeeklyTrend.Add(t);

        RecentActivities.Clear();
        foreach (var a in summary.RecentActivities) RecentActivities.Add(a);
    }

    private async Task LoadProductsAsync()
    {
        var q = SearchQuery.Trim();
        var normalizedSize = TireSizeParser.NormalizeForSearch(q);

        var items = await _db.Products.AsNoTracking()
            .Include(p => p.Brand)
            .Include(p => p.Pattern)
            .Include(p => p.Season)
            .Include(p => p.Barcodes)
            .Include(p => p.Stocks)
            .OrderBy(p => p.Code)
            .ToListAsync();

        Products.Clear();
        foreach (var p in items)
        {
            var sizeStr = TireSizeParser.Format(p.Width, p.Height, p.Radius, p.LoadIndex, p.SpeedIndex);
            var barcode = p.Barcodes.FirstOrDefault()?.Barcode ?? "-";
            var totalQty = p.Stocks.Sum(s => s.Quantity);

            if (!string.IsNullOrEmpty(q))
            {
                var compact = TireSizeParser.NormalizeForSearch(sizeStr);
                var hit = p.Code.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || (p.Brand?.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false)
                    || (p.Pattern?.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false)
                    || sizeStr.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || compact.Contains(normalizedSize, StringComparison.OrdinalIgnoreCase)
                    || p.Barcodes.Any(b => b.Barcode.Contains(q, StringComparison.OrdinalIgnoreCase));
                if (!hit) continue;
            }

            var status = totalQty <= 0 ? "Tükendi" : totalQty <= p.MinimumStock ? "Kritik" : "Normal";
            Products.Add(new ProductGridRow(
                p.Id, p.Code, p.Brand?.Name ?? "-", p.Pattern?.Name ?? "-", p.Season?.Name ?? "-",
                sizeStr, p.Dot ?? "-", barcode, p.PurchasePrice, p.SalePrice, totalQty, p.MinimumStock, status));
        }
    }

    private async Task LoadStocksAsync()
    {
        var q = SearchQuery.Trim();
        var items = await _db.Stocks.AsNoTracking()
            .Include(s => s.Warehouse)
            .Include(s => s.Product).ThenInclude(p => p!.Brand)
            .OrderBy(s => s.Quantity)
            .ToListAsync();

        Stocks.Clear();
        foreach (var s in items)
        {
            if (s.Product is null) continue;
            var sizeStr = TireSizeParser.Format(s.Product.Width, s.Product.Height, s.Product.Radius, s.Product.LoadIndex, s.Product.SpeedIndex);
            if (!string.IsNullOrEmpty(q) &&
                !s.Product.Code.Contains(q, StringComparison.OrdinalIgnoreCase) &&
                !(s.Warehouse?.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false) &&
                !sizeStr.Contains(q, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var status = s.Quantity < 4 ? "Kritik" : s.Quantity == 4 ? "Uyarı" : "Normal";
            Stocks.Add(new StockGridRow(
                s.Id, s.ProductId, s.WarehouseId, s.Warehouse?.Name ?? "-",
                s.Product.Code, s.Product.Brand?.Name ?? "-", sizeStr,
                s.Quantity, s.Product.MinimumStock, status));
        }
    }

    private async Task LoadOperationsAsync(string moduleId)
    {
        OperationDocs.Clear();
        if (moduleId == "Sales")
        {
            var sales = await _db.Sales.AsNoTracking().Include(s => s.Customer).Include(s => s.Warehouse).Include(s => s.Items).OrderByDescending(s => s.SoldAt).ToListAsync();
            foreach (var s in sales)
            {
                var total = FinancialCalculator.CalculateDocumentTotals(s.Items.Select(i => FinancialCalculator.CalculateLine(i.Quantity, i.UnitPrice, i.DiscountRate, i.VatRate))).GrandTotal;
                OperationDocs.Add(new OperationDocRow(s.Id, "Satış", s.Customer?.Name ?? "Perakende", s.Warehouse?.Name ?? "-", s.Status.ToString(), s.Items.Count, total, s.SoldAt, s.Note));
            }
        }
        else if (moduleId == "Purchase")
        {
            var pos = await _db.PurchaseOrders.AsNoTracking().Include(p => p.Supplier).Include(p => p.Warehouse).Include(p => p.Items).OrderByDescending(p => p.OrderedAt).ToListAsync();
            foreach (var p in pos)
            {
                var total = FinancialCalculator.CalculateDocumentTotals(p.Items.Select(i => FinancialCalculator.CalculateLine(i.Quantity, i.UnitPrice, i.DiscountRate, i.VatRate))).GrandTotal;
                OperationDocs.Add(new OperationDocRow(p.Id, "Satın Alma", p.Supplier?.Name ?? "-", p.Warehouse?.Name ?? "-", p.Status.ToString(), p.Items.Count, total, p.OrderedAt, p.Note));
            }
        }
        else if (moduleId == "Transfer")
        {
            var trs = await _db.Transfers.AsNoTracking().Include(t => t.SourceWarehouse).Include(t => t.DestinationWarehouse).Include(t => t.Items).OrderByDescending(t => t.TransferredAt).ToListAsync();
            foreach (var t in trs)
            {
                OperationDocs.Add(new OperationDocRow(t.Id, "Transfer", t.SourceWarehouse?.Name ?? "-", t.DestinationWarehouse?.Name ?? "-", t.Status.ToString(), t.Items.Count, t.Items.Sum(x => x.Quantity), t.TransferredAt, t.Note));
            }
        }
        else if (moduleId == "InventoryCount")
        {
            var invs = await _db.InventoryCounts.AsNoTracking().Include(i => i.Warehouse).Include(i => i.Items).OrderByDescending(i => i.CountedAt).ToListAsync();
            foreach (var i in invs)
            {
                OperationDocs.Add(new OperationDocRow(i.Id, "Sayım", "Fiziksel Sayım", i.Warehouse?.Name ?? "-", i.Status.ToString(), i.Items.Count, i.Items.Sum(x => x.CountedQuantity), i.CountedAt, i.Note));
            }
        }
    }

    private void LoadHardware()
    {
        HardwareDevices.Clear();
        foreach (var d in _barcodeHardware.DiscoverDevices()) HardwareDevices.Add(d);

        InstalledPrinters.Clear();
        foreach (var p in _rawPrinter.GetInstalledPrinters()) InstalledPrinters.Add(p);
        if (string.IsNullOrEmpty(SelectedPrinter) && InstalledPrinters.Count > 0)
        {
            SelectedPrinter = InstalledPrinters[0];
        }
        RefreshLabelPreview();
    }

    [RelayCommand]
    public void RefreshLabelPreview()
    {
        var sample = new LabelRenderData("LAS-2055516-ICE2", "LASSA", "205/55R16 91H", "8690000100001", "2.850,00 TL", "3825");
        LabelPreviewCommand = _labelEngine.Render(SelectedProtocol, sample);
    }

    [RelayCommand]
    public async Task QuickAddProductAsync()
    {
        var parsedSize = TireSizeParser.Parse(NewProductSize);
        if (!parsedSize.Ok)
        {
            StatusMessage = parsedSize.ErrorMessage;
            return;
        }

        var parsedDot = DotCodeParser.Parse(NewProductDot);
        if (!parsedDot.Ok)
        {
            StatusMessage = parsedDot.ErrorMessage;
            return;
        }

        var brand = await _db.Brands.FirstOrDefaultAsync();
        var pattern = await _db.Patterns.FirstOrDefaultAsync();
        var season = await _db.Seasons.FirstOrDefaultAsync();
        if (brand is null || pattern is null || season is null) return;

        var code = string.IsNullOrWhiteSpace(NewProductCode)
            ? $"TRD-{parsedSize.Width}{parsedSize.Height}{parsedSize.Radius:0}-{Random.Shared.Next(100, 999)}"
            : NewProductCode.Trim().ToUpperInvariant();

        var product = new Product
        {
            Code = code,
            BrandId = brand.Id,
            PatternId = pattern.Id,
            SeasonId = season.Id,
            Width = parsedSize.Width,
            Height = parsedSize.Height,
            Radius = parsedSize.Radius,
            LoadIndex = parsedSize.LoadIndex,
            SpeedIndex = parsedSize.SpeedIndex,
            Dot = NewProductDot.Trim(),
            DotWeek = parsedDot.Week,
            DotYear = parsedDot.Year,
            PurchasePrice = Math.Round(NewProductPrice * 0.80m, 2),
            WholesalePrice = Math.Round(NewProductPrice * 0.90m, 2),
            SalePrice = NewProductPrice,
            VatRate = 20,
            MinimumStock = 5
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync();
        NewProductCode = string.Empty;
        await LoadProductsAsync();
        StatusMessage = $"Yeni ürün eklendi: {code} ({TireSizeParser.Format(parsedSize.Width, parsedSize.Height, parsedSize.Radius, parsedSize.LoadIndex, parsedSize.SpeedIndex)})";
    }

    [RelayCommand]
    public async Task ExportProductsExcelAsync()
    {
        var path = Path.Combine(AppPaths.LocalDataRoot, $"treadix_urunler_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
        await _tabularService.ExportToExcelAsync(
            path,
            "Ürünler",
            ["Kod", "Marka", "Desen", "Mevsim", "Ebat", "DOT", "Barkod", "Alış", "Satış", "Stok"],
            Products.Select(p => (IReadOnlyList<object?>)[p.Code, p.Brand, p.Pattern, p.Season, p.TireSize, p.Dot, p.Barcode, p.PurchasePrice, p.SalePrice, p.TotalStock]));
        StatusMessage = $"Excel dışa aktarıldı: {path}";
    }

    [RelayCommand]
    public async Task GenerateSamplePdfAsync()
    {
        var path = Path.Combine(AppPaths.LocalDataRoot, $"treadix_rapor_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");
        var pdfBytes = _pdfGenerator.GenerateCommercialDocumentPdf(new DocumentPdfModel(
            "Stok & Ürün Fiyat Listesi",
            $"RPR-{DateTime.Now:yyyyMMdd-HHmm}",
            DateTimeOffset.UtcNow,
            "Depo",
            "Tüm Depolar",
            "Merkez",
            "Güncel",
            "Treadix Enterprise ERP (.NET 10) tarafından oluşturuldu.",
            Products.Take(25).Select(p => new DocumentPdfItem(p.Code, $"{p.Brand} {p.Pattern} {p.TireSize}", Math.Max(1, p.TotalStock), p.SalePrice, 0m, 20)).ToList()));
        await File.WriteAllBytesAsync(path, pdfBytes);
        StatusMessage = $"PDF raporu oluşturuldu: {path}";
    }

    [RelayCommand]
    public async Task CreateEncryptedBackupAsync()
    {
        var outPath = Path.Combine(AppPaths.BackupsDirectory, $"treadix_backup_{DateTime.Now:yyyyMMdd_HHmmss}.treadixbak");
        var sqlSnapshot = $"-- Treadix v1.0.0 Snapshot ({DateTimeOffset.UtcNow:O})\n-- Products: {await _db.Products.CountAsync()}, Stocks: {await _db.Stocks.CountAsync()}\n";
        var manifest = await _backupService.CreateArchiveAsync(sqlSnapshot, outPath, encryptionPassphrase: null, databaseEngine: "sqlite-demo");
        StatusMessage = $"Yedek oluşturuldu (SHA-256: {manifest.SqlSha256[..12]}...): {Path.GetFileName(outPath)}";
    }
}
