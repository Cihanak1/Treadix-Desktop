using CommunityToolkit.Mvvm.Messaging;
using Microsoft.EntityFrameworkCore;
using Treadix.Domain.Entities;
using Treadix.Domain.Enums;
using Treadix.Domain.Events;
using Treadix.Domain.Finance;
using Treadix.Infrastructure.Database;

namespace Treadix.Infrastructure.Services;

public sealed class DocumentWorkflowService
{
    private readonly TreadixDbContext _db;
    private readonly IStockEngine _stockEngine;
    private readonly IMessenger _messenger;

    public DocumentWorkflowService(TreadixDbContext db, IStockEngine stockEngine, IMessenger messenger)
    {
        _db = db;
        _stockEngine = stockEngine;
        _messenger = messenger;
    }

    public async Task ConfirmPurchaseOrderAsync(long purchaseOrderId, long actorUserId, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var po = await _db.PurchaseOrders.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == purchaseOrderId, ct)
            ?? throw new InvalidOperationException($"Satın alma siparişi #{purchaseOrderId} bulunamadı.");

        if (po.Status != DocumentStatus.Pending)
            throw new InvalidOperationException("Yalnızca beklemedeki (Pending) siparişler onaylanabilir.");
        if (po.Items.Count == 0)
            throw new InvalidOperationException("Kalem içermeyen satın alma siparişi onaylanamaz.");

        foreach (var item in po.Items)
        {
            await _stockEngine.ApplyMovementAsync(
                item.ProductId, po.WarehouseId, actorUserId,
                StockMovementType.Purchase, item.Quantity,
                $"Satın Alma #{po.Id}", purchaseOrderId: po.Id, ct: ct);
        }

