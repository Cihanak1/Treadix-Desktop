using Microsoft.EntityFrameworkCore;
using Treadix.Domain.Enums;
using Treadix.Domain.Finance;
using Treadix.Domain.Parsing;
using Treadix.Domain.Time;
using Treadix.Infrastructure.Database;

namespace Treadix.Infrastructure.Services;

public sealed record DashboardSummary(
    int TotalProducts,
    int TotalCustomers,
    int TotalSuppliers,
    int TotalWarehouses,
    int TotalBrands,
    int TotalStockUnits,
    int CriticalStockCount,
    decimal TodaySalesTotal,
    decimal TodayPurchaseTotal,
    IReadOnlyList<CriticalStockRow> CriticalItems,
    IReadOnlyList<DailyTrendPoint> WeeklySalesTrend,
    IReadOnlyList<TopTireSizeMetric> TopTireSizes,
    IReadOnlyList<RecentActivityRow> RecentActivities);

public sealed record CriticalStockRow(long ProductId, string Code, string TireSize, string BrandName, int TotalQty, int MinStock);
public sealed record DailyTrendPoint(DateOnly Date, string Label, decimal SalesAmount, decimal PurchaseAmount);
public sealed record TopTireSizeMetric(string TireSize, int TotalQty, decimal TotalRevenue);
public sealed record RecentActivityRow(DateTimeOffset Timestamp, string Category, string Action, string Module, string Username);
public sealed record BrandSalesMetric(string BrandName, int UnitsSold, decimal Revenue);
public sealed record WarehouseStockMetric(string WarehouseName, int TotalUnits);
public sealed record ExtendedDashboardAnalytics(
    decimal MonthlySalesTotal,
    decimal TotalPurchases30Days,
    decimal TotalCustomerReceivables,
    decimal MonthlyGrossProfit,
    decimal MonthlyGrossMarginPercent,
    IReadOnlyList<BrandSalesMetric> BrandSales,
    IReadOnlyList<WarehouseStockMetric> WarehouseStocks,
    decimal CalendarMonthSalesTotal = 0m,
    decimal CalendarMonthGrossProfit = 0m,
    decimal CalendarMonthGrossMarginPercent = 0m,
    decimal PreviousCalendarMonthSalesTotal = 0m);

public sealed class DashboardService
{
    private readonly TreadixDbContext _db;

    public DashboardService(TreadixDbContext db)
    {
        _db = db;
    }

    public Task<DashboardSummary> GetSummaryAsync(CancellationToken ct = default) =>
        GetSummaryAsync(TimeZoneInfo.Local, DateTimeOffset.UtcNow, ct);

