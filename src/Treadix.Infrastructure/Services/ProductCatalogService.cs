using CommunityToolkit.Mvvm.Messaging;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Treadix.Application.Contracts;
using Treadix.Application.Validation;
using Treadix.Domain.Entities;
using Treadix.Domain.Enums;
using Treadix.Domain.Events;
using Treadix.Domain.Parsing;
using Treadix.Infrastructure.Database;

namespace Treadix.Infrastructure.Services;

public sealed class ProductCatalogService
{
    private readonly TreadixDbContext _db;
    private readonly IStockEngine _stockEngine;
    private readonly IMessenger _messenger;

    public ProductCatalogService(TreadixDbContext db, IStockEngine stockEngine, IMessenger messenger)
    {
        _db = db;
        _stockEngine = stockEngine;
        _messenger = messenger;
    }

    public async Task<PagedResult<ProductCatalogItemDto>> SearchAsync(ProductFilterQuery filter, CancellationToken ct = default)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 500);

        var query = _db.Products.AsNoTracking().AsQueryable();

        if (filter.ActiveOnly.HasValue)
            query = query.Where(p => p.Active == filter.ActiveOnly.Value);
        if (filter.BrandId is > 0)
            query = query.Where(p => p.BrandId == filter.BrandId.Value);
        if (filter.PatternId is > 0)
            query = query.Where(p => p.PatternId == filter.PatternId.Value);
        if (filter.SeasonId is > 0)
            query = query.Where(p => p.SeasonId == filter.SeasonId.Value);
        if (filter.WarehouseId is > 0)
            query = query.Where(p => p.Stocks.Any(s => s.WarehouseId == filter.WarehouseId.Value && s.Quantity > 0));

        if (!string.IsNullOrWhiteSpace(filter.SearchText))
        {
            var term = filter.SearchText.Trim();
            var upper = term.ToUpperInvariant();
            var parsedSize = TireSizeParser.Parse(term);

            if (parsedSize.Ok)
            {
                query = query.Where(p =>
                    (p.Width == parsedSize.Width && p.Radius == parsedSize.Radius && (parsedSize.Height == 0 || p.Height == parsedSize.Height))
                    || p.Code.ToUpper().Contains(upper)
                    || p.Barcodes.Any(b => b.Barcode.Contains(term)));
            }
            else
            {
                query = query.Where(p =>
                    p.Code.ToUpper().Contains(upper)
                    || (p.Brand != null && p.Brand.Name.ToUpper().Contains(upper))
                    || (p.Pattern != null && p.Pattern.Name.ToUpper().Contains(upper))
                    || p.Barcodes.Any(b => b.Barcode.Contains(term)));
            }
        }

        if (filter.InStockOnly)
            query = query.Where(p => p.Stocks.Sum(s => s.Quantity) > 0);
        if (filter.CriticalStockOnly)
            query = query.Where(p => p.Stocks.Sum(s => s.Quantity) <= p.MinimumStock);

        var totalCount = await query.CountAsync(ct);

        var projected = await query
            .OrderBy(p => p.Code)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new
            {
                p.Id,
                p.Code,
                BrandName = p.Brand != null ? p.Brand.Name : "-",
                PatternName = p.Pattern != null ? p.Pattern.Name : "-",
                SeasonName = p.Season != null ? p.Season.Name : "-",
                p.Width,
                p.Height,
                p.Radius,
                p.LoadIndex,
                p.SpeedIndex,
                Dot = p.Dot ?? string.Empty,
                Barcodes = p.Barcodes.Select(b => b.Barcode).ToList(),
                p.PurchasePrice,
                p.WholesalePrice,
                p.SalePrice,
                p.VatRate,
                TotalStock = p.Stocks.Sum(s => s.Quantity),
                p.MinimumStock,
                p.Active
            })
            .ToListAsync(ct);

        var items = projected.Select(p => new ProductCatalogItemDto(
            p.Id, p.Code, p.BrandName, p.PatternName, p.SeasonName,
            TireSizeParser.Format(p.Width, p.Height, p.Radius, p.LoadIndex, p.SpeedIndex),
            p.Dot, p.Barcodes, p.PurchasePrice, p.WholesalePrice, p.SalePrice,
            p.VatRate, p.TotalStock, p.MinimumStock, p.Active)).ToList();

        return new PagedResult<ProductCatalogItemDto>(items, totalCount, page, pageSize);
    }

    public async Task<Product> SaveProductAsync(
        Product product,
        IEnumerable<string>? barcodes = null,
        long? initialWarehouseId = null,
        int initialStockQuantity = 0,
        long actorUserId = 1,
        CancellationToken ct = default)
    {
        product.Code = product.Code.Trim().ToUpperInvariant();
        product.SpeedIndex = (product.SpeedIndex ?? string.Empty).Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(product.Dot))
        {
            var dotParsed = DotCodeParser.Parse(product.Dot);
            if (dotParsed.Ok)
            {
                product.DotWeek = dotParsed.Week;
                product.DotYear = dotParsed.Year;
            }
        }

        await new ProductValidator().ValidateAndThrowAsync(product, ct);

        var isNew = product.Id == 0;
        if (isNew)
        {
            product.CreatedAt = product.UpdatedAt = DateTimeOffset.UtcNow;
            _db.Products.Add(product);
            await _db.SaveChangesAsync(ct);
        }
        else
        {
            var existing = await _db.Products.Include(p => p.Barcodes).FirstOrDefaultAsync(p => p.Id == product.Id, ct)
                ?? throw new InvalidOperationException($"Ürün #{product.Id} bulunamadı.");

            existing.Code = product.Code;
            existing.BrandId = product.BrandId;
            existing.PatternId = product.PatternId;
            existing.SeasonId = product.SeasonId;
            existing.Width = product.Width;
            existing.Height = product.Height;
            existing.Radius = product.Radius;
            existing.LoadIndex = product.LoadIndex;
            existing.SpeedIndex = product.SpeedIndex;
            existing.Dot = product.Dot;
            existing.DotWeek = product.DotWeek;
            existing.DotYear = product.DotYear;
            existing.RunFlat = product.RunFlat;
            existing.Xl = product.Xl;
            existing.TlTt = product.TlTt;
            existing.ProductionCountry = product.ProductionCountry;
            existing.PurchasePrice = product.PurchasePrice;
            existing.WholesalePrice = product.WholesalePrice;
            existing.SalePrice = product.SalePrice;
            existing.VatRate = product.VatRate;
            existing.MinimumStock = product.MinimumStock;
            existing.Active = product.Active;
            existing.UpdatedAt = DateTimeOffset.UtcNow;
            product = existing;
            await _db.SaveChangesAsync(ct);
        }

        if (barcodes is not null)
        {
            var cleanBarcodes = barcodes.Select(b => b.Trim()).Where(b => !string.IsNullOrEmpty(b)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var existingBarcodes = await _db.ProductBarcodes.Where(b => b.ProductId == product.Id).ToListAsync(ct);
            _db.ProductBarcodes.RemoveRange(existingBarcodes);
            foreach (var bc in cleanBarcodes)
            {
                _db.ProductBarcodes.Add(new ProductBarcode { ProductId = product.Id, Barcode = bc });
            }
            await _db.SaveChangesAsync(ct);
        }

        if (isNew && initialWarehouseId is > 0 && initialStockQuantity > 0)
        {
            await _stockEngine.ApplyMovementAsync(
                product.Id, initialWarehouseId.Value, actorUserId,
                StockMovementType.Purchase, initialStockQuantity,
                "Ürün açılış stoğu", ct: ct);
        }

        if (isNew)
            _messenger.Send(new ProductCreatedEvent(product.Id, product.Code, actorUserId, DateTimeOffset.UtcNow));
        else
            _messenger.Send(new ProductUpdatedEvent(product.Id, product.Code, actorUserId, DateTimeOffset.UtcNow));

        return product;
    }

    public async Task<ProductAnalyticsSummaryDto> GetAnalyticsAsync(long productId, CancellationToken ct = default)
    {
        var product = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == productId, ct)
            ?? throw new InvalidOperationException($"Ürün #{productId} bulunamadı.");

        var breakdown = await _db.Stocks.AsNoTracking()
            .Include(s => s.Warehouse)
            .Where(s => s.ProductId == productId)
            .Select(s => new ProductWarehouseStockDto(s.WarehouseId, s.Warehouse != null ? s.Warehouse.Name : "-", s.Quantity))
            .ToListAsync(ct);

        var totalStock = breakdown.Sum(b => b.Quantity);
        var totalValue = decimal.Round(totalStock * product.PurchasePrice, 2, MidpointRounding.AwayFromZero);

        var totalSold = await _db.SaleItems.AsNoTracking()
            .Where(i => i.ProductId == productId && i.Sale != null && i.Sale.Status == DocumentStatus.Confirmed)
            .SumAsync(i => (int?)i.Quantity, ct) ?? 0;

        var recent = await _db.StockMovements.AsNoTracking()
            .Include(m => m.Warehouse)
            .Include(m => m.User)
            .Where(m => m.ProductId == productId)
            .OrderByDescending(m => m.MovedAt)
            .Take(20)
            .ToListAsync(ct);

        return new ProductAnalyticsSummaryDto(
            productId, totalStock, totalValue, totalSold,
            recent.FirstOrDefault()?.MovedAt, breakdown, recent);
    }

    public async Task<Product?> GetByIdAsync(long productId, CancellationToken ct = default) =>
        await _db.Products.AsNoTracking()
            .Include(p => p.Brand)
            .Include(p => p.Pattern)
            .Include(p => p.Season)
            .Include(p => p.Barcodes)
            .FirstOrDefaultAsync(p => p.Id == productId, ct);

    public async Task<bool> DeleteOrDeactivateAsync(long productId, long actorUserId, CancellationToken ct = default)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId, ct)
            ?? throw new InvalidOperationException($"Ürün #{productId} bulunamadı.");

        var hasHistory = await _db.StockMovements.AsNoTracking().AnyAsync(m => m.ProductId == productId, ct)
            || await _db.SaleItems.AsNoTracking().AnyAsync(i => i.ProductId == productId, ct)
            || await _db.PurchaseOrderItems.AsNoTracking().AnyAsync(i => i.ProductId == productId, ct);

        if (hasHistory)
        {
            product.Active = false;
            product.UpdatedAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync(ct);
            _messenger.Send(new ProductUpdatedEvent(product.Id, product.Code, actorUserId, DateTimeOffset.UtcNow));
            return false; // Pasife alındı
        }

        _db.Products.Remove(product);
        await _db.SaveChangesAsync(ct);
        return true; // Kalıcı silindi
    }
}
