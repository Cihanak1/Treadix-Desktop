using Microsoft.EntityFrameworkCore;
using Treadix.Application.Contracts;
using Treadix.Domain.Entities;
using Treadix.Domain.Enums;
using Treadix.Domain.Finance;
using Treadix.Infrastructure.Database;

namespace Treadix.Infrastructure.Services;

public sealed record StockMovementReportFilter(
    long? ProductId = null,
    long? WarehouseId = null,
    StockMovementType? MovementType = null,
    DateTimeOffset? FromDate = null,
    DateTimeOffset? ToDate = null,
    int Page = 1,
    int PageSize = 50);

public sealed record StockMovementReportRow(
    long Id,
    DateTimeOffset MovedAt,
    string WarehouseName,
    string ProductCode,
    StockMovementType MovementType,
    int Quantity,
    string Username,
    string? Note);

public sealed record StockMovementReportResult(
    PagedResult<StockMovementReportRow> PageData,
    int TotalInQuantity,
    int TotalOutQuantity,
    int NetChange);

public sealed class StockMovementReportService
{
    private readonly TreadixDbContext _db;

    public StockMovementReportService(TreadixDbContext db)
    {
        _db = db;
    }

    public async Task<StockMovementReportResult> QueryMovementsAsync(StockMovementReportFilter filter, CancellationToken ct = default)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 500);

        var q = _db.StockMovements.AsNoTracking()
            .Include(m => m.Product)
            .Include(m => m.Warehouse)
            .Include(m => m.User)
            .AsQueryable();

        if (filter.ProductId is > 0) q = q.Where(m => m.ProductId == filter.ProductId.Value);
        if (filter.WarehouseId is > 0) q = q.Where(m => m.WarehouseId == filter.WarehouseId.Value);
        if (filter.MovementType.HasValue) q = q.Where(m => m.MovementType == filter.MovementType.Value);
        if (filter.FromDate.HasValue) q = q.Where(m => m.MovedAt >= filter.FromDate.Value);
        if (filter.ToDate.HasValue) q = q.Where(m => m.MovedAt <= filter.ToDate.Value);

        var total = await q.CountAsync(ct);
        var totalIn = await q.Where(m => m.Quantity > 0).SumAsync(m => (int?)m.Quantity, ct) ?? 0;
        var totalOut = await q.Where(m => m.Quantity < 0).SumAsync(m => (int?)-m.Quantity, ct) ?? 0;

        var rows = await q
            .OrderByDescending(m => m.MovedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new StockMovementReportRow(
                m.Id,
                m.MovedAt,
                m.Warehouse != null ? m.Warehouse.Name : "-",
                m.Product != null ? m.Product.Code : "-",
                m.MovementType,
                m.Quantity,
                m.User != null ? m.User.Username : "-",
                m.Note))
            .ToListAsync(ct);

        return new StockMovementReportResult(
            new PagedResult<StockMovementReportRow>(rows, total, page, pageSize),
            totalIn,
            totalOut,
            totalIn - totalOut);
    }

    /// <summary>
    /// Adjusts customer receivable balance (positive = debit/sale, negative = payment/refund) with audit log.
    /// </summary>
    public async Task<decimal> AdjustCustomerBalanceAsync(long customerId, decimal amountDelta, long actorUserId, string reason, CancellationToken ct = default)
    {
        if (amountDelta == 0m) throw new ArgumentException("Cari hareket tutarı sıfır olamaz.", nameof(amountDelta));

        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == customerId, ct)
            ?? throw new InvalidOperationException($"Müşteri #{customerId} bulunamadı.");

        var oldBalance = customer.Balance;
        customer.Balance = FinancialCalculator.RoundCurrency(customer.Balance + amountDelta);
        customer.UpdatedAt = DateTimeOffset.UtcNow;

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = actorUserId,
            Username = $"user:{actorUserId}",
            Category = "Finance",
            Action = amountDelta > 0 ? "CustomerDebit" : "CustomerPayment",
            Module = "Customers",
            AffectedTable = "customers",
            AffectedId = customerId,
            OldValuesJson = $"{{\"balance\":{oldBalance}}}",
            NewValuesJson = $"{{\"balance\":{customer.Balance},\"reason\":\"{reason.Replace("\"", "'")}\"}}"
        });

        await _db.SaveChangesAsync(ct);
        return customer.Balance;
    }
}