    public async Task<DashboardSummary> GetSummaryAsync(TimeZoneInfo? timeZone, DateTimeOffset? referenceUtc, CancellationToken ct = default)
    {
        var tz = timeZone ?? TimeZoneInfo.Local;
        var nowUtc = referenceUtc?.ToUniversalTime() ?? DateTimeOffset.UtcNow;
        var totalProducts = await _db.Products.AsNoTracking().CountAsync(p => p.Active, ct);
        var totalCustomers = await _db.Customers.AsNoTracking().CountAsync(c => c.Active, ct);
        var totalSuppliers = await _db.Suppliers.AsNoTracking().CountAsync(s => s.Active, ct);
        var totalWarehouses = await _db.Warehouses.AsNoTracking().CountAsync(w => w.Active, ct);
        var totalBrands = await _db.Brands.AsNoTracking().CountAsync(b => b.Active, ct);

        var stockSummary = await _db.Stocks.AsNoTracking()
            .GroupBy(s => s.ProductId)
            .Select(g => new { ProductId = g.Key, TotalQty = g.Sum(x => x.Quantity) })
            .ToDictionaryAsync(x => x.ProductId, x => x.TotalQty, ct);

        var totalStockUnits = stockSummary.Values.Sum();

        var products = await _db.Products.AsNoTracking()
            .Include(p => p.Brand)
            .Where(p => p.Active)
            .ToListAsync(ct);

        var criticalList = products
            .Select(p =>
            {
                var qty = stockSummary.GetValueOrDefault(p.Id, 0);
                return new CriticalStockRow(
                    p.Id,
                    p.Code,
                    TireSizeParser.Format(p.Width, p.Height, p.Radius, p.LoadIndex, p.SpeedIndex),
                    p.Brand?.Name ?? "-",
                    qty,
                    p.MinimumStock);
            })
            .Where(r => r.TotalQty <= r.MinStock || r.TotalQty <= 4)
            .OrderBy(r => r.TotalQty)
            .Take(15)
            .ToList();

        var todayRange = DateRangeHelper.GetLocalDayRange(nowUtc, tz);
        var weekRange = DateRangeHelper.GetLocalRollingDaysRange(nowUtc, 7, tz);
        var weekStartLocalDay = DateRangeHelper.ToLocalDateOnly(weekRange.FromUtcInclusive, tz);

        var confirmedSales = await _db.Sales.AsNoTracking()
            .Include(s => s.Items)
            .ThenInclude(i => i.Product)
            .Where(s => s.Status == DocumentStatus.Confirmed && s.SoldAt >= weekRange.FromUtcInclusive && s.SoldAt < weekRange.ToUtcExclusive)
            .ToListAsync(ct);

        var confirmedPurchases = await _db.PurchaseOrders.AsNoTracking()
            .Include(p => p.Items)
            .Where(p => (p.Status == DocumentStatus.Confirmed || p.Status == DocumentStatus.Received) && p.OrderedAt >= weekRange.FromUtcInclusive && p.OrderedAt < weekRange.ToUtcExclusive)
            .ToListAsync(ct);

        decimal SumSale(Domain.Entities.Sale s) =>
            FinancialCalculator.CalculateDocumentTotals(
                s.Items.Select(i => FinancialCalculator.CalculateLine(i.Quantity, i.UnitPrice, i.DiscountRate, i.VatRate))).GrandTotal;

        decimal SumPurchase(Domain.Entities.PurchaseOrder p) =>
            FinancialCalculator.CalculateDocumentTotals(
                p.Items.Select(i => FinancialCalculator.CalculateLine(i.Quantity, i.UnitPrice, i.DiscountRate, i.VatRate))).GrandTotal;

        var todaySales = confirmedSales.Where(s => todayRange.Contains(s.SoldAt)).Sum(SumSale);
        var todayPurchases = confirmedPurchases.Where(p => todayRange.Contains(p.OrderedAt)).Sum(SumPurchase);

        var trend = Enumerable.Range(0, 7).Select(offset =>
        {
            var day = weekStartLocalDay.AddDays(offset);
            var daySales = confirmedSales.Where(s => DateRangeHelper.ToLocalDateOnly(s.SoldAt, tz) == day).Sum(SumSale);
            var dayPurchases = confirmedPurchases.Where(p => DateRangeHelper.ToLocalDateOnly(p.OrderedAt, tz) == day).Sum(SumPurchase);
            return new DailyTrendPoint(day, day.ToString("dd MMM"), daySales, dayPurchases);
        }).ToList();

        var topSizes = confirmedSales
            .SelectMany(s => s.Items)
            .Where(i => i.Product is not null)
            .GroupBy(i => TireSizeParser.Format(i.Product!.Width, i.Product.Height, i.Product.Radius))
            .Select(g => new TopTireSizeMetric(
                g.Key,
                g.Sum(x => x.Quantity),
                g.Sum(x => FinancialCalculator.CalculateLine(x.Quantity, x.UnitPrice, x.DiscountRate, x.VatRate).TotalAmount)))
            .OrderByDescending(x => x.TotalQty)
            .Take(5)
            .ToList();

        var recentLogs = await _db.AuditLogs.AsNoTracking()
            .OrderByDescending(a => a.Timestamp)
            .Take(20)
            .Select(a => new RecentActivityRow(a.Timestamp, a.Category, a.Action, a.Module, a.Username))
            .ToListAsync(ct);

        return new DashboardSummary(
            totalProducts, totalCustomers, totalSuppliers, totalWarehouses, totalBrands,
            totalStockUnits, criticalList.Count, todaySales, todayPurchases,
            criticalList, trend, topSizes, recentLogs);
    }

    public Task<ExtendedDashboardAnalytics> GetExtendedAnalyticsAsync(CancellationToken ct = default) =>
        GetExtendedAnalyticsAsync(TimeZoneInfo.Local, DateTimeOffset.UtcNow, ct);

