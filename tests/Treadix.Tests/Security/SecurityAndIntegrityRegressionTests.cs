using System.IO.Compression;
using System.Text;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Treadix.Application.Contracts;
using Treadix.Backup;
using Treadix.Domain.Entities;
using Treadix.Domain.Enums;
using Treadix.Domain.Finance;
using Treadix.Infrastructure.Database;
using Treadix.Infrastructure.Services;
using Treadix.Reporting.Pdf;
using Treadix.Reporting.Tabular;
using Treadix.Security;
using Xunit;

namespace Treadix.Tests.Security;

public sealed class SecurityAndIntegrityRegressionTests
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
    public async Task DoubleConfirm_And_DoubleCancel_AreStrictlyRejected()
    {
        var (conn, db) = await CreateDbAsync();
        await using var _ = conn;
        await using var __ = db;

        var messenger = new WeakReferenceMessenger();
        var stockEngine = new StockEngine(db, messenger);
        var crud = new DocumentQueryAndCrudService(db, stockEngine);
        var workflow = new DocumentWorkflowService(db, stockEngine, messenger);

        var admin = await db.Users.FirstAsync();
        var customer = await db.Customers.FirstAsync();
        var warehouse = await db.Warehouses.FirstAsync();
        var product = await db.Products.FirstAsync();

        var sale = await crud.CreateSaleAsync(customer.Id, warehouse.Id, admin.Id, [new DocumentLineInput(product.Id, 1, 2850m)]);
        await workflow.ConfirmSaleAsync(sale.Id, admin.Id);

        // Second confirm must throw
        await Assert.ThrowsAsync<InvalidOperationException>(() => workflow.ConfirmSaleAsync(sale.Id, admin.Id));

        // Cancel once succeeds, second cancel must throw
        await workflow.CancelSaleAsync(sale.Id, admin.Id);
        await Assert.ThrowsAsync<InvalidOperationException>(() => workflow.CancelSaleAsync(sale.Id, admin.Id));
    }

    [Fact]
    public async Task SqlInjectionAttempt_InProductSearch_DoesNotAffectDatabase()
    {
        var (conn, db) = await CreateDbAsync();
        await using var _ = conn;
        await using var __ = db;

        var svc = new ProductCatalogService(db, new StockEngine(db, new WeakReferenceMessenger()), new WeakReferenceMessenger());
        var countBefore = await db.Products.CountAsync();

        var malicious = "'; DROP TABLE products; --";
        var result = await svc.SearchAsync(new ProductFilterQuery(SearchText: malicious));

        Assert.Empty(result.Items);
        Assert.Equal(countBefore, await db.Products.CountAsync());
    }

    [Fact]
    public async Task UnauthorizedUser_And_LastAdminDeactivation_AreBlocked()
    {
        var (conn, db) = await CreateDbAsync();
        await using var _ = conn;
        await using var __ = db;

        var auth = new AuthAndRbacService(db, new PasswordHasher(), new WeakReferenceMessenger());
        var admin = await db.Users.FirstAsync(u => u.Username == "admin");
        var userRole = await db.Roles.FirstAsync(r => r.Name == "User");

        // Last active admin cannot be deactivated
        await Assert.ThrowsAsync<InvalidOperationException>(() => auth.SetUserActiveStatusAsync(admin.Id, false, admin.Id));

        // Regular user without permissions cannot access Admin.* or Purchase.*
        var normalUser = await auth.CreateUserAsync("kasiyer1", "Ahmet Kaya", "kasiyer1@treadix.local", "Kasiyer123!", userRole.Id);
        var login = await auth.LoginAsync("kasiyer1", "Kasiyer123!");
        Assert.True(login.Success);
        Assert.False(AuthAndRbacService.HasPermission(login.Session!, "Admin.*"));
        Assert.False(AuthAndRbacService.HasPermission(login.Session!, "Purchase.*"));

        // Password reset works and rejects short passwords
        await Assert.ThrowsAsync<ArgumentException>(() => auth.ResetPasswordAsync(normalUser.Id, "123", admin.Id));
        await auth.ResetPasswordAsync(normalUser.Id, "YeniSifre2026!", admin.Id);
        Assert.True((await auth.LoginAsync("kasiyer1", "YeniSifre2026!")).Success);
    }

    [Fact]
    public async Task TamperedBackupArchive_FailsSha256IntegrityCheck()
    {
        var svc = new BackupArchiveService();
        var tempDir = Path.Combine(Path.GetTempPath(), $"treadix-tamper-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            var path = Path.Combine(tempDir, "valid.treadixbak");
            await svc.CreateArchiveAsync("SELECT 1;", path);

            // Tamper database.sql inside the ZIP without updating manifest.json
            using (var zip = ZipFile.Open(path, ZipArchiveMode.Update))
            {
                var entry = zip.GetEntry("database.sql")!;
                entry.Delete();
                var evil = zip.CreateEntry("database.sql");
                await using var w = new StreamWriter(evil.Open(), Encoding.UTF8);
                await w.WriteAsync("DROP TABLE users;");
            }

            var (verification, _) = await svc.ExtractAndVerifyAsync(path);
            Assert.False(verification.Valid);
            Assert.Contains("SHA-256", verification.Error);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task InvalidExcelFile_And_InvalidPricingOrQuantity_AreRejected()
    {
        var tabular = new TabularExportImportService();
        var badFile = Path.Combine(Path.GetTempPath(), $"bad_{Guid.NewGuid():N}.xlsx");
        await File.WriteAllTextAsync(badFile, "not-a-valid-xlsx-binary");

        try
        {
            await Assert.ThrowsAnyAsync<Exception>(() => tabular.ReadExcelRowsAsync(badFile));
        }
        finally
        {
            File.Delete(badFile);
        }

        Assert.Throws<ArgumentOutOfRangeException>(() => FinancialCalculator.CalculateLine(-1, 100m));
        Assert.Throws<ArgumentOutOfRangeException>(() => FinancialCalculator.CalculateLine(1, -50m));
        Assert.Throws<ArgumentOutOfRangeException>(() => FinancialCalculator.CalculateLine(1, 100m, discountPercent: 150m));
        Assert.Throws<ArgumentOutOfRangeException>(() => FinancialCalculator.CalculateLine(1, 100m, vatRatePercent: 120));
    }

    [Fact]
    public async Task FinancialLedger_InventoryCountAdjustment_And_StockPdfReport_WorkEndToEnd()
    {
        var (conn, db) = await CreateDbAsync();
        await using var _ = conn;
        await using var __ = db;

        var messenger = new WeakReferenceMessenger();
        var stockEngine = new StockEngine(db, messenger);
        var crud = new DocumentQueryAndCrudService(db, stockEngine);
        var workflow = new DocumentWorkflowService(db, stockEngine, messenger);
        var ledger = new FinancialLedgerService(db);

        var admin = await db.Users.FirstAsync();
        var customer = await db.Customers.FirstAsync();
        var supplier = await db.Suppliers.FirstAsync();
        var warehouse = await db.Warehouses.FirstAsync();
        var product = await db.Products.FirstAsync();

        // Physical Inventory Count adjusts stock delta atomically
        var currentStock = (await db.Stocks.FirstAsync(s => s.ProductId == product.Id && s.WarehouseId == warehouse.Id)).Quantity;
        var count = await crud.CreateInventoryCountAsync(warehouse.Id, admin.Id, [(product.Id, currentStock - 3)], "Sayım eksiği");
        await workflow.ConfirmInventoryCountAsync(count.Id, admin.Id);
        Assert.Equal(currentStock - 3, (await db.Stocks.FirstAsync(s => s.ProductId == product.Id && s.WarehouseId == warehouse.Id)).Quantity);

        // Customer collection & supplier payment + profit report
        var startBalance = customer.Balance;
        var remaining = await ledger.RecordCustomerCollectionAsync(customer.Id, 1000m, admin.Id, "Nakit tahsilat");
        Assert.Equal(startBalance - 1000m, remaining);
        await ledger.RecordSupplierPaymentAsync(supplier.Id, 5000m, admin.Id, "EFT ödeme");

        var custStatement = await ledger.GetCustomerStatementAsync(customer.Id);
        Assert.True(custStatement.ConfirmedSaleCount >= 1);

        var supStatement = await ledger.GetSupplierStatementAsync(supplier.Id);
        Assert.True(supStatement.ConfirmedPurchaseCount >= 1);

        var profit = await ledger.CalculatePeriodProfitReportAsync(DateTimeOffset.UtcNow.AddDays(-7), DateTimeOffset.UtcNow.AddDays(1));
        Assert.True(profit.ConfirmedSalesCount >= 2);
        Assert.True(profit.GrossProfit > 0m);
        Assert.True(profit.GrossMarginPercent > 0m);

        // Stock summary PDF report
        var pdfBytes = new PdfDocumentGenerator().GenerateStockSummaryReportPdf(
            "Depo Stok Durum Raporu",
            [(warehouse.Name, product.Code, "LASSA", "205/55R16 91H", currentStock - 3, product.MinimumStock)]);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfBytes, 0, 5));
    }
}
