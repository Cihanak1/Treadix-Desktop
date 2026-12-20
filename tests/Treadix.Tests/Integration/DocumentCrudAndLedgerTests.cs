using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Treadix.Domain.Entities;
using Treadix.Domain.Enums;
using Treadix.Infrastructure.Database;
using Treadix.Infrastructure.Services;
using Treadix.Reporting.Import;
using Treadix.Reporting.Tabular;
using Xunit;

namespace Treadix.Tests.Integration;

public sealed class DocumentCrudAndLedgerTests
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
    public async Task SaleCrud_CreateUpdateDeletePending_And_BlockConfirmedModification()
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

        // Create pending sale
        var sale = await crud.CreateSaleAsync(
            customer.Id, warehouse.Id, admin.Id,
            [new DocumentLineInput(product.Id, 2, 2850m, 5m, 20)],
            "İlk taslak");

        // Update pending sale
        await crud.UpdatePendingSaleAsync(
            sale.Id, customer.Id, warehouse.Id,
            [new DocumentLineInput(product.Id, 3, 2900m, 10m, 20)],
            "Güncellenmiş taslak");

        var filtered = await crud.FilterSalesAsync(new DocumentFilterRequest(DocumentId: sale.Id, Status: DocumentStatus.Pending));
        Assert.Single(filtered.Items);
        Assert.Equal("Güncellenmiş taslak", filtered.Items[0].Note);

        // Confirm sale -> subsequent update or delete must be blocked
        await workflow.ConfirmSaleAsync(sale.Id, admin.Id);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            crud.UpdatePendingSaleAsync(sale.Id, customer.Id, warehouse.Id, [new DocumentLineInput(product.Id, 1, 2900m)]));
        await Assert.ThrowsAsync<InvalidOperationException>(() => crud.DeletePendingSaleAsync(sale.Id));

        // Create another pending sale and delete it cleanly
        var draft2 = await crud.CreateSaleAsync(customer.Id, warehouse.Id, admin.Id, [new DocumentLineInput(product.Id, 1, 2850m)]);
        await crud.DeletePendingSaleAsync(draft2.Id);
        Assert.Null(await db.Sales.FindAsync(draft2.Id));
    }

    [Fact]
    public async Task PurchaseAndTransferCancellation_ReversesStockAtomically()
    {
        var (conn, db) = await CreateDbAsync();
        await using var _ = conn;
        await using var __ = db;

        var messenger = new WeakReferenceMessenger();
        var stockEngine = new StockEngine(db, messenger);
        var crud = new DocumentQueryAndCrudService(db, stockEngine);
        var workflow = new DocumentWorkflowService(db, stockEngine, messenger);

        var admin = await db.Users.FirstAsync();
        var supplier = await db.Suppliers.FirstAsync();
        var warehouses = await db.Warehouses.OrderBy(w => w.Id).ToListAsync();
        var product = await db.Products.FirstAsync();

        var beforeW1 = (await db.Stocks.FirstAsync(s => s.ProductId == product.Id && s.WarehouseId == warehouses[0].Id)).Quantity;

        // Purchase Confirm (+12) then Cancel (-12)
        var po = await crud.CreatePurchaseOrderAsync(supplier.Id, warehouses[0].Id, admin.Id, [new DocumentLineInput(product.Id, 12, 2100m)]);
        await workflow.ConfirmPurchaseOrderAsync(po.Id, admin.Id);
        Assert.Equal(beforeW1 + 12, (await db.Stocks.FirstAsync(s => s.ProductId == product.Id && s.WarehouseId == warehouses[0].Id)).Quantity);

        await crud.CancelPurchaseOrderAsync(po.Id, admin.Id);
        Assert.Equal(beforeW1, (await db.Stocks.FirstAsync(s => s.ProductId == product.Id && s.WarehouseId == warehouses[0].Id)).Quantity);

        // Transfer Confirm (W1 -6, W2 +6) then Cancel (W1 +6, W2 -6)
        var beforeW2 = (await db.Stocks.FirstOrDefaultAsync(s => s.ProductId == product.Id && s.WarehouseId == warehouses[1].Id))?.Quantity ?? 0;
        var tr = new Transfer
        {
            SourceWarehouseId = warehouses[0].Id,
            DestinationWarehouseId = warehouses[1].Id,
            UserId = admin.Id,
            Items = [new TransferItem { ProductId = product.Id, Quantity = 6 }]
        };
        db.Transfers.Add(tr);
        await db.SaveChangesAsync();

        await workflow.ConfirmTransferAsync(tr.Id, admin.Id);
        await crud.CancelTransferAsync(tr.Id, admin.Id);

        Assert.Equal(beforeW1, (await db.Stocks.FirstAsync(s => s.ProductId == product.Id && s.WarehouseId == warehouses[0].Id)).Quantity);
        Assert.Equal(beforeW2, (await db.Stocks.FirstAsync(s => s.ProductId == product.Id && s.WarehouseId == warehouses[1].Id)).Quantity);
    }

    [Fact]
    public async Task InsufficientStock_RollsBackEntireMultiLineSaleTransaction()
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
        var products = await db.Products.OrderBy(p => p.Id).Take(2).ToListAsync();

        var p1Before = (await db.Stocks.FirstAsync(s => s.ProductId == products[0].Id && s.WarehouseId == warehouse.Id)).Quantity;

        // Line 1 is valid (qty 2), Line 2 exceeds available stock (qty 9999) -> ENTIRE transaction must roll back
        var sale = await crud.CreateSaleAsync(
            customer.Id, warehouse.Id, admin.Id,
            [
                new DocumentLineInput(products[0].Id, 2, 2850m),
                new DocumentLineInput(products[1].Id, 9999, 3350m)
            ]);

        await Assert.ThrowsAsync<InvalidOperationException>(() => workflow.ConfirmSaleAsync(sale.Id, admin.Id, allowNegative: false));

        // Verify Line 1 was NOT deducted (transaction rolled back cleanly)
        db.ChangeTracker.Clear();
        var p1After = (await db.Stocks.FirstAsync(s => s.ProductId == products[0].Id && s.WarehouseId == warehouse.Id)).Quantity;
        var saleAfter = await db.Sales.FirstAsync(s => s.Id == sale.Id);
        Assert.Equal(p1Before, p1After);
        Assert.Equal(DocumentStatus.Pending, saleAfter.Status);
    }

    [Fact]
    public async Task StockMovementReport_And_CustomerBalanceLedger_WorkAccurately()
    {
        var (conn, db) = await CreateDbAsync();
        await using var _ = conn;
        await using var __ = db;

        var reportSvc = new StockMovementReportService(db);
        var admin = await db.Users.FirstAsync();
        var customer = await db.Customers.FirstAsync();

        var report = await reportSvc.QueryMovementsAsync(new StockMovementReportFilter(MovementType: StockMovementType.Purchase));
        Assert.True(report.PageData.TotalCount > 0);
        Assert.True(report.TotalInQuantity > 0);
        Assert.Equal(0, report.TotalOutQuantity);

        var startBal = customer.Balance;
        var afterDebit = await reportSvc.AdjustCustomerBalanceAsync(customer.Id, 5250.75m, admin.Id, "Satış faturası borçlandırma");
        Assert.Equal(startBal + 5250.75m, afterDebit);

        var afterPayment = await reportSvc.AdjustCustomerBalanceAsync(customer.Id, -5250.75m, admin.Id, "Havale tahsilatı");
        Assert.Equal(startBal, afterPayment);
    }

    [Fact]
    public async Task BulkImport_HandlesInvalidRowsGracefullyWithoutCrashingValidRows()
    {
        var (conn, db) = await CreateDbAsync();
        await using var _ = conn;
        await using var __ = db;

        var importer = new ProductBulkImportService(db, new StockEngine(db, new WeakReferenceMessenger()), new TabularExportImportService());
        var admin = await db.Users.FirstAsync();

        var mixedRows = new List<Dictionary<string, string>>
        {
            new() { ["Marka"] = "NOKIAN", ["Ebat"] = "205/55R16 91H", ["Alış"] = "2200", ["Satış"] = "2750", ["Miktar"] = "8" },
            new() { ["Marka"] = "", ["Ebat"] = "205/55R16", ["Alış"] = "1000", ["Satış"] = "1200" }, // Missing brand
            new() { ["Marka"] = "NOKIAN", ["Ebat"] = "INVALID-SIZE", ["Alış"] = "1000", ["Satış"] = "1200" } // Invalid tire size
        };

        var report = await importer.ProcessRowsAsync(mixedRows, admin.Id);
        Assert.Equal(3, report.TotalRows);
        Assert.Equal(1, report.CreatedProducts);
        Assert.Equal(2, report.SkippedRows);
        Assert.Equal(2, report.Errors.Count);
    }

    [Fact]
    public async Task AcademicDemoSeed_PopulatesMeaningfulDashboardTrendAndDocuments()
    {
        var (conn, db) = await CreateDbAsync();
        await using var _ = conn;
        await using var __ = db;

        var summary = await new DashboardService(db).GetSummaryAsync();
        Assert.True(summary.TodaySalesTotal > 0m);
        Assert.Contains(summary.WeeklySalesTrend, d => d.SalesAmount > 0m);
        Assert.Contains(summary.WeeklySalesTrend, d => d.PurchaseAmount > 0m);
        Assert.NotEmpty(summary.TopTireSizes);
        Assert.True(await db.PurchaseOrders.CountAsync() >= 2);
        Assert.True(await db.Sales.CountAsync() >= 2);
        Assert.True(await db.Transfers.CountAsync() >= 1);
        Assert.True(await db.InventoryCounts.CountAsync() >= 1);
    }
}
