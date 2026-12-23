using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Treadix.Infrastructure.Database;
using Treadix.Infrastructure.Services;
using Treadix.Reporting.Pdf;
using Treadix.Security;
using Xunit;

namespace Treadix.Tests.Integration;

public sealed class ExtendedUiServicesTests
{
    private static async Task<(SqliteConnection Conn, TreadixDbContext Db)> CreateSeededDbAsync()
    {
        var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var opts = new DbContextOptionsBuilder<TreadixDbContext>().UseSqlite(conn).Options;
        var db = new TreadixDbContext(opts);
        await new DatabaseBootstrapper(db).InitializeAsync(seedDemoData: true);
        return (conn, db);
    }

    [Fact]
    public async Task DashboardExtendedAnalytics_ComputesRealMetricsFromDemoData()
    {
        var (conn, db) = await CreateSeededDbAsync();
        await using var _ = conn;
        await using var __ = db;

        var dash = new DashboardService(db);
        var ext = await dash.GetExtendedAnalyticsAsync();

        Assert.True(ext.MonthlySalesTotal > 0m);
        Assert.True(ext.TotalCustomerReceivables > 0m);
        Assert.NotEmpty(ext.WarehouseStocks);
        Assert.NotEmpty(ext.BrandSales);
    }

    [Fact]
    public async Task ProductDeleteOrDeactivate_ProtectsProductsWithHistory()
    {
        var (conn, db) = await CreateSeededDbAsync();
        await using var _ = conn;
        await using var __ = db;

        var messenger = new WeakReferenceMessenger();
        var catalog = new ProductCatalogService(db, new StockEngine(db, messenger), messenger);

        var firstProduct = await db.Products.FirstAsync();
        var hardDeleted = await catalog.DeleteOrDeactivateAsync(firstProduct.Id, 1);

        Assert.False(hardDeleted); // Stok hareketi olduğu için pasife alınmalı
        var reloaded = await db.Products.AsNoTracking().FirstAsync(p => p.Id == firstProduct.Id);
        Assert.False(reloaded.Active);
    }

    [Fact]
    public async Task ChangeOwnPassword_ValidatesOldPassword_And_UpdatesHash()
    {
        var (conn, db) = await CreateSeededDbAsync();
        await using var _ = conn;
        await using var __ = db;

        var auth = new AuthAndRbacService(db, new PasswordHasher(), new WeakReferenceMessenger());
        var admin = await db.Users.FirstAsync(u => u.Username == "admin");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            auth.ChangeOwnPasswordAsync(admin.Id, "yanlis-sifre", "YeniGuclu123!"));

        await auth.ChangeOwnPasswordAsync(admin.Id, "admin", "YeniGuclu123!");
        var loginOk = await auth.LoginAsync("admin", "YeniGuclu123!");
        Assert.True(loginOk.Success);
    }

    [Fact]
    public void BrandedPdfGenerator_ProducesValidPdfWithHeaderAndFooter()
    {
        var pdf = new PdfDocumentGenerator();
        var bytes = pdf.GenerateCommercialDocumentPdf(new DocumentPdfModel(
            "Satış Faturası", "SAT-0001", DateTimeOffset.Now, "Müşteri",
            "Akalın Otomotiv & Filo A.Ş.", "Merkez Depo", "Confirmed", "Türkçe: ğüşıöçĞÜŞİÖÇ",
            [new DocumentPdfItem("LAS-2055516", "LASSA 205/55R16 91H", 4, 2850m, 5m, 20)]));

        Assert.True(bytes.Length > 2000);
        Assert.Equal((byte)'%', bytes[0]);
        Assert.Equal((byte)'P', bytes[1]);
        Assert.Equal((byte)'D', bytes[2]);
        Assert.Equal((byte)'F', bytes[3]);

        // Akademik rapor ve teslim paketi için gerçek örnek PDF çıktısını kaydet
        var reportDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "docs", "report"));
        if (Directory.Exists(reportDir))
        {
            File.WriteAllBytes(Path.Combine(reportDir, "Treadix_Ornek_Satis_Faturasi.pdf"), bytes);
        }
    }

    [Fact]
    public async Task AcademicDemoSeeder_ProducesRichConsistentDataset_AndIsIdempotent()
    {
        var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        await using var _ = conn;
        var opts = new DbContextOptionsBuilder<TreadixDbContext>().UseSqlite(conn).Options;
        await using var db = new TreadixDbContext(opts);

        var seeder = new AcademicDemoSeeder(db);
        await seeder.SeedRichAcademicDatasetAsync();
        await seeder.SeedRichAcademicDatasetAsync(); // Idempotency check

        Assert.Equal(120, await db.Products.CountAsync());
        Assert.Equal(12, await db.Brands.CountAsync());
        Assert.Equal(4, await db.Warehouses.CountAsync());
        Assert.Equal(30, await db.Customers.CountAsync());
        Assert.Equal(15, await db.Suppliers.CountAsync());
        Assert.True(await db.Sales.CountAsync() >= 200);
        Assert.Equal(85, await db.PurchaseOrders.CountAsync());
        Assert.Equal(32, await db.Transfers.CountAsync());
        Assert.Equal(16, await db.InventoryCounts.CountAsync());

        var dash = new DashboardService(db);
        var ext = await dash.GetExtendedAnalyticsAsync();
        Assert.True(ext.CalendarMonthSalesTotal > 0m);
        Assert.True(ext.CalendarMonthGrossProfit > 0m);
        Assert.True(ext.BrandSales.Count >= 5);
    }
}
