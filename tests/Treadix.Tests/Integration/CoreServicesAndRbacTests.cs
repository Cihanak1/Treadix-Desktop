using CommunityToolkit.Mvvm.Messaging;
using FluentValidation;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Treadix.Application.Contracts;
using Treadix.Domain.Entities;
using Treadix.Infrastructure.Database;
using Treadix.Infrastructure.Services;
using Treadix.Reporting.Import;
using Treadix.Reporting.Tabular;
using Treadix.Security;
using Xunit;

namespace Treadix.Tests.Integration;

public sealed class CoreServicesAndRbacTests
{
    private static async Task<(SqliteConnection Conn, TreadixDbContext Db)> CreateDbAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        await conn.OpenAsync();
        var options = new DbContextOptionsBuilder<TreadixDbContext>().UseSqlite(conn).Options;
        var db = new TreadixDbContext(options);
        await new DatabaseBootstrapper(db).InitializeAsync(seedDemoData: true);
        return (conn, db);
    }

    [Fact]
    public async Task MasterDataService_ValidatesAndPerformsFullCrud()
    {
        var (conn, db) = await CreateDbAsync();
        await using var _ = conn;
        await using var __ = db;

        var svc = new MasterDataService(db);

        var brand = await svc.SaveBrandAsync(new Brand { Name = "  hankook  " });
        Assert.Equal("HANKOOK", brand.Name);

        brand.Name = "hankook pro";
        await svc.SaveBrandAsync(brand);
        var paged = await svc.GetBrandsAsync("HANKOOK");
        Assert.Single(paged.Items);
        Assert.Equal("HANKOOK PRO", paged.Items[0].Name);

        await svc.DeleteBrandAsync(brand.Id);
        Assert.Empty((await svc.GetBrandsAsync("HANKOOK")).Items);

        // Invalid tax number & email must be rejected by FluentValidation
        await Assert.ThrowsAsync<ValidationException>(() =>
            svc.SaveCustomerAsync(new Customer { Code = "C-ERR", Name = "Hatalı Cari", TaxNumber = "123", Email = "not-an-email" }));
    }

    [Fact]
    public async Task ProductCatalogService_HandlesMultiBarcodeInitialStockAndAnalytics()
    {
        var (conn, db) = await CreateDbAsync();
        await using var _ = conn;
        await using var __ = db;

        var messenger = new WeakReferenceMessenger();
        var stockEngine = new StockEngine(db, messenger);
        var svc = new ProductCatalogService(db, stockEngine, messenger);

        var brand = await db.Brands.FirstAsync();
        var pattern = await db.Patterns.FirstAsync();
        var season = await db.Seasons.FirstAsync();
        var warehouse = await db.Warehouses.FirstAsync();

        var created = await svc.SaveProductAsync(
            new Product
            {
                Code = "test-2255017",
                BrandId = brand.Id,
                PatternId = pattern.Id,
                SeasonId = season.Id,
                Width = 225,
                Height = 50,
                Radius = 17m,
                LoadIndex = 98,
                SpeedIndex = "W",
                Dot = "1426",
                PurchasePrice = 3100m,
                WholesalePrice = 3500m,
                SalePrice = 3950m,
                MinimumStock = 10
            },
            barcodes: ["8699999000001", "8699999000002"],
            initialWarehouseId: warehouse.Id,
            initialStockQuantity: 6);

        Assert.Equal("TEST-2255017", created.Code);
        Assert.Equal(14, created.DotWeek);
        Assert.Equal(2026, created.DotYear);

        var bySize = await svc.SearchAsync(new ProductFilterQuery(SearchText: "225/50R17"));
        Assert.Contains(bySize.Items, x => x.Code == "TEST-2255017");

        var byBarcode = await svc.SearchAsync(new ProductFilterQuery(SearchText: "8699999000002"));
        Assert.Single(byBarcode.Items);

        var analytics = await svc.GetAnalyticsAsync(created.Id);
        Assert.Equal(6, analytics.TotalStock);
        Assert.Equal(18600m, analytics.TotalStockValue);
        Assert.Single(analytics.RecentMovements);
    }

    [Fact]
    public async Task AuthAndRbacService_UpgradesLegacyHashOnLogin_And_PreservesRolePermissions()
    {
        var (conn, db) = await CreateDbAsync();
        await using var _ = conn;
        await using var __ = db;

        var hasher = new PasswordHasher();
        var auth = new AuthAndRbacService(db, hasher, new WeakReferenceMessenger());

        // 1. Login with seeded legacy admin hash -> succeeds and transparently upgrades to v2$100000$
        var res = await auth.LoginAsync("admin", "admin");
        Assert.True(res.Success, res.ErrorMessage);
        Assert.True(AuthAndRbacService.HasPermission(res.Session!, "Sales.*"));

        var upgradedUser = await db.Users.FirstAsync(u => u.Username == "admin");
        Assert.StartsWith("v2$100000$", upgradedUser.PasswordHash);

        // Second login works with upgraded v2 hash
        var res2 = await auth.LoginAsync("admin", "admin");
        Assert.True(res2.Success);

        // Wrong password rejected
        Assert.False((await auth.LoginAsync("admin", "wrong")).Success);

        // 2. Role Permission Matrix regression test (modifying User role must not wipe Admin role)
        var userRole = await db.Roles.FirstAsync(r => r.Name == "User");
        var salesPerm = await db.Permissions.FirstAsync(p => p.Code == "Sales.*");
        var stockPerm = await db.Permissions.FirstAsync(p => p.Code == "Stock.*");

        await auth.SaveRolePermissionsAsync(userRole.Id, [salesPerm.Id, stockPerm.Id], actorUserId: upgradedUser.Id);
        var loadedIds = await auth.GetRolePermissionIdsAsync(userRole.Id);
        Assert.Equal(2, loadedIds.Count);
        Assert.Contains(salesPerm.Id, loadedIds);

        var adminRole = await db.Roles.FirstAsync(r => r.Name == "Admin");
        var adminIds = await auth.GetRolePermissionIdsAsync(adminRole.Id);
        Assert.Equal(5, adminIds.Count);
    }

    [Fact]
    public async Task ProductBulkImportService_ImportsFullExcelAndQuickStockUpdate()
    {
        var (conn, db) = await CreateDbAsync();
        await using var _ = conn;
        await using var __ = db;

        var tabular = new TabularExportImportService();
        var stockEngine = new StockEngine(db, new WeakReferenceMessenger());
        var importer = new ProductBulkImportService(db, stockEngine, tabular);
        var admin = await db.Users.FirstAsync();

        var tempDir = Path.Combine(Path.GetTempPath(), $"treadix-import-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            // 1. Full Product Import via Excel (.xlsx)
            var fullXlsx = Path.Combine(tempDir, "full_import.xlsx");
            await tabular.ExportToExcelAsync(
                fullXlsx,
                "Ürünler",
                ["Kod", "Marka", "Desen", "Mevsim", "Ebat", "DOT", "Barkod", "Alış Fiyatı", "Satış Fiyatı", "Miktar"],
                [["FAL-2055516-Z", "FALKEN", "ZIEX ZE310", "Yaz", "205/55R16 91V", "2226", "8698888777766", "2.100,50", "2.650,00", 14]]);

            var report1 = await importer.ImportFromExcelAsync(fullXlsx, admin.Id);
            Assert.Equal("FullProductImport", report1.Mode);
            Assert.Equal(1, report1.CreatedProducts);
            Assert.Equal(1, report1.UpdatedStocks);
            Assert.Empty(report1.Errors);

            // 2. Quick Stock Update Mode via Excel (.xlsx)
            var quickXlsx = Path.Combine(tempDir, "quick_stock.xlsx");
            await tabular.ExportToExcelAsync(
                quickXlsx,
                "Stok",
                ["Barkod", "Miktar"],
                [["8698888777766", 20]]);

            var report2 = await importer.ImportFromExcelAsync(quickXlsx, admin.Id);
            Assert.Equal("QuickStockUpdate", report2.Mode);
            Assert.Equal(1, report2.UpdatedStocks);
            Assert.Empty(report2.Errors);

            var product = await db.Products.Include(p => p.Stocks).FirstAsync(p => p.Code == "FAL-2055516-Z");
            Assert.Equal(20, product.Stocks.Sum(s => s.Quantity));
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }
}
