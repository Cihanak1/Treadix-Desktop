using CommunityToolkit.Mvvm.Messaging;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Treadix.Backup;
using Treadix.Domain.Entities;
using Treadix.Domain.Enums;
using Treadix.Infrastructure.Database;
using Treadix.Infrastructure.Services;
using Xunit;
using Xunit.Abstractions;

namespace Treadix.Tests.Integration;

public sealed class PostgreSqlFactAttribute : FactAttribute
{
    public PostgreSqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TREADIX_TEST_PG_URL")))
        {
            Skip = "TREADIX_TEST_PG_URL ortam değişkeni tanımlı değil (izole PostgreSQL test sunucusu aktif değil).";
        }
    }
}

/// <summary>
/// Real PostgreSQL 16 integration suite.
/// Never reports false PASS when PostgreSQL is unavailable; explicitly marks tests as Skipped via PostgreSqlFact.
/// </summary>
[Trait("Category", "PostgreSQL")]
[Collection("PostgreSqlSequential")]
public sealed class PostgreSqlRealIntegrationTests
{
    private readonly ITestOutputHelper _output;

    public PostgreSqlRealIntegrationTests(ITestOutputHelper output)
    {
        _output = output;
    }

    private static DbContextOptions<TreadixDbContext> GetPgOptions()
    {
        var connStr = Environment.GetEnvironmentVariable("TREADIX_TEST_PG_URL")
            ?? throw new InvalidOperationException("TREADIX_TEST_PG_URL missing.");
        return new DbContextOptionsBuilder<TreadixDbContext>().UseNpgsql(connStr).Options;
    }

    private static async Task<TreadixDbContext> ResetAndSeedPgAsync()
    {
        var db = new TreadixDbContext(GetPgOptions());
        await db.Database.EnsureDeletedAsync();
        await new DatabaseBootstrapper(db).InitializeAsync(seedDemoData: true);
        return db;
    }

