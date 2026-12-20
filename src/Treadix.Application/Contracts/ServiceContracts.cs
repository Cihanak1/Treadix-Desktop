using Treadix.Domain.Entities;
using Treadix.Domain.Enums;

namespace Treadix.Application.Contracts;

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize)
{
    public int TotalPages => PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling((double)TotalCount / PageSize));
}

public sealed record ProductFilterQuery(
    string? SearchText = null,
    long? BrandId = null,
    long? PatternId = null,
    long? SeasonId = null,
    long? WarehouseId = null,
    bool? ActiveOnly = true,
    bool CriticalStockOnly = false,
    bool InStockOnly = false,
    int Page = 1,
    int PageSize = 50);

public sealed record ProductCatalogItemDto(
    long Id,
    string Code,
    string BrandName,
    string PatternName,
    string SeasonName,
    string TireSize,
    string Dot,
    IReadOnlyList<string> Barcodes,
    decimal PurchasePrice,
    decimal WholesalePrice,
    decimal SalePrice,
    int VatRate,
    int TotalStock,
    int MinimumStock,
    bool Active);

public sealed record ProductWarehouseStockDto(long WarehouseId, string WarehouseName, int Quantity);

public sealed record ProductAnalyticsSummaryDto(
    long ProductId,
    int TotalStock,
    decimal TotalStockValue,
    int TotalSoldQuantity,
    DateTimeOffset? LastMovementAt,
    IReadOnlyList<ProductWarehouseStockDto> WarehouseBreakdown,
    IReadOnlyList<StockMovement> RecentMovements);

public sealed record UserSessionDto(
    long UserId,
    string Username,
    string FullName,
    string RoleName,
    IReadOnlySet<string> Permissions);

public sealed record AuthResult(bool Success, UserSessionDto? Session = null, string? ErrorMessage = null);

public sealed record BulkImportReport(
    string Mode,
    int TotalRows,
    int CreatedProducts,
    int UpdatedStocks,
    int SkippedRows,
    IReadOnlyList<string> Errors);
