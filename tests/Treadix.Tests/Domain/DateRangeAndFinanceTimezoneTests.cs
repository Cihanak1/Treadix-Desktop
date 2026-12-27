using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Treadix.Domain.Entities;
using Treadix.Domain.Enums;
using Treadix.Domain.Time;
using Treadix.Infrastructure.Database;
using Treadix.Infrastructure.Services;
using Xunit;

namespace Treadix.Tests.Domain;

/// <summary>
/// R13 Tarih ve Saat Dilimi regresyon testleri:
/// - DateTimeKind.Local / Utc / Unspecified girdilerinin UTC+3 ve UTC saat dilimlerinde hatasız dönüşümü
/// - Gün, ay ve yıl geçişlerinde eksik veya çift hesaplama olmaması
/// - FinancialLedgerService ve DashboardService tarih sınırı doğruluğu
/// </summary>
public sealed class DateRangeAndFinanceTimezoneTests
{
    private static readonly TimeZoneInfo UtcPlus3 = TimeZoneInfo.CreateCustomTimeZone(
        "Test_UTC_Plus_3",
        TimeSpan.FromHours(3),
        "(UTC+03:00) Test",
        "Test Standard Time");

    private static readonly TimeZoneInfo UtcMinus5 = TimeZoneInfo.CreateCustomTimeZone(
        "Test_UTC_Minus_5",
        TimeSpan.FromHours(-5),
        "(UTC-05:00) Test",
        "Test West Standard Time");

    [Fact]
    public void ToUtcRange_HandlesLocalUtcAndUnspecifiedDateTimes_WithoutUtcOffsetException()
    {
        var localStart = new DateTime(2026, 12, 1, 14, 30, 0, DateTimeKind.Local);
        var localEnd = new DateTime(2026, 12, 28, 9, 15, 0, DateTimeKind.Local);
        var utcStart = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        var unspecEnd = new DateTime(2026, 12, 28, 0, 0, 0, DateTimeKind.Unspecified);

        var rLocal = DateRangeHelper.ToUtcRange(localStart, localEnd, UtcPlus3);
        var rMixed = DateRangeHelper.ToUtcRange(utcStart, unspecEnd, UtcPlus3);
        var rUtc = DateRangeHelper.ToUtcRange(localStart, localEnd, TimeZoneInfo.Utc);
        var rWest = DateRangeHelper.ToUtcRange(localStart, localEnd, UtcMinus5);

        Assert.Equal(rLocal, rMixed);
        Assert.Equal(new DateTimeOffset(2026, 11, 30, 21, 0, 0, TimeSpan.Zero), rLocal.FromUtcInclusive);
        Assert.Equal(new DateTimeOffset(2026, 12, 28, 21, 0, 0, TimeSpan.Zero), rLocal.ToUtcExclusive);

        Assert.Equal(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero), rUtc.FromUtcInclusive);
        Assert.Equal(new DateTimeOffset(2026, 12, 29, 0, 0, 0, TimeSpan.Zero), rUtc.ToUtcExclusive);

