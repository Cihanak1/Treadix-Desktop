using Microsoft.EntityFrameworkCore;
using Treadix.Domain.Enums;
using Treadix.Domain.Finance;
using Treadix.Domain.Parsing;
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

public sealed class DashboardService
{
    private readonly TreadixDbContext _db;

    public DashboardService(TreadixDbContext db)
    {
        _db = db;
    }

    public async Task<DashboardSummary> GetSummaryAsync(CancellationToken ct = default)
    {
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

        var todayStart = new DateTimeOffset(DateTime.UtcNow.Date, TimeSpan.Zero);
        var weekStart = todayStart.AddDays(-6);

        var confirmedSales = await _db.Sales.AsNoTracking()
            .Include(s => s.Items)
            .ThenInclude(i => i.Product)
            .Where(s => s.Status == DocumentStatus.Confirmed && s.SoldAt >= weekStart)
            .ToListAsync(ct);

        var confirmedPurchases = await _db.PurchaseOrders.AsNoTracking()
            .Include(p => p.Items)
            .Where(p => (p.Status == DocumentStatus.Confirmed || p.Status == DocumentStatus.Received) && p.OrderedAt >= weekStart)
            .ToListAsync(ct);

        decimal SumSale(Domain.Entities.Sale s) =>
            FinancialCalculator.CalculateDocumentTotals(
                s.Items.Select(i => FinancialCalculator.CalculateLine(i.Quantity, i.UnitPrice, i.DiscountRate, i.VatRate))).GrandTotal;

        decimal SumPurchase(Domain.Entities.PurchaseOrder p) =>
            FinancialCalculator.CalculateDocumentTotals(
                p.Items.Select(i => FinancialCalculator.CalculateLine(i.Quantity, i.UnitPrice, i.DiscountRate, i.VatRate))).GrandTotal;

        var todaySales = confirmedSales.Where(s => s.SoldAt >= todayStart).Sum(SumSale);
        var todayPurchases = confirmedPurchases.Where(p => p.OrderedAt >= todayStart).Sum(SumPurchase);

        var trend = Enumerable.Range(0, 7).Select(offset =>
        {
            var day = DateOnly.FromDateTime(weekStart.Date.AddDays(offset));
            var daySales = confirmedSales.Where(s => DateOnly.FromDateTime(s.SoldAt.UtcDateTime) == day).Sum(SumSale);
            var dayPurchases = confirmedPurchases.Where(p => DateOnly.FromDateTime(p.OrderedAt.UtcDateTime) == day).Sum(SumPurchase);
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
}