        po.Status = DocumentStatus.Confirmed;
        po.ReceivedAt = DateTimeOffset.UtcNow;
        po.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        _messenger.Send(new PurchaseConfirmedEvent(po.Id, po.WarehouseId, actorUserId, DateTimeOffset.UtcNow));
    }

    public async Task ConfirmSaleAsync(long saleId, long actorUserId, bool allowNegative = false, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var sale = await _db.Sales.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == saleId, ct)
            ?? throw new InvalidOperationException($"Satış belgesi #{saleId} bulunamadı.");

        if (sale.Status != DocumentStatus.Pending)
            throw new InvalidOperationException("Yalnızca beklemedeki (Pending) satışlar onaylanabilir.");
        if (sale.Items.Count == 0)
            throw new InvalidOperationException("Kalem içermeyen satış belgesi onaylanamaz.");

        foreach (var item in sale.Items)
        {
            await _stockEngine.ApplyMovementAsync(
                item.ProductId, sale.WarehouseId, actorUserId,
                StockMovementType.Sale, -item.Quantity,
                $"Satış #{sale.Id}", saleId: sale.Id, allowNegative: allowNegative, ct: ct);
        }

        sale.Status = DocumentStatus.Confirmed;
        sale.UpdatedAt = DateTimeOffset.UtcNow;

        if (sale.CustomerId.HasValue)
        {
            var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == sale.CustomerId.Value, ct);
            if (customer is not null)
            {
                var saleTotal = FinancialCalculator.CalculateDocumentTotals(
                    sale.Items.Select(i => FinancialCalculator.CalculateLine(i.Quantity, i.UnitPrice, i.DiscountRate, i.VatRate))).GrandTotal;
                customer.Balance = FinancialCalculator.RoundCurrency(customer.Balance + saleTotal);
                customer.UpdatedAt = DateTimeOffset.UtcNow;
            }
        }

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        _messenger.Send(new SalesConfirmedEvent(sale.Id, sale.WarehouseId, actorUserId, DateTimeOffset.UtcNow));
    }

    public async Task CancelSaleAsync(long saleId, long actorUserId, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var sale = await _db.Sales.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == saleId, ct)
            ?? throw new InvalidOperationException($"Satış belgesi #{saleId} bulunamadı.");

        if (sale.Status == DocumentStatus.Cancelled)
            throw new InvalidOperationException("Satış zaten iptal edilmiş.");

        if (sale.Status == DocumentStatus.Confirmed)
        {
            foreach (var item in sale.Items)
            {
                await _stockEngine.ApplyMovementAsync(
                    item.ProductId, sale.WarehouseId, actorUserId,
                    StockMovementType.Return, item.Quantity,
                    $"Satış İptal İadesi #{sale.Id}", saleId: sale.Id, ct: ct);
            }

            if (sale.CustomerId.HasValue)
            {
                var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == sale.CustomerId.Value, ct);
                if (customer is not null)
                {
                    var saleTotal = FinancialCalculator.CalculateDocumentTotals(
                        sale.Items.Select(i => FinancialCalculator.CalculateLine(i.Quantity, i.UnitPrice, i.DiscountRate, i.VatRate))).GrandTotal;
                    customer.Balance = FinancialCalculator.RoundCurrency(customer.Balance - saleTotal);
                    customer.UpdatedAt = DateTimeOffset.UtcNow;
                }
            }
        }

        sale.Status = DocumentStatus.Cancelled;
        sale.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task ConfirmTransferAsync(long transferId, long actorUserId, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var transfer = await _db.Transfers.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == transferId, ct)
            ?? throw new InvalidOperationException($"Transfer #{transferId} bulunamadı.");

        if (transfer.Status != DocumentStatus.Pending)
            throw new InvalidOperationException("Yalnızca beklemedeki transferler onaylanabilir.");
        if (transfer.SourceWarehouseId == transfer.DestinationWarehouseId)
            throw new InvalidOperationException("Kaynak ve hedef depo aynı olamaz.");
        if (transfer.Items.Count == 0)
            throw new InvalidOperationException("Kalem içermeyen transfer onaylanamaz.");

        foreach (var item in transfer.Items)
        {
            await _stockEngine.ApplyMovementAsync(
                item.ProductId, transfer.SourceWarehouseId, actorUserId,
                StockMovementType.TransferOut, -item.Quantity,
                $"Transfer Çıkış #{transfer.Id}", transferId: transfer.Id, ct: ct);

            await _stockEngine.ApplyMovementAsync(
                item.ProductId, transfer.DestinationWarehouseId, actorUserId,
                StockMovementType.TransferIn, item.Quantity,
                $"Transfer Giriş #{transfer.Id}", transferId: transfer.Id, ct: ct);
        }

        transfer.Status = DocumentStatus.Confirmed;
        transfer.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        _messenger.Send(new TransferConfirmedEvent(
            transfer.Id, transfer.SourceWarehouseId, transfer.DestinationWarehouseId, actorUserId, DateTimeOffset.UtcNow));
    }

    public async Task ConfirmInventoryCountAsync(long countId, long actorUserId, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var count = await _db.InventoryCounts.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == countId, ct)
            ?? throw new InvalidOperationException($"Sayım #{countId} bulunamadı.");

        if (count.Status != DocumentStatus.Pending)
            throw new InvalidOperationException("Yalnızca beklemedeki sayımlar onaylanabilir.");

        foreach (var item in count.Items)
        {
            var delta = item.CountedQuantity - item.CurrentQuantity;
            if (delta != 0)
            {
                await _stockEngine.ApplyMovementAsync(
                    item.ProductId, count.WarehouseId, actorUserId,
                    StockMovementType.Adjustment, delta,
                    $"Fiziksel Sayım Farkı #{count.Id}", inventoryCountId: count.Id, allowNegative: true, ct: ct);
            }
        }

        count.Status = DocumentStatus.Confirmed;
        count.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        _messenger.Send(new InventoryConfirmedEvent(count.Id, count.WarehouseId, actorUserId, DateTimeOffset.UtcNow));
    }
}