    public async Task<ExtendedDashboardAnalytics> GetExtendedAnalyticsAsync(TimeZoneInfo? timeZone, DateTimeOffset? referenceUtc, CancellationToken ct = default)
    {
        var tz = timeZone ?? TimeZoneInfo.Local;
        var nowUtc = referenceUtc?.ToUniversalTime() ?? DateTimeOffset.UtcNow;
        var rolling30Range = DateRangeHelper.GetLocalRollingDaysRange(nowUtc, 30, tz);

        var monthlySales = await _db.Sales.AsNoTracking()
            .Include(s => s.Items).ThenInclude(i => i.Product).ThenInclude(p => p!.Brand)
            .Where(s => s.Status == DocumentStatus.Confirmed && s.SoldAt >= rolling30Range.FromUtcInclusive && s.SoldAt < rolling30Range.ToUtcExclusive)
            .ToListAsync(ct);

        var monthlyPurchases = await _db.PurchaseOrders.AsNoTracking()
            .Include(p => p.Items)
            .Where(p => (p.Status == DocumentStatus.Confirmed || p.Status == DocumentStatus.Received) && p.OrderedAt >= rolling30Range.FromUtcInclusive && p.OrderedAt < rolling30Range.ToUtcExclusive)
            .ToListAsync(ct);

        decimal monthlySalesTotal = 0m, monthlyNet = 0m, monthlyCogs = 0m;
        foreach (var sale in monthlySales)
        {
            var calc = FinancialCalculator.CalculateDocumentTotals(
                sale.Items.Select(i => FinancialCalculator.CalculateLine(i.Quantity, i.UnitPrice, i.DiscountRate, i.VatRate)));
            monthlySalesTotal += calc.GrandTotal;
            monthlyNet += calc.NetSubtotal;
            monthlyCogs += sale.Items.Sum(i => FinancialCalculator.RoundCurrency((i.Product?.PurchasePrice ?? 0m) * i.Quantity));
        }

        var monthlyPurchasesTotal = monthlyPurchases.Sum(p =>
            FinancialCalculator.CalculateDocumentTotals(
                p.Items.Select(i => FinancialCalculator.CalculateLine(i.Quantity, i.UnitPrice, i.DiscountRate, i.VatRate))).GrandTotal);

        var receivables = await _db.Customers.AsNoTracking()
            .Where(c => c.Active && c.Balance > 0m)
            .SumAsync(c => (decimal?)c.Balance, ct) ?? 0m;

        var grossProfit = FinancialCalculator.RoundCurrency(monthlyNet - monthlyCogs);
        var grossMargin = monthlyCogs > 0m
            ? FinancialCalculator.CalculateProfitMarginPercent(monthlyCogs, monthlyNet)
            : (monthlyNet > 0m ? 100m : 0m);

        var brandSales = monthlySales
            .SelectMany(s => s.Items)
            .Where(i => i.Product?.Brand is not null)
            .GroupBy(i => i.Product!.Brand!.Name)
            .Select(g => new BrandSalesMetric(
                g.Key,
                g.Sum(x => x.Quantity),
                g.Sum(x => FinancialCalculator.CalculateLine(x.Quantity, x.UnitPrice, x.DiscountRate, x.VatRate).TotalAmount)))
            .OrderByDescending(b => b.Revenue)
            .Take(8)
            .ToList();

        var stockRows = await _db.Stocks.AsNoTracking()
            .Include(s => s.Warehouse)
            .ToListAsync(ct);

        var warehouseStocks = stockRows
            .GroupBy(s => s.Warehouse?.Name ?? "Bilinmeyen")
            .Select(g => new WarehouseStockMetric(g.Key, g.Sum(x => x.Quantity)))
            .OrderByDescending(w => w.TotalUnits)
            .ToList();

        // Takvim ayı (1. gün -> ay sonu) ve önceki takvim ayı karşılaştırması (yerel saat dilimine göre yarı-açık aralık)
        var calMonthRange = DateRangeHelper.GetLocalMonthRange(nowUtc, tz);
        var prevMonthRange = DateRangeHelper.GetPreviousLocalMonthRange(nowUtc, tz);

        var calMonthSales = await _db.Sales.AsNoTracking()
            .Include(s => s.Items).ThenInclude(i => i.Product)
            .Where(s => s.Status == DocumentStatus.Confirmed && s.SoldAt >= prevMonthRange.FromUtcInclusive && s.SoldAt < calMonthRange.ToUtcExclusive)
            .ToListAsync(ct);

        decimal calSalesTotal = 0m, calNet = 0m, calCogs = 0m, prevCalSalesTotal = 0m;
        foreach (var sale in calMonthSales)
        {
            var calc = FinancialCalculator.CalculateDocumentTotals(
                sale.Items.Select(i => FinancialCalculator.CalculateLine(i.Quantity, i.UnitPrice, i.DiscountRate, i.VatRate)));
            if (calMonthRange.Contains(sale.SoldAt))
            {
                calSalesTotal += calc.GrandTotal;
                calNet += calc.NetSubtotal;
                calCogs += sale.Items.Sum(i => FinancialCalculator.RoundCurrency((i.Product?.PurchasePrice ?? 0m) * i.Quantity));
            }
            else if (prevMonthRange.Contains(sale.SoldAt))
            {
                prevCalSalesTotal += calc.GrandTotal;
            }
        }

        var calProfit = FinancialCalculator.RoundCurrency(calNet - calCogs);
        var calMargin = calCogs > 0m
            ? FinancialCalculator.CalculateProfitMarginPercent(calCogs, calNet)
            : (calNet > 0m ? 100m : 0m);

        return new ExtendedDashboardAnalytics(
            FinancialCalculator.RoundCurrency(monthlySalesTotal),
            FinancialCalculator.RoundCurrency(monthlyPurchasesTotal),
            FinancialCalculator.RoundCurrency(receivables),
            grossProfit,
            grossMargin,
            brandSales,
            warehouseStocks,
            FinancialCalculator.RoundCurrency(calSalesTotal),
            calProfit,
            calMargin,
            FinancialCalculator.RoundCurrency(prevCalSalesTotal));
    }
}
