using Microsoft.EntityFrameworkCore;
using Treadix.Domain.Entities;
using Treadix.Domain.Enums;
using Treadix.Domain.Finance;
using Treadix.Domain.Time;
using Treadix.Infrastructure.Database;

namespace Treadix.Infrastructure.Services;

public sealed record CustomerStatementDto(
    long CustomerId,
    string CustomerName,
    decimal CurrentBalance,
    int ConfirmedSaleCount,
    decimal TotalConfirmedSales,
    decimal EstimatedCollected);

public sealed record SupplierStatementDto(
    long SupplierId,
    string SupplierName,
    int ConfirmedPurchaseCount,
    decimal TotalConfirmedPurchases);

public sealed record PeriodProfitReportDto(
    DateTimeOffset FromUtc,
    DateTimeOffset ToUtc,
    int ConfirmedSalesCount,
    int TotalUnitsSold,
    decimal GrossRevenue,
    decimal TotalDiscounts,
    decimal NetRevenueExclVat,
    decimal TotalVatCollected,
    decimal TotalCostOfGoodsSold,
    decimal GrossProfit,
    decimal GrossMarginPercent);

public sealed class FinancialLedgerService
{
    private readonly TreadixDbContext _db;

    public FinancialLedgerService(TreadixDbContext db)
    {
        _db = db;
    }

    public async Task<decimal> RecordCustomerCollectionAsync(long customerId, decimal paymentAmount, long actorUserId, string? referenceNote = null, CancellationToken ct = default)
    {
        if (paymentAmount <= 0m)
            throw new ArgumentOutOfRangeException(nameof(paymentAmount), "Tahsilat tutarı 0'dan büyük olmalıdır.");

        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == customerId, ct)
            ?? throw new InvalidOperationException($"Müşteri #{customerId} bulunamadı.");