        Assert.Equal(new DateTimeOffset(2026, 12, 1, 5, 0, 0, TimeSpan.Zero), rWest.FromUtcInclusive);
        Assert.Equal(new DateTimeOffset(2026, 12, 29, 5, 0, 0, TimeSpan.Zero), rWest.ToUtcExclusive);
    }

    [Fact]
    public void DayMonthAndYearBoundaries_AreContiguousHalfOpenIntervals_WithNoGapsOrOverlaps()
    {
        var day27 = DateRangeHelper.ToUtcRange(new DateOnly(2026, 12, 27), new DateOnly(2026, 12, 27), UtcPlus3);
        var day28 = DateRangeHelper.ToUtcRange(new DateOnly(2026, 12, 28), new DateOnly(2026, 12, 28), UtcPlus3);

        Assert.Equal(day27.ToUtcExclusive, day28.FromUtcInclusive);

        var lastMsOfDay27 = new DateTimeOffset(2026, 12, 27, 23, 59, 59, 999, TimeSpan.FromHours(3)).ToUniversalTime();
        var firstMsOfDay28 = new DateTimeOffset(2026, 12, 28, 0, 0, 0, 0, TimeSpan.FromHours(3)).ToUniversalTime();

        Assert.True(day27.Contains(lastMsOfDay27));
        Assert.False(day28.Contains(lastMsOfDay27));
        Assert.False(day27.Contains(firstMsOfDay28));
        Assert.True(day28.Contains(firstMsOfDay28));

        // Ay ve yıl geçişi: 1 Ocak 2027 00:30 (+03:00) = 31 Aralık 2026 21:30 UTC
        var jan1Local0030 = new DateTimeOffset(2027, 1, 1, 0, 30, 0, TimeSpan.FromHours(3)).ToUniversalTime();
        var dec2026 = DateRangeHelper.GetLocalMonthRange(new DateTimeOffset(2026, 12, 15, 12, 0, 0, TimeSpan.Zero), UtcPlus3);
        var jan2027 = DateRangeHelper.GetLocalMonthRange(jan1Local0030, UtcPlus3);
        var year2026 = DateRangeHelper.GetLocalYearRange(new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero), UtcPlus3);
        var year2027 = DateRangeHelper.GetLocalYearRange(jan1Local0030, UtcPlus3);

        Assert.Equal(dec2026.ToUtcExclusive, jan2027.FromUtcInclusive);
        Assert.Equal(year2026.ToUtcExclusive, year2027.FromUtcInclusive);
        Assert.False(dec2026.Contains(jan1Local0030));
        Assert.True(jan2027.Contains(jan1Local0030));
        Assert.False(year2026.Contains(jan1Local0030));
        Assert.True(year2027.Contains(jan1Local0030));
    }

    [Fact]
    public void ToUtcRange_InvalidRange_ThrowsTurkishArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            DateRangeHelper.ToUtcRange(new DateTime(2026, 12, 29), new DateTime(2026, 12, 28), UtcPlus3));
        Assert.Contains("Başlangıç tarihi", ex.Message);
    }

    [Fact]
    public async Task FinancialLedgerService_PeriodProfit_RespectsUtcPlus3AndUtcDayBoundaries_WithoutDoubleCounting()
    {
        await using var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var opts = new DbContextOptionsBuilder<TreadixDbContext>().UseSqlite(conn).Options;
        await using var db = new TreadixDbContext(opts);
        await new DatabaseBootstrapper(db).InitializeAsync(seedDemoData: false);

        var (userId, whId, productId) = await SeedMinimalCatalogAsync(db);

        // 4 satış: UTC+3'e göre 27 Ara 23:59:59, 28 Ara 00:00:00, 28 Ara 23:59:59, 29 Ara 00:00:00
        await AddConfirmedSaleAsync(db, userId, whId, productId, 1, 1000m, new DateTimeOffset(2026, 12, 27, 20, 59, 59, TimeSpan.Zero));
        await AddConfirmedSaleAsync(db, userId, whId, productId, 1, 2000m, new DateTimeOffset(2026, 12, 27, 21, 0, 0, TimeSpan.Zero));
        await AddConfirmedSaleAsync(db, userId, whId, productId, 1, 3000m, new DateTimeOffset(2026, 12, 28, 20, 59, 59, TimeSpan.Zero));
        await AddConfirmedSaleAsync(db, userId, whId, productId, 1, 4000m, new DateTimeOffset(2026, 12, 28, 21, 0, 0, TimeSpan.Zero));

        var ledger = new FinancialLedgerService(db);

        // UTC+3'te 27 Aralık = 1000, 28 Aralık = 2000 + 3000 = 5000, 29 Aralık = 4000
        var r27 = await ledger.CalculatePeriodProfitReportAsync(DateRangeHelper.ToUtcRange(new DateOnly(2026, 12, 27), new DateOnly(2026, 12, 27), UtcPlus3));
        var r28 = await ledger.CalculatePeriodProfitReportAsync(DateRangeHelper.ToUtcRange(new DateOnly(2026, 12, 28), new DateOnly(2026, 12, 28), UtcPlus3));
        var r29 = await ledger.CalculatePeriodProfitReportAsync(DateRangeHelper.ToUtcRange(new DateOnly(2026, 12, 29), new DateOnly(2026, 12, 29), UtcPlus3));
        var rAll = await ledger.CalculatePeriodProfitReportAsync(DateRangeHelper.ToUtcRange(new DateOnly(2026, 12, 27), new DateOnly(2026, 12, 29), UtcPlus3));

        Assert.Equal(1, r27.ConfirmedSalesCount);
        Assert.Equal(1000m, r27.NetRevenueExclVat);

        Assert.Equal(2, r28.ConfirmedSalesCount);
        Assert.Equal(5000m, r28.NetRevenueExclVat);

        Assert.Equal(1, r29.ConfirmedSalesCount);
        Assert.Equal(4000m, r29.NetRevenueExclVat);

        // 3 ardışık günün toplamı = genel aralık toplamı (eksik veya çift sayım yok)
        Assert.Equal(rAll.ConfirmedSalesCount, r27.ConfirmedSalesCount + r28.ConfirmedSalesCount + r29.ConfirmedSalesCount);
        Assert.Equal(rAll.NetRevenueExclVat, r27.NetRevenueExclVat + r28.NetRevenueExclVat + r29.NetRevenueExclVat);

        // UTC'de 28 Aralık = 28 Ara 20:59:59Z (3000) + 28 Ara 21:00:00Z (4000) = 7000
        var r28Utc = await ledger.CalculatePeriodProfitReportAsync(DateRangeHelper.ToUtcRange(new DateOnly(2026, 12, 28), new DateOnly(2026, 12, 28), TimeZoneInfo.Utc));
        Assert.Equal(2, r28Utc.ConfirmedSalesCount);
        Assert.Equal(7000m, r28Utc.NetRevenueExclVat);
    }

    [Fact]
    public async Task DashboardService_MonthRollover_ClassifiesLocalMidnightSalesCorrectly()
    {
        await using var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var opts = new DbContextOptionsBuilder<TreadixDbContext>().UseSqlite(conn).Options;
        await using var db = new TreadixDbContext(opts);
        await new DatabaseBootstrapper(db).InitializeAsync(seedDemoData: false);

        var (userId, whId, productId) = await SeedMinimalCatalogAsync(db);

        // 31 Aralık 2026 23:30 (+03:00) = 31 Ara 20:30 UTC -> Aralık 2026
        var decSaleUtc = new DateTimeOffset(2026, 12, 31, 20, 30, 0, TimeSpan.Zero);
        // 1 Ocak 2027 00:30 (+03:00) = 31 Ara 21:30 UTC -> Ocak 2027 (UTC+3'te), Aralık 2026 (UTC'de)
        var janSaleUtc = new DateTimeOffset(2026, 12, 31, 21, 30, 0, TimeSpan.Zero);

        await AddConfirmedSaleAsync(db, userId, whId, productId, 1, 1000m, decSaleUtc);
        await AddConfirmedSaleAsync(db, userId, whId, productId, 1, 2500m, janSaleUtc);

        var dash = new DashboardService(db);
        var refNowUtc = new DateTimeOffset(2026, 12, 31, 22, 0, 0, TimeSpan.Zero); // 1 Ocak 2027 01:00 (+03:00)

        // UTC+3'te: Bugün (1 Ocak 2027) = 2500 (KDV %0 -> 2500), Bu ay = 2500, Önceki ay (Aralık) = 1000
        var sumTr = await dash.GetSummaryAsync(UtcPlus3, refNowUtc);
        var extTr = await dash.GetExtendedAnalyticsAsync(UtcPlus3, refNowUtc);
        Assert.Equal(2500m, sumTr.TodaySalesTotal);
        Assert.Equal(2500m, extTr.CalendarMonthSalesTotal);
        Assert.Equal(1000m, extTr.PreviousCalendarMonthSalesTotal);

        // UTC'de aynı anda hâlâ 31 Aralık 2026: Bugün = 3500, Bu ay (Aralık) = 3500, Önceki ay (Kasım) = 0
        var sumUtc = await dash.GetSummaryAsync(TimeZoneInfo.Utc, refNowUtc);
        var extUtc = await dash.GetExtendedAnalyticsAsync(TimeZoneInfo.Utc, refNowUtc);
        Assert.Equal(3500m, sumUtc.TodaySalesTotal);
        Assert.Equal(3500m, extUtc.CalendarMonthSalesTotal);
        Assert.Equal(0m, extUtc.PreviousCalendarMonthSalesTotal);
    }

    private static async Task<(long UserId, long WarehouseId, long ProductId)> SeedMinimalCatalogAsync(TreadixDbContext db)
    {
        var user = await db.Users.FirstAsync();
        var brand = new Brand { Name = "TestMarka", Active = true };
        var season = new Season { Name = "Yaz" };
        var wh = new Warehouse { Code = "TZ-WH", Name = "Test Depo", Active = true };
        db.Brands.Add(brand);
        db.Seasons.Add(season);
        db.Warehouses.Add(wh);
        await db.SaveChangesAsync();

        var pattern = new Pattern { BrandId = brand.Id, SeasonId = season.Id, Name = "TestDesen", Active = true };
        db.Patterns.Add(pattern);
        await db.SaveChangesAsync();

        var prod = new Product
        {
            Code = "TZ-2055516",
            BrandId = brand.Id,
            PatternId = pattern.Id,
            SeasonId = season.Id,
            Width = 205,
            Height = 55,
            Radius = 16,
            PurchasePrice = 600m,
            SalePrice = 1000m,
            VatRate = 0,
            Active = true
        };
        db.Products.Add(prod);
        await db.SaveChangesAsync();
        return (user.Id, wh.Id, prod.Id);
    }

    private static async Task AddConfirmedSaleAsync(
        TreadixDbContext db,
        long userId,
        long warehouseId,
        long productId,
        int qty,
        decimal unitPrice,
        DateTimeOffset soldAtUtc)
    {
        var sale = new Sale
        {
            WarehouseId = warehouseId,
            UserId = userId,
            Status = DocumentStatus.Confirmed,
            SoldAt = soldAtUtc
        };
        sale.Items.Add(new SaleItem
        {
            ProductId = productId,
            Quantity = qty,
            UnitPrice = unitPrice,
            DiscountRate = 0m,
            VatRate = 0
        });
        db.Sales.Add(sale);
        await db.SaveChangesAsync();
    }
}
