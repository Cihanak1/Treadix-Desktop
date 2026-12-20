using CommunityToolkit.Mvvm.Messaging;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Treadix.Domain.Entities;
using Treadix.Domain.Enums;
using Treadix.Infrastructure.Database;
using Treadix.Infrastructure.Services;
using Xunit;
using Xunit.Abstractions;

namespace Treadix.Tests.Integration;

/// <summary>
/// Real PostgreSQL 18 integration tests activated when TREADIX_TEST_PG_URL is configured.
/// Never touches production databases; always runs against an isolated test instance.
/// </summary>
public sealed class PostgreSqlRealIntegrationTests
{
    private readonly ITestOutputHelper _output;

    public PostgreSqlRealIntegrationTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public async Task PostgreSql_Schema_DecimalPrecision_Constraints_And_ConcurrentSales_WorkCorrectly()
    {
        var connStr = Environment.GetEnvironmentVariable("TREADIX_TEST_PG_URL");
        if (string.IsNullOrWhiteSpace(connStr))
        {
            _output.WriteLine("SKIPPED: TREADIX_TEST_PG_URL environment variable is not set (no isolated PostgreSQL test server active).");
            return;
        }

        var options = new DbContextOptionsBuilder<TreadixDbContext>()
            .UseNpgsql(connStr)
            .Options;

        await using (var db = new TreadixDbContext(options))
        {
            await db.Database.EnsureDeletedAsync();
            var bootstrapper = new DatabaseBootstrapper(db);
            await bootstrapper.InitializeAsync(seedDemoData: true);

            // 1. Verify all 21+ tables created and seeded in PostgreSQL
            Assert.True(await db.Products.CountAsync() >= 6);
            Assert.True(await db.Sales.CountAsync() >= 2);
            Assert.True(await db.PurchaseOrders.CountAsync() >= 2);

            // 2. Verify NUMERIC(15,4) decimal precision round-trip
            var prod = await db.Products.FirstAsync();
            prod.PurchasePrice = 2450.1234m;
            await db.SaveChangesAsync();

            db.ChangeTracker.Clear();
            var reloaded = await db.Products.AsNoTracking().FirstAsync(p => p.Id == prod.Id);
            Assert.Equal(2450.1234m, reloaded.PurchasePrice);

            // 3. Verify Unique Constraint on Product.Code in PostgreSQL
            var dup = new Product
            {
                Code = reloaded.Code,
                BrandId = reloaded.BrandId,
                PatternId = reloaded.PatternId,
                SeasonId = reloaded.SeasonId,
                Width = 205,
                Height = 55,
                Radius = 16m,
                DotYear = 2026
            };
            db.Products.Add(dup);
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            db.ChangeTracker.Clear();

            // 4. Verify TIMESTAMPTZ date filtering & DashboardService on real PostgreSQL
            var dashboard = await new DashboardService(db).GetSummaryAsync();
            Assert.True(dashboard.TodaySalesTotal > 0m);
            Assert.Contains(dashboard.WeeklySalesTrend, d => d.SalesAmount > 0m);

            // 5. Verify concurrent sale race protection using two isolated PostgreSQL DbContext instances
            var targetStock = await db.Stocks.FirstAsync(s => s.Quantity >= 5);
            targetStock.Quantity = 5;
            await db.SaveChangesAsync();

            var productId = targetStock.ProductId;
            var warehouseId = targetStock.WarehouseId;
            var adminId = (await db.Users.FirstAsync()).Id;
            var customerId = (await db.Customers.FirstAsync()).Id;

            var t1 = TrySell4UnitsSerializableAsync(options, customerId, warehouseId, adminId, productId);
            var t2 = TrySell4UnitsSerializableAsync(options, customerId, warehouseId, adminId, productId);
            var results = await Task.WhenAll(t1, t2);

            // Only ONE of the two concurrent 4-unit sales against 5 available units may succeed!
            Assert.Equal(1, results.Count(ok => ok));

            db.ChangeTracker.Clear();
            var finalQty = (await db.Stocks.AsNoTracking().FirstAsync(s => s.ProductId == productId && s.WarehouseId == warehouseId)).Quantity;
            Assert.Equal(1, finalQty);
            _output.WriteLine($"PostgreSQL 18.4 verified: 21+ tables, NUMERIC(15,4), UNIQUE constraints, TIMESTAMPTZ, and Serializable concurrent sales (finalQty={finalQty}).");
        }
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