        var oldBalance = customer.Balance;
        customer.Balance = FinancialCalculator.RoundCurrency(customer.Balance - paymentAmount);
        customer.UpdatedAt = DateTimeOffset.UtcNow;

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = actorUserId,
            Username = $"user:{actorUserId}",
            Category = "Finance",
            Action = "CustomerCollection",
            Module = "Customers",
            AffectedTable = "customers",
            AffectedId = customerId,
            OldValuesJson = $"{{\"balance\":{oldBalance}}}",
            NewValuesJson = $"{{\"balance\":{customer.Balance},\"collected\":{paymentAmount},\"note\":\"{(referenceNote ?? string.Empty).Replace("\"", "'")}\"}}"
        });

        await _db.SaveChangesAsync(ct);
        return customer.Balance;
    }

    public async Task RecordSupplierPaymentAsync(long supplierId, decimal paymentAmount, long actorUserId, string? referenceNote = null, CancellationToken ct = default)
    {
        if (paymentAmount <= 0m)
            throw new ArgumentOutOfRangeException(nameof(paymentAmount), "Ödeme tutarı 0'dan büyük olmalıdır.");

        var supplierExists = await _db.Suppliers.AsNoTracking().AnyAsync(s => s.Id == supplierId, ct);
        if (!supplierExists)
            throw new InvalidOperationException($"Tedarikçi #{supplierId} bulunamadı.");

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = actorUserId,
            Username = $"user:{actorUserId}",
            Category = "Finance",
            Action = "SupplierPayment",
            Module = "Suppliers",
            AffectedTable = "suppliers",
            AffectedId = supplierId,
            NewValuesJson = $"{{\"paid\":{FinancialCalculator.RoundCurrency(paymentAmount)},\"note\":\"{(referenceNote ?? string.Empty).Replace("\"", "'")}\"}}"
        });

        await _db.SaveChangesAsync(ct);
    }

    public async Task<CustomerStatementDto> GetCustomerStatementAsync(long customerId, CancellationToken ct = default)
    {
        var customer = await _db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == customerId, ct)
            ?? throw new InvalidOperationException($"Müşteri #{customerId} bulunamadı.");

        var sales = await _db.Sales.AsNoTracking()
            .Include(s => s.Items)
            .Where(s => s.CustomerId == customerId && s.Status == DocumentStatus.Confirmed)
            .ToListAsync(ct);

        var totalSales = sales.Sum(s =>
            FinancialCalculator.CalculateDocumentTotals(
                s.Items.Select(i => FinancialCalculator.CalculateLine(i.Quantity, i.UnitPrice, i.DiscountRate, i.VatRate))).GrandTotal);

        var estimatedCollected = FinancialCalculator.RoundCurrency(Math.Max(0m, totalSales - customer.Balance));
        return new CustomerStatementDto(customer.Id, customer.Name, customer.Balance, sales.Count, totalSales, estimatedCollected);
    }

    public async Task<SupplierStatementDto> GetSupplierStatementAsync(long supplierId, CancellationToken ct = default)
    {
        var supplier = await _db.Suppliers.AsNoTracking().FirstOrDefaultAsync(s => s.Id == supplierId, ct)
            ?? throw new InvalidOperationException($"Tedarikçi #{supplierId} bulunamadı.");

        var purchases = await _db.PurchaseOrders.AsNoTracking()
            .Include(p => p.Items)
            .Where(p => p.SupplierId == supplierId && (p.Status == DocumentStatus.Confirmed || p.Status == DocumentStatus.Received))
            .ToListAsync(ct);

        var totalPurchases = purchases.Sum(p =>
            FinancialCalculator.CalculateDocumentTotals(
                p.Items.Select(i => FinancialCalculator.CalculateLine(i.Quantity, i.UnitPrice, i.DiscountRate, i.VatRate))).GrandTotal);

        return new SupplierStatementDto(supplier.Id, supplier.Name, purchases.Count, totalPurchases);
    }

    public async Task<PeriodProfitReportDto> CalculatePeriodProfitReportAsync(UtcDateRange range, CancellationToken ct = default)
    {
        if (range.FromUtcInclusive > range.ToUtcExclusive)
            throw new ArgumentException("Başlangıç tarihi bitiş tarihinden sonra olamaz.", nameof(range));

        var sales = await _db.Sales.AsNoTracking()
            .Include(s => s.Items)
            .ThenInclude(i => i.Product)
            .Where(s => s.Status == DocumentStatus.Confirmed && s.SoldAt >= range.FromUtcInclusive && s.SoldAt < range.ToUtcExclusive)
            .ToListAsync(ct);

        return BuildProfitReport(range.FromUtcInclusive, range.ToUtcExclusive, sales);
    }

    public async Task<PeriodProfitReportDto> CalculatePeriodProfitReportAsync(DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct = default)
    {
        var from = fromUtc.ToUniversalTime();
        var to = toUtc.ToUniversalTime();
        if (from > to)
            throw new ArgumentException("Başlangıç tarihi bitiş tarihinden sonra olamaz.", nameof(fromUtc));

        var sales = await _db.Sales.AsNoTracking()
            .Include(s => s.Items)
            .ThenInclude(i => i.Product)
            .Where(s => s.Status == DocumentStatus.Confirmed && s.SoldAt >= from && s.SoldAt <= to)
            .ToListAsync(ct);

        return BuildProfitReport(from, to, sales);
    }

    private static PeriodProfitReportDto BuildProfitReport(DateTimeOffset fromUtc, DateTimeOffset toUtc, List<Sale> sales)
    {
        decimal gross = 0m, discounts = 0m, net = 0m, vat = 0m, cogs = 0m;
        var units = 0;

        foreach (var sale in sales)
        {
            foreach (var item in sale.Items)
            {
                var calc = FinancialCalculator.CalculateLine(item.Quantity, item.UnitPrice, item.DiscountRate, item.VatRate);
                gross += calc.GrossAmount;
                discounts += calc.DiscountAmount;
                net += calc.NetAmount;
                vat += calc.VatAmount;
                units += item.Quantity;

                var unitCost = item.Product?.PurchasePrice ?? 0m;
                cogs += FinancialCalculator.RoundCurrency(unitCost * item.Quantity);
            }
        }

        gross = FinancialCalculator.RoundCurrency(gross);
        discounts = FinancialCalculator.RoundCurrency(discounts);
        net = FinancialCalculator.RoundCurrency(net);
        vat = FinancialCalculator.RoundCurrency(vat);
        cogs = FinancialCalculator.RoundCurrency(cogs);

        var profit = FinancialCalculator.RoundCurrency(net - cogs);
        var margin = cogs > 0m ? FinancialCalculator.CalculateProfitMarginPercent(cogs, net) : (net > 0m ? 100m : 0m);

        return new PeriodProfitReportDto(fromUtc, toUtc, sales.Count, units, gross, discounts, net, vat, cogs, profit, margin);
    }

    public async Task<IReadOnlyList<CustomerStatementDto>> GetAllCustomerStatementsAsync(CancellationToken ct = default)
    {
        var customers = await _db.Customers.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct);
        var sales = await _db.Sales.AsNoTracking()
            .Include(s => s.Items)
            .Where(s => s.CustomerId != null && s.Status == DocumentStatus.Confirmed)
            .ToListAsync(ct);

        var salesByCustomer = sales.GroupBy(s => s.CustomerId!.Value).ToDictionary(g => g.Key, g => g.ToList());
        var list = new List<CustomerStatementDto>(customers.Count);
        foreach (var c in customers)
        {
            var cSales = salesByCustomer.GetValueOrDefault(c.Id, []);
            var totalSales = cSales.Sum(s =>
                FinancialCalculator.CalculateDocumentTotals(
                    s.Items.Select(i => FinancialCalculator.CalculateLine(i.Quantity, i.UnitPrice, i.DiscountRate, i.VatRate))).GrandTotal);
            var collected = FinancialCalculator.RoundCurrency(Math.Max(0m, totalSales - c.Balance));
            list.Add(new CustomerStatementDto(c.Id, c.Name, c.Balance, cSales.Count, totalSales, collected));
        }
        return list;
    }

    public async Task<IReadOnlyList<SupplierStatementDto>> GetAllSupplierStatementsAsync(CancellationToken ct = default)
    {
        var suppliers = await _db.Suppliers.AsNoTracking().OrderBy(s => s.Name).ToListAsync(ct);
        var purchases = await _db.PurchaseOrders.AsNoTracking()
            .Include(p => p.Items)
            .Where(p => p.Status == DocumentStatus.Confirmed || p.Status == DocumentStatus.Received)
            .ToListAsync(ct);

        var poBySupplier = purchases.GroupBy(p => p.SupplierId).ToDictionary(g => g.Key, g => g.ToList());
        var list = new List<SupplierStatementDto>(suppliers.Count);
        foreach (var s in suppliers)
        {
            var sPo = poBySupplier.GetValueOrDefault(s.Id, []);
            var totalPo = sPo.Sum(p =>
                FinancialCalculator.CalculateDocumentTotals(
                    p.Items.Select(i => FinancialCalculator.CalculateLine(i.Quantity, i.UnitPrice, i.DiscountRate, i.VatRate))).GrandTotal);
            list.Add(new SupplierStatementDto(s.Id, s.Name, sPo.Count, totalPo));
        }
        return list;
    }

    public async Task<IReadOnlyList<AuditLog>> GetFinanceHistoryAsync(int take = 100, CancellationToken ct = default) =>
        await _db.AuditLogs.AsNoTracking()
            .Where(a => a.Category == "Finance")
            .OrderByDescending(a => a.Timestamp)
            .Take(take)
            .ToListAsync(ct);
}
