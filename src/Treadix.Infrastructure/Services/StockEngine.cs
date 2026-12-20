using CommunityToolkit.Mvvm.Messaging;
using Microsoft.EntityFrameworkCore;
using Treadix.Domain.Entities;
using Treadix.Domain.Enums;
using Treadix.Domain.Events;
using Treadix.Infrastructure.Database;

namespace Treadix.Infrastructure.Services;

public interface IStockEngine
{
    Task<int> ApplyMovementAsync(
        long productId,
        long warehouseId,
        long userId,
        StockMovementType movementType,
        int quantityDelta,
        string? note = null,
        long? purchaseOrderId = null,
        long? saleId = null,
        long? transferId = null,
        long? inventoryCountId = null,
        bool allowNegative = false,
        CancellationToken ct = default);
}

public sealed class StockEngine : IStockEngine
{
    private readonly TreadixDbContext _db;
    private readonly IMessenger _messenger;

    public StockEngine(TreadixDbContext db, IMessenger messenger)
    {
        _db = db;
        _messenger = messenger;
    }

    public async Task<int> ApplyMovementAsync(
        long productId,
        long warehouseId,
        long userId,
        StockMovementType movementType,
        int quantityDelta,
        string? note = null,
        long? purchaseOrderId = null,
        long? saleId = null,
        long? transferId = null,
        long? inventoryCountId = null,
        bool allowNegative = false,
        CancellationToken ct = default)
    {
        if (quantityDelta == 0)
        {
            throw new ArgumentException("Stok hareket miktarı sıfır olamaz.", nameof(quantityDelta));
        }

        var stock = await _db.Stocks
            .FirstOrDefaultAsync(s => s.ProductId == productId && s.WarehouseId == warehouseId, ct);

        if (stock is null)
        {
            stock = new Stock
            {
                ProductId = productId,
                WarehouseId = warehouseId,
                Quantity = 0,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            _db.Stocks.Add(stock);
        }

        var newQty = stock.Quantity + quantityDelta;
        if (!allowNegative && newQty < 0)
        {
            throw new InvalidOperationException(
                $"Yetersiz stok: Ürün #{productId}, Depo #{warehouseId} için mevcut {stock.Quantity}, istenen değişim {quantityDelta}.");
        }

        stock.Quantity = newQty;
        stock.UpdatedAt = DateTimeOffset.UtcNow;

        _db.StockMovements.Add(new StockMovement
        {
            ProductId = productId,
            WarehouseId = warehouseId,
            UserId = userId,
            PurchaseOrderId = purchaseOrderId,
            SaleId = saleId,
            TransferId = transferId,
            InventoryCountId = inventoryCountId,
            MovementType = movementType,
            Quantity = quantityDelta,
            Note = note,
            MovedAt = DateTimeOffset.UtcNow
        });

        await _db.SaveChangesAsync(ct);

        _messenger.Send(new StockChangedEvent(productId, warehouseId, quantityDelta, newQty, userId, DateTimeOffset.UtcNow));
        return newQty;
    }
}
