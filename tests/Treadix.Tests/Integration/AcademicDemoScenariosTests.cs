using System.Text;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Treadix.Backup;
using Treadix.Domain.Entities;
using Treadix.Domain.Enums;
using Treadix.Domain.Finance;
using Treadix.Domain.Parsing;
using Treadix.Hardware.Printing;
using Treadix.Infrastructure.Database;
using Treadix.Infrastructure.Services;
using Treadix.Reporting.Pdf;
using Treadix.Reporting.Tabular;
using Xunit;

namespace Treadix.Tests.Integration;

/// <summary>
/// End-to-end verification of all 6 academic defense demonstration scenarios documented in docs/ACADEMIC_DEMO_SCENARIOS.md.
/// </summary>
public sealed class AcademicDemoScenariosTests
{
    [Fact]
    public async Task AllSixAcademicDemoScenarios_ExecuteConsistentlyEndToEnd()
    {
        await using var conn = new SqliteConnection("DataSource=:memory:");
        await conn.OpenAsync();
        var options = new DbContextOptionsBuilder<TreadixDbContext>().UseSqlite(conn).Options;
        await using var db = new TreadixDbContext(options);
        await new DatabaseBootstrapper(db).InitializeAsync(seedDemoData: true);

        var messenger = new WeakReferenceMessenger();
        var stockEngine = new StockEngine(db, messenger);
        var catalog = new ProductCatalogService(db, stockEngine, messenger);
        var crud = new DocumentQueryAndCrudService(db, stockEngine);
        var workflow = new DocumentWorkflowService(db, stockEngine, messenger);
        var ledger = new FinancialLedgerService(db);
        var dashboardSvc = new DashboardService(db);

        var admin = await db.Users.FirstAsync(u => u.Username == "admin");
        var warehouses = await db.Warehouses.OrderBy(w => w.Id).ToListAsync();
        var customer = await db.Customers.OrderBy(c => c.Id).FirstAsync();
        var brand = await db.Brands.FirstAsync();
        var pattern = await db.Patterns.FirstAsync();
        var season = await db.Seasons.FirstAsync();

        // Scenario 1: Dashboard & Critical Stock
        var dash1 = await dashboardSvc.GetSummaryAsync();
        Assert.Equal(6, dash1.TotalProducts);
        Assert.Equal(184, dash1.TotalStockUnits);
        Assert.True(dash1.CriticalStockCount >= 2);
        Assert.True(dash1.TodaySalesTotal > 0m);

        // Scenario 2: Smart Tire Size + DOT Parsing & Product Creation
        var parsedSize = TireSizeParser.Parse("205/55R16 91V");
        var parsedDot = DotCodeParser.Parse("1226");
        Assert.True(parsedSize.Ok && parsedDot.Ok);
        var newProd = await catalog.SaveProductAsync(
            new Product
            {
                Code = "DEMO-2055516-V",
                BrandId = brand.Id,
                PatternId = pattern.Id,
                SeasonId = season.Id,
                Width = parsedSize.Width,
                Height = parsedSize.Height,
                Radius = parsedSize.Radius,
                LoadIndex = parsedSize.LoadIndex,
                SpeedIndex = parsedSize.SpeedIndex,
                Dot = "1226",
                PurchasePrice = 2200m,
                WholesalePrice = 2550m,
                SalePrice = 2950m,
                VatRate = 20,
                MinimumStock = 5
            },
            barcodes: ["8690000999999"],
            initialWarehouseId: warehouses[0].Id,
            initialStockQuantity: 20,
            actorUserId: admin.Id);

        // Scenario 3: Sale Confirm updates BOTH stock and customer balance atomically
        var balBeforeSale = customer.Balance;
        var sale = await crud.CreateSaleAsync(customer.Id, warehouses[0].Id, admin.Id,
            [new DocumentLineInput(newProd.Id, 4, 2950m, 0m, 20)], "Sunum Satışı");
        await workflow.ConfirmSaleAsync(sale.Id, admin.Id);

        var expectedSaleTotal = FinancialCalculator.CalculateLine(4, 2950m, 0m, 20).TotalAmount;
        var stockAfterSale = (await db.Stocks.AsNoTracking().FirstAsync(s => s.ProductId == newProd.Id && s.WarehouseId == warehouses[0].Id)).Quantity;
        var custAfterSale = await db.Customers.AsNoTracking().FirstAsync(c => c.Id == customer.Id);
        Assert.Equal(16, stockAfterSale);
        Assert.Equal(balBeforeSale + expectedSaleTotal, custAfterSale.Balance);

        // Scenario 4: Warehouse Transfer & Cancel Reversal
        var tr = await crud.CreateTransferAsync(warehouses[0].Id, warehouses[1].Id, admin.Id, [(newProd.Id, 6)], "Sunum Sevkiyatı");
        await workflow.ConfirmTransferAsync(tr.Id, admin.Id);
        Assert.Equal(10, (await db.Stocks.AsNoTracking().FirstAsync(s => s.ProductId == newProd.Id && s.WarehouseId == warehouses[0].Id)).Quantity);
        await crud.CancelTransferAsync(tr.Id, admin.Id);
        Assert.Equal(16, (await db.Stocks.AsNoTracking().FirstAsync(s => s.ProductId == newProd.Id && s.WarehouseId == warehouses[0].Id)).Quantity);

        // Scenario 5: Customer Collection, Profit Report & PDF
        var balAfterCollection = await ledger.RecordCustomerCollectionAsync(customer.Id, expectedSaleTotal, admin.Id, "Sunum Tahsilatı");
        Assert.Equal(balBeforeSale, balAfterCollection);

        var profit = await ledger.CalculatePeriodProfitReportAsync(DateTimeOffset.UtcNow.AddDays(-7), DateTimeOffset.UtcNow.AddDays(1));
        Assert.True(profit.GrossProfit > 0m);

        var pdf = new PdfDocumentGenerator().GenerateCommercialDocumentPdf(new DocumentPdfModel(
            "Satış Faturası", $"SAT-{sale.Id}", DateTimeOffset.UtcNow, "Müşteri", customer.Name, warehouses[0].Name, "Onaylandı", "Sunum",
            [new DocumentPdfItem(newProd.Code, "205/55R16 91V", 4, 2950m, 0m, 20)]));
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdf, 0, 5));

        // Scenario 6: ZPL II Thermal Label & Encrypted Backup Round-Trip
        var zpl = new LabelDesignerEngine().Render(PrinterProtocol.Zpl2, new LabelRenderData(newProd.Code, brand.Name, "205/55R16 91V", "8690000999999", "2.950,00 TL", "1226"));
        Assert.Contains("^XA", zpl);

        var bakPath = Path.Combine(Path.GetTempPath(), $"demo_scenario_{Guid.NewGuid():N}.treadixbak");
        try
        {
            var bakSvc = new BackupArchiveService();
            await bakSvc.CreateArchiveAsync("-- Demo Snapshot\nSELECT 1;", bakPath, "DemoPass#2026");
            var (ver, _) = await bakSvc.ExtractAndVerifyAsync(bakPath, "DemoPass#2026");
            Assert.True(ver.Valid);
        }
        finally
        {
            if (File.Exists(bakPath)) File.Delete(bakPath);
        }
    }
}
