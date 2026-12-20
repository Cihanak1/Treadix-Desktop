using System.Diagnostics;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Treadix.Application.Contracts;
using Treadix.Domain.Entities;
using Treadix.Infrastructure.Database;
using Treadix.Infrastructure.Services;
using Xunit;
using Xunit.Abstractions;

namespace Treadix.Tests.Performance;

public sealed class Synthetic10KBenchmarkTests
{
    private readonly ITestOutputHelper _output;

    public Synthetic10KBenchmarkTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public async Task SearchAndFilter_Over10000SyntheticProducts_MeetsLatencyTargets()
    {
        await using var conn = new SqliteConnection("DataSource=:memory:");
        await conn.OpenAsync();
        var options = new DbContextOptionsBuilder<TreadixDbContext>().UseSqlite(conn).Options;
        await using var db = new TreadixDbContext(options);
        await new DatabaseBootstrapper(db).InitializeAsync(seedDemoData: true);

        var brandIds = await db.Brands.Select(b => b.Id).ToListAsync();
        var patternIds = await db.Patterns.Select(p => p.Id).ToListAsync();
        var seasonIds = await db.Seasons.Select(s => s.Id).ToListAsync();
        var warehouseId = (await db.Warehouses.FirstAsync()).Id;

        var widths = new[] { 185, 195, 205, 215, 225, 235, 245 };
        var heights = new[] { 45, 50, 55, 60, 65, 70 };
        var radii = new[] { 15m, 16m, 17m, 18m, 19m };

        var swSeed = Stopwatch.StartNew();
        db.ChangeTracker.AutoDetectChangesEnabled = false;
        const int count = 10_000;
        var batch = new List<Product>(count);
        for (var i = 1; i <= count; i++)
        {
            var p = new Product
            {
                Code = $"SYN-{i:00000}",
                BrandId = brandIds[i % brandIds.Count],
                PatternId = patternIds[i % patternIds.Count],
                SeasonId = seasonIds[i % seasonIds.Count],
                Width = widths[i % widths.Length],
                Height = heights[i % heights.Length],
                Radius = radii[i % radii.Length],
                LoadIndex = 91,
                SpeedIndex = "V",
                Dot = "1226",
                DotWeek = 12,
                DotYear = 2026,
                PurchasePrice = 2000m + (i % 500),
                WholesalePrice = 2300m + (i % 500),
                SalePrice = 2700m + (i % 500),
                MinimumStock = 5,
                Active = true
            };
            p.Barcodes.Add(new ProductBarcode { Barcode = $"8695000{i:000000}" });
            p.Stocks.Add(new Stock { WarehouseId = warehouseId, Quantity = i % 25 });
            batch.Add(p);
        }

        db.Products.AddRange(batch);
        await db.SaveChangesAsync();
        db.ChangeTracker.AutoDetectChangesEnabled = true;
        swSeed.Stop();

        var svc = new ProductCatalogService(db, new StockEngine(db, new WeakReferenceMessenger()), new WeakReferenceMessenger());

        // 1. Paged grid load (page 1, 50 items out of 10,006)
        var swPage = Stopwatch.StartNew();
        var page1 = await svc.SearchAsync(new ProductFilterQuery(Page: 1, PageSize: 50));
        swPage.Stop();

        // 2. Tire size search ("205/55R16")
        var swSize = Stopwatch.StartNew();
        var sizeRes = await svc.SearchAsync(new ProductFilterQuery(SearchText: "205/55R16", Page: 1, PageSize: 50));
        swSize.Stop();

        // 3. Exact barcode lookup
        var swBarcode = Stopwatch.StartNew();
        var bcRes = await svc.SearchAsync(new ProductFilterQuery(SearchText: "8695000007777", Page: 1, PageSize: 10));
        swBarcode.Stop();

        _output.WriteLine($"[10K BENCHMARK] Seed 10,000 products+barcodes+stocks: {swSeed.ElapsedMilliseconds} ms");
        _output.WriteLine($"[10K BENCHMARK] Paged Grid Load (50 of {page1.TotalCount}): {swPage.ElapsedMilliseconds} ms");
        _output.WriteLine($"[10K BENCHMARK] Tire Size Search '205/55R16' ({sizeRes.TotalCount} matches): {swSize.ElapsedMilliseconds} ms");
        _output.WriteLine($"[10K BENCHMARK] Barcode Lookup '8695000007777' ({bcRes.TotalCount} match): {swBarcode.ElapsedMilliseconds} ms");

        Assert.True(page1.TotalCount >= 10_000);
        Assert.Equal(50, page1.Items.Count);
        Assert.True(sizeRes.TotalCount > 0);
        Assert.Single(bcRes.Items);
        Assert.Equal("SYN-07777", bcRes.Items[0].Code);

        // Generous upper bounds for CI / mid-spec machines
        Assert.True(swPage.ElapsedMilliseconds < 2000, $"Paged grid load too slow: {swPage.ElapsedMilliseconds} ms");
        Assert.True(swSize.ElapsedMilliseconds < 2000, $"Size search too slow: {swSize.ElapsedMilliseconds} ms");
        Assert.True(swBarcode.ElapsedMilliseconds < 2000, $"Barcode lookup too slow: {swBarcode.ElapsedMilliseconds} ms");
    }
}