    [PostgreSqlFact]
    public async Task PostgreSql_CreatesAllExpectedTables_And_SeedsAcademicDemoData()
    {
        await using var db = await ResetAndSeedPgAsync();

        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open) await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = 'public' AND table_type = 'BASE TABLE';",
            conn);
        var tableCount = Convert.ToInt32(await cmd.ExecuteScalarAsync());

        _output.WriteLine($"PostgreSQL public base tables verified: {tableCount}");
        Assert.True(tableCount >= 21, $"Expected >= 21 tables, found {tableCount}");
        Assert.True(await db.Products.CountAsync() >= 6);
        Assert.True(await db.Sales.CountAsync() >= 2);
        Assert.True(await db.PurchaseOrders.CountAsync() >= 2);
    }

    [PostgreSqlFact]
    public async Task PostgreSql_EnforcesUniqueAndForeignKeyRestrictConstraints()
    {
        await using var db = await ResetAndSeedPgAsync();
        var existing = await db.Products.AsNoTracking().FirstAsync();

        // 1. Unique constraint on products.code
        db.Products.Add(new Product
        {
            Code = existing.Code,
            BrandId = existing.BrandId,
            PatternId = existing.PatternId,
            SeasonId = existing.SeasonId,
            Width = 205,
            Height = 55,
            Radius = 16m,
            DotYear = 2026
        });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();

        // 2. Foreign key ON DELETE RESTRICT on brands referenced by products
        var usedBrand = await db.Brands.FirstAsync(b => b.Id == existing.BrandId);
        db.Brands.Remove(usedBrand);
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [PostgreSqlFact]
    public async Task PostgreSql_PreservesDecimalPrecision_And_TimestamptzFiltering()
    {
        await using var db = await ResetAndSeedPgAsync();
        var prod = await db.Products.FirstAsync();
        prod.PurchasePrice = 2450.1234m;
        prod.SalePrice = 3199.9876m;
        await db.SaveChangesAsync();

        db.ChangeTracker.Clear();
        var reloaded = await db.Products.AsNoTracking().FirstAsync(p => p.Id == prod.Id);
        Assert.Equal(2450.1234m, reloaded.PurchasePrice);
        Assert.Equal(3199.9876m, reloaded.SalePrice);

        var dashboard = await new DashboardService(db).GetSummaryAsync();
        Assert.True(dashboard.TodaySalesTotal > 0m);
        Assert.Contains(dashboard.WeeklySalesTrend, d => d.SalesAmount > 0m);
        Assert.Contains(dashboard.WeeklySalesTrend, d => d.PurchaseAmount > 0m);
    }

    [PostgreSqlFact]
    public async Task PostgreSql_RollsBackMultiLineSaleTransaction_OnInsufficientStock()
    {
        await using var db = await ResetAndSeedPgAsync();
        var messenger = new WeakReferenceMessenger();
        var stockEngine = new StockEngine(db, messenger);
        var crud = new DocumentQueryAndCrudService(db, stockEngine);
        var workflow = new DocumentWorkflowService(db, stockEngine, messenger);

        var admin = await db.Users.FirstAsync();
        var customer = await db.Customers.FirstAsync();
        var warehouse = await db.Warehouses.FirstAsync();
        var products = await db.Products.OrderBy(p => p.Id).Take(2).ToListAsync();

        var qtyBefore = (await db.Stocks.FirstAsync(s => s.ProductId == products[0].Id && s.WarehouseId == warehouse.Id)).Quantity;
        var balBefore = customer.Balance;

        var sale = await crud.CreateSaleAsync(customer.Id, warehouse.Id, admin.Id,
            [new DocumentLineInput(products[0].Id, 2, 2850m), new DocumentLineInput(products[1].Id, 99999, 3350m)]);

        await Assert.ThrowsAsync<InvalidOperationException>(() => workflow.ConfirmSaleAsync(sale.Id, admin.Id, allowNegative: false));

        db.ChangeTracker.Clear();
        var qtyAfter = (await db.Stocks.AsNoTracking().FirstAsync(s => s.ProductId == products[0].Id && s.WarehouseId == warehouse.Id)).Quantity;
        var custAfter = await db.Customers.AsNoTracking().FirstAsync(c => c.Id == customer.Id);
        Assert.Equal(qtyBefore, qtyAfter);
        Assert.Equal(balBefore, custAfter.Balance);
    }

    [PostgreSqlFact]
    public async Task PostgreSql_PreventsNegativeStock_UnderConcurrentSerializableSales()
    {
        await using var db = await ResetAndSeedPgAsync();
        var targetStock = await db.Stocks.FirstAsync(s => s.Quantity >= 5);
        targetStock.Quantity = 5;
        await db.SaveChangesAsync();

        var options = GetPgOptions();
        var productId = targetStock.ProductId;
        var warehouseId = targetStock.WarehouseId;
        var adminId = (await db.Users.FirstAsync()).Id;
        var customerId = (await db.Customers.FirstAsync()).Id;

        var results = await Task.WhenAll(
            TrySell4UnitsSerializableAsync(options, customerId, warehouseId, adminId, productId),
            TrySell4UnitsSerializableAsync(options, customerId, warehouseId, adminId, productId));

        Assert.Equal(1, results.Count(ok => ok));

        db.ChangeTracker.Clear();
        var finalQty = (await db.Stocks.AsNoTracking().FirstAsync(s => s.ProductId == productId && s.WarehouseId == warehouseId)).Quantity;
        Assert.Equal(1, finalQty);
    }

    [PostgreSqlFact]
    public async Task PostgreSql_RoundTripsEncryptedBackupArchive_WithDatabaseSnapshot()
    {
        await using var db = await ResetAndSeedPgAsync();
        var productCount = await db.Products.CountAsync();
        var snapshot = $"-- PostgreSQL 16 Treadix Test Snapshot\n-- Products: {productCount}\nSELECT {productCount};\n";

        var svc = new BackupArchiveService();
        var path = Path.Combine(Path.GetTempPath(), $"pg_bak_{Guid.NewGuid():N}.treadixbak");
        try
        {
            var manifest = await svc.CreateArchiveAsync(snapshot, path, "PgTestSecret#2026", "postgresql-16");
            Assert.Equal("postgresql-16", manifest.DatabaseEngine);

            var (verification, sql) = await svc.ExtractAndVerifyAsync(path, "PgTestSecret#2026");
            Assert.True(verification.Valid, verification.Error);
            Assert.Equal(snapshot, sql);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [PostgreSqlFact]
    public async Task PostgreSql_HandlesUnreachableServerGracefully()
    {
        var badOptions = new DbContextOptionsBuilder<TreadixDbContext>()
            .UseNpgsql("Host=127.0.0.1;Port=5499;Database=nonexistent;Username=postgres;Timeout=2")
            .Options;

        await using var badDb = new TreadixDbContext(badOptions);
        var canConnect = await badDb.Database.CanConnectAsync();
        Assert.False(canConnect);
    }

    private static async Task<bool> TrySell4UnitsSerializableAsync(
        DbContextOptions<TreadixDbContext> options,
        long customerId,
        long warehouseId,
        long adminId,
        long productId)
    {
        try
        {
            await using var db = new TreadixDbContext(options);
            await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

            var stock = await db.Stocks.FirstAsync(s => s.ProductId == productId && s.WarehouseId == warehouseId);
            if (stock.Quantity < 4) return false;

            stock.Quantity -= 4;
            stock.UpdatedAt = DateTimeOffset.UtcNow;

            db.Sales.Add(new Sale
            {
                CustomerId = customerId,
                WarehouseId = warehouseId,
                UserId = adminId,
                Status = DocumentStatus.Confirmed,
                Note = "Concurrent PG test",
                Items = [new SaleItem { ProductId = productId, Quantity = 4, UnitPrice = 2500m, VatRate = 20 }]
            });

            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return true;
        }
        catch (Exception ex) when (ex is DbUpdateException or PostgresException or InvalidOperationException)
        {
            return false;
        }
    }
}
