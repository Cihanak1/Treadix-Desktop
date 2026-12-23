using Microsoft.EntityFrameworkCore;
using Treadix.Application.Contracts;
using Treadix.Domain.Entities;
using Treadix.Domain.Enums;
using Treadix.Domain.Finance;
using Treadix.Infrastructure.Database;

namespace Treadix.Infrastructure.Services;

public sealed record DocumentFilterRequest(
    long? DocumentId = null,
    long? CounterpartyId = null,
    long? WarehouseId = null,
    DocumentStatus? Status = null,
    DateTimeOffset? FromDate = null,
    DateTimeOffset? ToDate = null,
    long? ProductId = null,
    int Page = 1,
    int PageSize = 50);

public sealed record DocumentLineInput(
    long ProductId,
    int Quantity,
    decimal UnitPrice,
    decimal DiscountRate = 0m,
    int VatRate = 20);

public sealed record SaleSummaryDto(
    long Id,
    long? CustomerId,
    string CustomerName,
    long WarehouseId,
    string WarehouseName,
    DocumentStatus Status,
    int ItemCount,
    decimal GrandTotal,
    DateTimeOffset SoldAt,
    string? Note);

public sealed record PurchaseSummaryDto(
    long Id,
    long SupplierId,
    string SupplierName,
    long WarehouseId,
    string WarehouseName,
    DocumentStatus Status,
    int ItemCount,
    decimal GrandTotal,
    DateTimeOffset OrderedAt,
    string? Note);

public sealed class DocumentQueryAndCrudService
{
    private readonly TreadixDbContext _db;
    private readonly IStockEngine _stockEngine;

    public DocumentQueryAndCrudService(TreadixDbContext db, IStockEngine stockEngine)
    {
        _db = db;
        _stockEngine = stockEngine;
    }

    // ── Sales CRUD & Filtering ───────────────────────────────────────────
    public async Task<Sale> CreateSaleAsync(long? customerId, long warehouseId, long userId, IReadOnlyList<DocumentLineInput> lines, string? note = null, CancellationToken ct = default)
    {
        ValidateLines(lines);
        var sale = new Sale
        {
            CustomerId = customerId,
            WarehouseId = warehouseId,
            UserId = userId,
            Status = DocumentStatus.Pending,
            Note = note?.Trim(),
            SoldAt = DateTimeOffset.UtcNow,
            Items = lines.Select(l => new SaleItem
            {
                ProductId = l.ProductId,
                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice,
                DiscountRate = l.DiscountRate,
                VatRate = l.VatRate
            }).ToList()
        };

        _db.Sales.Add(sale);
        await _db.SaveChangesAsync(ct);
        return sale;
    }

    public async Task<Sale> UpdatePendingSaleAsync(long saleId, long? customerId, long warehouseId, IReadOnlyList<DocumentLineInput> lines, string? note = null, CancellationToken ct = default)
    {
        ValidateLines(lines);
        var sale = await _db.Sales.Include(s => s.Items).FirstOrDefaultAsync(s => s.Id == saleId, ct)
            ?? throw new InvalidOperationException($"Satış belgesi #{saleId} bulunamadı.");

        if (sale.Status != DocumentStatus.Pending)
            throw new InvalidOperationException("Yalnızca beklemedeki (Pending) satış belgeleri düzenlenebilir.");

        sale.CustomerId = customerId;
        sale.WarehouseId = warehouseId;
        sale.Note = note?.Trim();
        sale.UpdatedAt = DateTimeOffset.UtcNow;

        _db.SaleItems.RemoveRange(sale.Items);
        sale.Items = lines.Select(l => new SaleItem
        {
            SaleId = sale.Id,
            ProductId = l.ProductId,
            Quantity = l.Quantity,
            UnitPrice = l.UnitPrice,
            DiscountRate = l.DiscountRate,
            VatRate = l.VatRate
        }).ToList();

        await _db.SaveChangesAsync(ct);
        return sale;
    }

    public async Task DeletePendingSaleAsync(long saleId, CancellationToken ct = default)
    {
        var sale = await _db.Sales.FirstOrDefaultAsync(s => s.Id == saleId, ct)
            ?? throw new InvalidOperationException($"Satış belgesi #{saleId} bulunamadı.");

        if (sale.Status != DocumentStatus.Pending)
            throw new InvalidOperationException("Onaylanmış veya iptal edilmiş satış belgesi silinemez.");

        _db.Sales.Remove(sale);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<PagedResult<SaleSummaryDto>> FilterSalesAsync(DocumentFilterRequest filter, CancellationToken ct = default)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 250);

