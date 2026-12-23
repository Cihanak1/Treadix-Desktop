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

public sealed record WarehouseStockRowDto(
    long ProductId,
    long WarehouseId,
    string WarehouseName,
    string ProductCode,
    string BrandName,
    string TireSize,
    int Quantity,
    int MinimumStock,
    decimal PurchasePrice,
    decimal SalePrice);

public sealed record TransferSummaryDto(
    long Id,
    string SourceWarehouseName,
    string DestinationWarehouseName,
    DocumentStatus Status,
    int ItemCount,
    int TotalQuantity,
    DateTimeOffset TransferredAt,
    string? Note);

public sealed record InventoryCountSummaryDto(
    long Id,
    string WarehouseName,
    DocumentStatus Status,
    int ItemCount,
    int TotalDifference,
    DateTimeOffset CountedAt,
    string? Note);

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

    public async Task<IReadOnlyList<WarehouseStockRowDto>> GetWarehouseStockOverviewAsync(
        long? warehouseId = null,
        string? search = null,
        bool criticalOnly = false,
        CancellationToken ct = default)
    {
        var q = _db.Stocks.AsNoTracking()
            .Include(s => s.Product).ThenInclude(p => p!.Brand)
            .Include(s => s.Warehouse)
            .Where(s => s.Product != null && s.Product.Active)
            .AsQueryable();

        if (warehouseId is > 0)
            q = q.Where(s => s.WarehouseId == warehouseId.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToUpperInvariant();
            q = q.Where(s =>
                s.Product!.Code.ToUpper().Contains(term)
                || (s.Product.Brand != null && s.Product.Brand.Name.ToUpper().Contains(term))
                || (s.Warehouse != null && s.Warehouse.Name.ToUpper().Contains(term)));
        }

        if (criticalOnly)
            q = q.Where(s => s.Quantity <= s.Product!.MinimumStock || s.Quantity <= 4);

        var rows = await q
            .OrderBy(s => s.Warehouse!.Name)
            .ThenBy(s => s.Product!.Code)
            .ToListAsync(ct);

        return rows.Select(s => new WarehouseStockRowDto(
            s.ProductId,
            s.WarehouseId,
            s.Warehouse?.Name ?? "-",
            s.Product!.Code,
            s.Product.Brand?.Name ?? "-",
            Domain.Parsing.TireSizeParser.Format(s.Product.Width, s.Product.Height, s.Product.Radius, s.Product.LoadIndex, s.Product.SpeedIndex),
            s.Quantity,
            s.Product.MinimumStock,
            s.Product.PurchasePrice,
            s.Product.SalePrice)).ToList();
    }

    public async Task<IReadOnlyList<TransferSummaryDto>> GetTransfersAsync(CancellationToken ct = default)
    {
        var rows = await _db.Transfers.AsNoTracking()
            .Include(t => t.SourceWarehouse)
            .Include(t => t.DestinationWarehouse)
            .Include(t => t.Items)
            .OrderByDescending(t => t.TransferredAt)
            .Take(200)
            .ToListAsync(ct);

        return rows.Select(t => new TransferSummaryDto(
            t.Id,
            t.SourceWarehouse?.Name ?? "-",
            t.DestinationWarehouse?.Name ?? "-",
            t.Status,
            t.Items.Count,
            t.Items.Sum(i => i.Quantity),
            t.TransferredAt,
            t.Note)).ToList();
    }

    public async Task<IReadOnlyList<InventoryCountSummaryDto>> GetInventoryCountsAsync(CancellationToken ct = default)
    {
        var rows = await _db.InventoryCounts.AsNoTracking()
            .Include(i => i.Warehouse)
            .Include(i => i.Items)
            .OrderByDescending(i => i.CountedAt)
            .Take(200)
            .ToListAsync(ct);

        return rows.Select(i => new InventoryCountSummaryDto(
            i.Id,
            i.Warehouse?.Name ?? "-",
            i.Status,
            i.Items.Count,
            i.Items.Sum(x => x.CountedQuantity - x.CurrentQuantity),
            i.CountedAt,
            i.Note)).ToList();
    }
}
