using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Treadix.Backup;
using Treadix.Domain.Entities;
using Treadix.Domain.Enums;
using Treadix.Hardware.Barcodes;
using Treadix.Hardware.Printing;
using Treadix.Infrastructure.Database;
using Treadix.Infrastructure.Services;
using Treadix.Reporting.Pdf;
using Treadix.Reporting.Tabular;
using Xunit;
using ZXing;

namespace Treadix.Tests.Integration;

public sealed class EndToEndCoreTests
{
    private static async Task<(SqliteConnection Conn, TreadixDbContext Db)> CreateIsolatedDbAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        await conn.OpenAsync();
        var options = new DbContextOptionsBuilder<TreadixDbContext>()
            .UseSqlite(conn)
            .Options;

        var db = new TreadixDbContext(options);
        var bootstrapper = new DatabaseBootstrapper(db);
        await bootstrapper.InitializeAsync(seedDemoData: true);
        return (conn, db);
    }

    [Fact]
    public async Task StockEngine_And_DocumentWorkflows_MaintainAtomicStockIntegrity()
    {
        var (conn, db) = await CreateIsolatedDbAsync();
        await using var _ = conn;
        await using var __ = db;

        var messenger = new WeakReferenceMessenger();
        var stockEngine = new StockEngine(db, messenger);
        var workflow = new DocumentWorkflowService(db, stockEngine, messenger);

        var admin = await db.Users.FirstAsync();
        var product = await db.Products.FirstAsync();
        var warehouses = await db.Warehouses.OrderBy(w => w.Id).ToListAsync();
        var supplier = await db.Suppliers.FirstAsync();
        var customer = await db.Customers.FirstAsync();

        var initialW1 = (await db.Stocks.FirstAsync(s => s.ProductId == product.Id && s.WarehouseId == warehouses[0].Id)).Quantity;

        // 1. Purchase Order Confirm (+10)
        var po = new PurchaseOrder
        {
            SupplierId = supplier.Id,
            UserId = admin.Id,
            WarehouseId = warehouses[0].Id,
            Items = [new PurchaseOrderItem { ProductId = product.Id, Quantity = 10, UnitPrice = 2000m, DiscountRate = 5m, VatRate = 20 }]
        };
        db.PurchaseOrders.Add(po);
        await db.SaveChangesAsync();
        await workflow.ConfirmPurchaseOrderAsync(po.Id, admin.Id);

        var afterPo = (await db.Stocks.FirstAsync(s => s.ProductId == product.Id && s.WarehouseId == warehouses[0].Id)).Quantity;
        Assert.Equal(initialW1 + 10, afterPo);

        // 2. Sale Confirm (-4)
        var sale = new Sale
        {
            CustomerId = customer.Id,
            UserId = admin.Id,
            WarehouseId = warehouses[0].Id,
            Items = [new SaleItem { ProductId = product.Id, Quantity = 4, UnitPrice = 2850m, DiscountRate = 0m, VatRate = 20 }]
        };
        db.Sales.Add(sale);
        await db.SaveChangesAsync();
        await workflow.ConfirmSaleAsync(sale.Id, admin.Id);

        var afterSale = (await db.Stocks.FirstAsync(s => s.ProductId == product.Id && s.WarehouseId == warehouses[0].Id)).Quantity;
        Assert.Equal(afterPo - 4, afterSale);

        // 3. Dashboard reflects real confirmed sale revenue
        var dashboard = await new DashboardService(db).GetSummaryAsync();
        Assert.True(dashboard.TodaySalesTotal > 0m);
        Assert.Equal(7, dashboard.WeeklySalesTrend.Count);
        Assert.NotEmpty(dashboard.TopTireSizes);

        // 4. Sale Cancel restores +4
        await workflow.CancelSaleAsync(sale.Id, admin.Id);
        var afterCancel = (await db.Stocks.FirstAsync(s => s.ProductId == product.Id && s.WarehouseId == warehouses[0].Id)).Quantity;
        Assert.Equal(afterPo, afterCancel);

        // 5. Transfer between warehouses
        var transfer = new Transfer
        {
            SourceWarehouseId = warehouses[0].Id,
            DestinationWarehouseId = warehouses[1].Id,
            UserId = admin.Id,
            Items = [new TransferItem { ProductId = product.Id, Quantity = 5 }]
        };
        db.Transfers.Add(transfer);
        await db.SaveChangesAsync();
        await workflow.ConfirmTransferAsync(transfer.Id, admin.Id);

        var afterTransferW1 = (await db.Stocks.FirstAsync(s => s.ProductId == product.Id && s.WarehouseId == warehouses[0].Id)).Quantity;
        Assert.Equal(afterCancel - 5, afterTransferW1);

        // 6. Same-warehouse transfer must fail
        var invalidTransfer = new Transfer
        {
            SourceWarehouseId = warehouses[0].Id,
            DestinationWarehouseId = warehouses[0].Id,
            UserId = admin.Id,
            Items = [new TransferItem { ProductId = product.Id, Quantity = 1 }]
        };
        db.Transfers.Add(invalidTransfer);
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => workflow.ConfirmTransferAsync(invalidTransfer.Id, admin.Id));
    }

    [Fact]
    public void LabelDesignerEngine_GeneratesProtocols_And_BlocksPathTraversal()
    {
        var engine = new LabelDesignerEngine();
        var data = new LabelRenderData("LAS-2055516-ICE2", "LASSA", "205/55R16 91H", "8690000100001", "2.850,00 TL", "3825");

        Assert.Contains("^XA", engine.Render(PrinterProtocol.Zpl2, data));
        Assert.Contains("P1", engine.Render(PrinterProtocol.Epl, data));
        Assert.Contains("8690000100001", engine.Render(PrinterProtocol.EscPos, data));

        var root = Path.Combine(Path.GetTempPath(), "treadix-test-templates");
        Assert.Throws<ArgumentException>(() => engine.ResolveSafeTemplatePath(root, "../../evil"));
        Assert.Throws<ArgumentException>(() => engine.ResolveSafeTemplatePath(root, @"..\secret"));
    }

    [Fact]
    public void BarcodeHardwareService_GeneratesCode128AndQrMatrix()
    {
        var svc = new BarcodeHardwareService();
        var c128 = svc.GenerateMatrix("8690000100001", BarcodeFormat.CODE_128, 300, 80);
        var qr = svc.GenerateMatrix("TREADIX:LAS-2055516-ICE2", BarcodeFormat.QR_CODE, 200, 200);

        Assert.True(c128.Width >= 300);
        Assert.True(qr.Width >= 200);
        Assert.NotEmpty(svc.DiscoverDevices());
    }

    [Fact]
    public void PdfDocumentGenerator_CreatesValidPdfBinary()
    {
        var gen = new PdfDocumentGenerator();
        var bytes = gen.GenerateCommercialDocumentPdf(new DocumentPdfModel(
            Title: "Satış Faturası",
            DocumentNumber: "SAT-2026-0001",
            DocumentDate: DateTimeOffset.UtcNow,
            CounterpartyLabel: "Müşteri",
            CounterpartyName: "Akalın Otomotiv & Filo A.Ş.",
            WarehouseName: "Merkez Depo",
            StatusText: "Onaylandı",
            Note: "Test faturası — özel karakterler <script> & \"tırnak\"",
            Items: [new DocumentPdfItem("LAS-2055516-ICE2", "LASSA 205/55R16 91H ICEWAYS 2", 4, 2850m, 5m, 20)]));

        Assert.True(bytes.Length > 1000);
        Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(bytes, 0, 5));
    }

    [Fact]
    public async Task TabularService_ExportsAndImportsExcelAndUtf8BomCsv()
    {
        var svc = new TabularExportImportService();
        var tempDir = Path.Combine(Path.GetTempPath(), $"treadix-tabular-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            var xlsxPath = Path.Combine(tempDir, "products.xlsx");
            await svc.ExportToExcelAsync(
                xlsxPath,
                "Ürünler",
                ["Kod", "Marka", "Ebat", "Fiyat"],
                [["LAS-01", "LASSA", "205/55R16", 2850.50m]]);

            var rows = await svc.ReadExcelRowsAsync(xlsxPath);
            Assert.Single(rows);
            Assert.Equal("LASSA", rows[0]["Marka"]);

            var csvPath = Path.Combine(tempDir, "products.csv");
            await svc.ExportToCsvAsync(csvPath, [new { Kod = "LAS-01", Aciklama = "Kış Lastiği; Özel" }]);
            var rawBytes = await File.ReadAllBytesAsync(csvPath);
            Assert.Equal(0xEF, rawBytes[0]);
            Assert.Equal(0xBB, rawBytes[1]);
            Assert.Equal(0xBF, rawBytes[2]);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task BackupArchiveService_RoundTripsEncryptedArchive_And_RejectsWrongPassphrase()
    {
        var svc = new BackupArchiveService();
        var tempDir = Path.Combine(Path.GetTempPath(), $"treadix-bak-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            var path = Path.Combine(tempDir, "test.treadixbak");
            const string sql = "BEGIN;\nINSERT INTO brands (name) VALUES ('LASSA');\nCOMMIT;\n";

            var manifest = await svc.CreateArchiveAsync(sql, path, encryptionPassphrase: "BackupSecret#2026");
            Assert.True(manifest.Encrypted);

            var (okResult, restoredSql) = await svc.ExtractAndVerifyAsync(path, "BackupSecret#2026");
            Assert.True(okResult.Valid, okResult.Error);
            Assert.Equal(sql, restoredSql);

            var (badResult, _) = await svc.ExtractAndVerifyAsync(path, "WrongPass");
            Assert.False(badResult.Valid);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }
}