        var q = _db.Sales.AsNoTracking()
            .Include(s => s.Customer)
            .Include(s => s.Warehouse)
            .Include(s => s.Items)
            .AsQueryable();

        if (filter.DocumentId is > 0) q = q.Where(s => s.Id == filter.DocumentId.Value);
        if (filter.CounterpartyId is > 0) q = q.Where(s => s.CustomerId == filter.CounterpartyId.Value);
        if (filter.WarehouseId is > 0) q = q.Where(s => s.WarehouseId == filter.WarehouseId.Value);
        if (filter.Status.HasValue) q = q.Where(s => s.Status == filter.Status.Value);
        if (filter.FromDate.HasValue) q = q.Where(s => s.SoldAt >= filter.FromDate.Value);
        if (filter.ToDate.HasValue) q = q.Where(s => s.SoldAt <= filter.ToDate.Value);
        if (filter.ProductId is > 0) q = q.Where(s => s.Items.Any(i => i.ProductId == filter.ProductId.Value));

        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(s => s.SoldAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

        var dtos = rows.Select(s =>
        {
            var grandTotal = FinancialCalculator.CalculateDocumentTotals(
                s.Items.Select(i => FinancialCalculator.CalculateLine(i.Quantity, i.UnitPrice, i.DiscountRate, i.VatRate))).GrandTotal;
            return new SaleSummaryDto(
                s.Id, s.CustomerId, s.Customer?.Name ?? "Perakende", s.WarehouseId,
                s.Warehouse?.Name ?? "-", s.Status, s.Items.Count, grandTotal, s.SoldAt, s.Note);
        }).ToList();

        return new PagedResult<SaleSummaryDto>(dtos, total, page, pageSize);
    }

    public async Task<Sale?> GetSaleDetailAsync(long saleId, CancellationToken ct = default) =>
        await _db.Sales.AsNoTracking()
            .Include(s => s.Customer)
            .Include(s => s.Warehouse)
            .Include(s => s.Items).ThenInclude(i => i.Product).ThenInclude(p => p!.Brand)
            .FirstOrDefaultAsync(s => s.Id == saleId, ct);

    public async Task<PurchaseOrder?> GetPurchaseDetailAsync(long purchaseId, CancellationToken ct = default) =>
        await _db.PurchaseOrders.AsNoTracking()
            .Include(p => p.Supplier)
            .Include(p => p.Warehouse)
            .Include(p => p.Items).ThenInclude(i => i.Product).ThenInclude(pr => pr!.Brand)
            .FirstOrDefaultAsync(p => p.Id == purchaseId, ct);

    // ── Purchase Orders CRUD, Filtering & Cancellation ───────────────────
    public async Task<PurchaseOrder> CreatePurchaseOrderAsync(long supplierId, long warehouseId, long userId, IReadOnlyList<DocumentLineInput> lines, string? note = null, CancellationToken ct = default)
    {
        ValidateLines(lines);
        var po = new PurchaseOrder
        {
            SupplierId = supplierId,
            WarehouseId = warehouseId,
            UserId = userId,
            Status = DocumentStatus.Pending,
            Note = note?.Trim(),
            OrderedAt = DateTimeOffset.UtcNow,
            Items = lines.Select(l => new PurchaseOrderItem
            {
                ProductId = l.ProductId,
                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice,
                DiscountRate = l.DiscountRate,
                VatRate = l.VatRate
            }).ToList()
        };

        _db.PurchaseOrders.Add(po);
        await _db.SaveChangesAsync(ct);
        return po;
    }

    public async Task<PurchaseOrder> UpdatePendingPurchaseOrderAsync(long poId, long supplierId, long warehouseId, IReadOnlyList<DocumentLineInput> lines, string? note = null, CancellationToken ct = default)
    {
        ValidateLines(lines);
        var po = await _db.PurchaseOrders.Include(p => p.Items).FirstOrDefaultAsync(p => p.Id == poId, ct)
            ?? throw new InvalidOperationException($"Satın alma belgesi #{poId} bulunamadı.");

        if (po.Status != DocumentStatus.Pending)
            throw new InvalidOperationException("Yalnızca beklemedeki (Pending) satın alma belgeleri düzenlenebilir.");

        po.SupplierId = supplierId;
        po.WarehouseId = warehouseId;
        po.Note = note?.Trim();
        po.UpdatedAt = DateTimeOffset.UtcNow;

        _db.PurchaseOrderItems.RemoveRange(po.Items);
        po.Items = lines.Select(l => new PurchaseOrderItem
        {
            PurchaseOrderId = po.Id,
            ProductId = l.ProductId,
            Quantity = l.Quantity,
            UnitPrice = l.UnitPrice,
            DiscountRate = l.DiscountRate,
            VatRate = l.VatRate
        }).ToList();

        await _db.SaveChangesAsync(ct);
        return po;
    }

    public async Task CancelPurchaseOrderAsync(long poId, long actorUserId, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var po = await _db.PurchaseOrders.Include(p => p.Items).FirstOrDefaultAsync(p => p.Id == poId, ct)
            ?? throw new InvalidOperationException($"Satın alma belgesi #{poId} bulunamadı.");

        if (po.Status == DocumentStatus.Cancelled)
            throw new InvalidOperationException("Satın alma belgesi zaten iptal edilmiş.");

        if (po.Status is DocumentStatus.Confirmed or DocumentStatus.Received)
        {
            foreach (var item in po.Items)
            {
                await _stockEngine.ApplyMovementAsync(
                    item.ProductId, po.WarehouseId, actorUserId,
                    StockMovementType.Return, -item.Quantity,
                    $"Satın Alma İptal İadesi #{po.Id}", purchaseOrderId: po.Id, ct: ct);
            }
        }

        po.Status = DocumentStatus.Cancelled;
        po.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task CancelTransferAsync(long transferId, long actorUserId, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var tr = await _db.Transfers.Include(t => t.Items).FirstOrDefaultAsync(t => t.Id == transferId, ct)
            ?? throw new InvalidOperationException($"Transfer #{transferId} bulunamadı.");

        if (tr.Status == DocumentStatus.Cancelled)
            throw new InvalidOperationException("Transfer zaten iptal edilmiş.");

        if (tr.Status == DocumentStatus.Confirmed)
        {
            foreach (var item in tr.Items)
            {
                await _stockEngine.ApplyMovementAsync(
                    item.ProductId, tr.DestinationWarehouseId, actorUserId,
                    StockMovementType.TransferOut, -item.Quantity,
                    $"Transfer İptal Çıkış #{tr.Id}", transferId: tr.Id, ct: ct);

                await _stockEngine.ApplyMovementAsync(
                    item.ProductId, tr.SourceWarehouseId, actorUserId,
                    StockMovementType.TransferIn, item.Quantity,
                    $"Transfer İptal İade #{tr.Id}", transferId: tr.Id, ct: ct);
            }
        }

        tr.Status = DocumentStatus.Cancelled;
        tr.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<PagedResult<PurchaseSummaryDto>> FilterPurchaseOrdersAsync(DocumentFilterRequest filter, CancellationToken ct = default)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 250);

        var q = _db.PurchaseOrders.AsNoTracking()
            .Include(p => p.Supplier)
            .Include(p => p.Warehouse)
            .Include(p => p.Items)
            .AsQueryable();

        if (filter.DocumentId is > 0) q = q.Where(p => p.Id == filter.DocumentId.Value);
        if (filter.CounterpartyId is > 0) q = q.Where(p => p.SupplierId == filter.CounterpartyId.Value);
        if (filter.WarehouseId is > 0) q = q.Where(p => p.WarehouseId == filter.WarehouseId.Value);
        if (filter.Status.HasValue) q = q.Where(p => p.Status == filter.Status.Value);
        if (filter.FromDate.HasValue) q = q.Where(p => p.OrderedAt >= filter.FromDate.Value);
        if (filter.ToDate.HasValue) q = q.Where(p => p.OrderedAt <= filter.ToDate.Value);
        if (filter.ProductId is > 0) q = q.Where(p => p.Items.Any(i => i.ProductId == filter.ProductId.Value));

        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(p => p.OrderedAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

        var dtos = rows.Select(p =>
        {
            var grandTotal = FinancialCalculator.CalculateDocumentTotals(
                p.Items.Select(i => FinancialCalculator.CalculateLine(i.Quantity, i.UnitPrice, i.DiscountRate, i.VatRate))).GrandTotal;
            return new PurchaseSummaryDto(
                p.Id, p.SupplierId, p.Supplier?.Name ?? "-", p.WarehouseId,
                p.Warehouse?.Name ?? "-", p.Status, p.Items.Count, grandTotal, p.OrderedAt, p.Note);
        }).ToList();

        return new PagedResult<PurchaseSummaryDto>(dtos, total, page, pageSize);
    }

    // ── Transfer CRUD ────────────────────────────────────────────────────
    public async Task<Transfer> CreateTransferAsync(long sourceWarehouseId, long destWarehouseId, long userId, IReadOnlyList<(long ProductId, int Quantity)> items, string? note = null, CancellationToken ct = default)
    {
        if (sourceWarehouseId == destWarehouseId)
            throw new ArgumentException("Kaynak ve hedef depo aynı olamaz.");
        if (items is null || items.Count == 0)
            throw new ArgumentException("Transfer en az bir ürün kalemi içermelidir.", nameof(items));
        if (items.Any(i => i.Quantity <= 0))
            throw new ArgumentException("Transfer miktarı 0'dan büyük olmalıdır.");

        var transfer = new Transfer
        {
            SourceWarehouseId = sourceWarehouseId,
            DestinationWarehouseId = destWarehouseId,
            UserId = userId,
            Status = DocumentStatus.Pending,
            Note = note?.Trim(),
            TransferredAt = DateTimeOffset.UtcNow,
            Items = items.Select(i => new TransferItem { ProductId = i.ProductId, Quantity = i.Quantity }).ToList()
        };

        _db.Transfers.Add(transfer);
        await _db.SaveChangesAsync(ct);
        return transfer;
    }

    public async Task DeletePendingTransferAsync(long transferId, CancellationToken ct = default)
    {
        var transfer = await _db.Transfers.FirstOrDefaultAsync(t => t.Id == transferId, ct)
            ?? throw new InvalidOperationException($"Transfer #{transferId} bulunamadı.");
        if (transfer.Status != DocumentStatus.Pending)
            throw new InvalidOperationException("Yalnızca beklemedeki transferler silinebilir.");

        _db.Transfers.Remove(transfer);
        await _db.SaveChangesAsync(ct);
    }

    // ── Physical Inventory Count CRUD (Batch Stock Lookup — Zero N+1) ───
    public async Task<InventoryCount> CreateInventoryCountAsync(long warehouseId, long userId, IReadOnlyList<(long ProductId, int CountedQuantity)> items, string? note = null, CancellationToken ct = default)
    {
        if (items is null || items.Count == 0)
            throw new ArgumentException("Sayım belgesi en az bir ürün içermelidir.", nameof(items));
        if (items.Any(i => i.CountedQuantity < 0))
            throw new ArgumentException("Sayılan miktar negatif olamaz.");

        var productIds = items.Select(i => i.ProductId).Distinct().ToList();
        var currentStocks = await _db.Stocks.AsNoTracking()
            .Where(s => s.WarehouseId == warehouseId && productIds.Contains(s.ProductId))
            .ToDictionaryAsync(s => s.ProductId, s => s.Quantity, ct);

        var count = new InventoryCount
        {
            WarehouseId = warehouseId,
            UserId = userId,
            Status = DocumentStatus.Pending,
            Note = note?.Trim(),
            CountedAt = DateTimeOffset.UtcNow,
            Items = items.Select(i => new InventoryCountItem
            {
                ProductId = i.ProductId,
                CurrentQuantity = currentStocks.GetValueOrDefault(i.ProductId, 0),
                CountedQuantity = i.CountedQuantity
            }).ToList()
        };

        _db.InventoryCounts.Add(count);
        await _db.SaveChangesAsync(ct);
        return count;
    }

    public async Task DeletePendingInventoryCountAsync(long countId, CancellationToken ct = default)
    {
        var count = await _db.InventoryCounts.FirstOrDefaultAsync(c => c.Id == countId, ct)
            ?? throw new InvalidOperationException($"Sayım belgesi #{countId} bulunamadı.");
        if (count.Status != DocumentStatus.Pending)
            throw new InvalidOperationException("Yalnızca beklemedeki sayımlar silinebilir.");

        _db.InventoryCounts.Remove(count);
        await _db.SaveChangesAsync(ct);
    }

    private static void ValidateLines(IReadOnlyList<DocumentLineInput> lines)
    {
        if (lines is null || lines.Count == 0)
            throw new ArgumentException("Belge en az bir ürün kalemi içermelidir.", nameof(lines));

        if (lines.Select(l => l.ProductId).Distinct().Count() != lines.Count)
            throw new ArgumentException("Aynı ürün bir belgede birden fazla satırda tekrar edemez.", nameof(lines));

        foreach (var l in lines)
        {
            if (l.ProductId <= 0) throw new ArgumentException("Geçersiz ürün ID.");
            if (l.Quantity <= 0) throw new ArgumentException("Kalem miktarı 0'dan büyük olmalıdır.");
            if (l.UnitPrice < 0m) throw new ArgumentException("Birim fiyat negatif olamaz.");
            if (l.DiscountRate < 0m || l.DiscountRate > 100m) throw new ArgumentException("İskonto 0-100 aralığında olmalıdır.");
            if (l.VatRate < 0 || l.VatRate > 100) throw new ArgumentException("KDV oranı 0-100 aralığında olmalıdır.");
        }
    }
}
