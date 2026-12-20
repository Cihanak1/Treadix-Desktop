using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Treadix.Application.Contracts;
using Treadix.Domain.Entities;
using Treadix.Domain.Enums;
using Treadix.Domain.Parsing;
using Treadix.Infrastructure.Database;
using Treadix.Infrastructure.Services;
using Treadix.Reporting.Tabular;

namespace Treadix.Reporting.Import;

public sealed class ProductBulkImportService
{
    private readonly TreadixDbContext _db;
    private readonly IStockEngine _stockEngine;
    private readonly TabularExportImportService _tabular;

    public ProductBulkImportService(TreadixDbContext db, IStockEngine stockEngine, TabularExportImportService tabular)
    {
        _db = db;
        _stockEngine = stockEngine;
        _tabular = tabular;
    }

    public async Task<BulkImportReport> ImportFromExcelAsync(string xlsxPath, long actorUserId, CancellationToken ct = default)
    {
        var rows = await _tabular.ReadExcelRowsAsync(xlsxPath, ct);
        return await ProcessRowsAsync(rows, actorUserId, ct);
    }

    public async Task<BulkImportReport> ProcessRowsAsync(IReadOnlyList<Dictionary<string, string>> rows, long actorUserId, CancellationToken ct = default)
    {
        if (rows.Count == 0)
            return new BulkImportReport("Empty", 0, 0, 0, 0, ["Dosyada aktarılacak satır bulunamadı."]);

        var firstKeys = rows[0].Keys.Select(CanonicalKey).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var isQuickStockMode = (firstKeys.Contains("barcode") || firstKeys.Contains("code"))
            && firstKeys.Contains("quantity")
            && !firstKeys.Contains("brand");

        var warehouses = await _db.Warehouses.ToDictionaryAsync(w => w.Name.ToUpperInvariant(), w => w.Id, ct);
        var defaultWarehouseId = (await _db.Warehouses.FirstOrDefaultAsync(w => w.IsDefault, ct) ?? await _db.Warehouses.FirstAsync(ct)).Id;
        var brands = await _db.Brands.ToDictionaryAsync(b => b.Name.ToUpperInvariant(), b => b.Id, ct);
        var seasons = await _db.Seasons.ToDictionaryAsync(s => s.Name.ToUpperInvariant(), s => s.Id, ct);
        var defaultSeasonId = seasons.Values.First();

        var errors = new List<string>();
        var created = 0;
        var updatedStocks = 0;
        var skipped = 0;

        for (var idx = 0; idx < rows.Count; idx++)
        {
            var rowNum = idx + 2;
            var map = rows[idx].ToDictionary(kv => CanonicalKey(kv.Key), kv => kv.Value.Trim(), StringComparer.OrdinalIgnoreCase);

            try
            {
                if (isQuickStockMode)
                {
                    var codeOrBarcode = map.GetValueOrDefault("barcode") ?? map.GetValueOrDefault("code") ?? string.Empty;
                    if (!int.TryParse(map.GetValueOrDefault("quantity"), out var targetQty) || targetQty < 0)
                    {
                        errors.Add($"Satır {rowNum}: Geçersiz miktar.");
                        skipped++;
                        continue;
                    }

                    var product = await _db.Products
                        .Include(p => p.Barcodes)
                        .FirstOrDefaultAsync(p => p.Code == codeOrBarcode.ToUpperInvariant() || p.Barcodes.Any(b => b.Barcode == codeOrBarcode), ct);

                    if (product is null)
                    {
                        errors.Add($"Satır {rowNum}: '{codeOrBarcode}' ürünü bulunamadı.");
                        skipped++;
                        continue;
                    }

                    var whId = ResolveWarehouse(map.GetValueOrDefault("warehouse"), warehouses, defaultWarehouseId);
                    var currentQty = (await _db.Stocks.FirstOrDefaultAsync(s => s.ProductId == product.Id && s.WarehouseId == whId, ct))?.Quantity ?? 0;
                    var delta = targetQty - currentQty;
                    if (delta != 0)
                    {
                        await _stockEngine.ApplyMovementAsync(
                            product.Id, whId, actorUserId,
                            delta > 0 ? StockMovementType.Purchase : StockMovementType.Sale,
                            delta, "Toplu Hızlı Stok Güncelleme", allowNegative: false, ct: ct);
                        updatedStocks++;
                    }
                }
                else
                {
                    var brandName = (map.GetValueOrDefault("brand") ?? string.Empty).ToUpperInvariant();
                    if (string.IsNullOrEmpty(brandName))
                    {
                        errors.Add($"Satır {rowNum}: Marka boş olamaz.");
                        skipped++;
                        continue;
                    }

                    if (!brands.TryGetValue(brandName, out var brandId))
                    {
                        var newBrand = new Brand { Name = brandName, Active = true };
                        _db.Brands.Add(newBrand);
                        await _db.SaveChangesAsync(ct);
                        brandId = newBrand.Id;
                        brands[brandName] = brandId;
                    }

                    var seasonName = (map.GetValueOrDefault("season") ?? "YAZ").ToUpperInvariant();
                    var seasonId = seasons.TryGetValue(seasonName, out var sId) ? sId : defaultSeasonId;

                    var patternName = (map.GetValueOrDefault("pattern") ?? "STANDART").ToUpperInvariant();
                    var pattern = await _db.Patterns.FirstOrDefaultAsync(p => p.BrandId == brandId && p.Name == patternName, ct);
                    if (pattern is null)
                    {
                        pattern = new Pattern { BrandId = brandId, SeasonId = seasonId, Name = patternName, Active = true };
                        _db.Patterns.Add(pattern);
                        await _db.SaveChangesAsync(ct);
                    }

                    var sizeResult = TireSizeParser.Parse(map.GetValueOrDefault("tiresize"));
                    if (!sizeResult.Ok)
                    {
                        errors.Add($"Satır {rowNum}: {sizeResult.ErrorMessage}");
                        skipped++;
                        continue;
                    }

                    var purchasePrice = ParseDecimalTr(map.GetValueOrDefault("purchaseprice"));
                    var salePrice = ParseDecimalTr(map.GetValueOrDefault("saleprice"));
                    var wholesalePrice = map.TryGetValue("wholesaleprice", out var ws) && !string.IsNullOrEmpty(ws)
                        ? ParseDecimalTr(ws)
                        : decimal.Round(purchasePrice * 1.15m, 2, MidpointRounding.AwayFromZero);

                    var code = (map.GetValueOrDefault("code") ?? $"{brandName[..Math.Min(3, brandName.Length)]}-{sizeResult.Width}{sizeResult.Height}{sizeResult.Radius:0}-{rowNum}").ToUpperInvariant();
                    var dotStr = map.GetValueOrDefault("dot") ?? string.Empty;
                    var dotParsed = DotCodeParser.Parse(dotStr);

                    var product = new Product
                    {
                        Code = code,
                        BrandId = brandId,
                        PatternId = pattern.Id,
                        SeasonId = seasonId,
                        Width = sizeResult.Width,
                        Height = sizeResult.Height,
                        Radius = sizeResult.Radius,
                        LoadIndex = sizeResult.LoadIndex,
                        SpeedIndex = sizeResult.SpeedIndex,
                        Dot = dotParsed.Ok ? dotStr : string.Empty,
                        DotWeek = dotParsed.Ok ? dotParsed.Week : 0,
                        DotYear = dotParsed.Ok ? dotParsed.Year : 0,
                        PurchasePrice = purchasePrice,
                        WholesalePrice = wholesalePrice,
                        SalePrice = salePrice,
                        VatRate = 20,
                        MinimumStock = int.TryParse(map.GetValueOrDefault("minstock"), out var ms) ? Math.Max(0, ms) : 0,
                        Active = true
                    };

                    _db.Products.Add(product);
                    await _db.SaveChangesAsync(ct);
                    created++;

                    if (map.TryGetValue("barcode", out var bc) && !string.IsNullOrWhiteSpace(bc))
                    {
                        _db.ProductBarcodes.Add(new ProductBarcode { ProductId = product.Id, Barcode = bc.Trim() });
                        await _db.SaveChangesAsync(ct);
                    }

                    if (int.TryParse(map.GetValueOrDefault("quantity"), out var initQty) && initQty > 0)
                    {
                        var whId = ResolveWarehouse(map.GetValueOrDefault("warehouse"), warehouses, defaultWarehouseId);
                        await _stockEngine.ApplyMovementAsync(product.Id, whId, actorUserId, StockMovementType.Purchase, initQty, "Toplu Ürün İçe Aktarma", ct: ct);
                        updatedStocks++;
                    }
                }
            }
            catch (Exception ex)
            {
                errors.Add($"Satır {rowNum}: {ex.Message}");
                skipped++;
            }
        }

        return new BulkImportReport(
            isQuickStockMode ? "QuickStockUpdate" : "FullProductImport",
            rows.Count, created, updatedStocks, skipped, errors);
    }

    private static long ResolveWarehouse(string? name, Dictionary<string, long> map, long fallbackId) =>
        !string.IsNullOrWhiteSpace(name) && map.TryGetValue(name.Trim().ToUpperInvariant(), out var id) ? id : fallbackId;

    private static decimal ParseDecimalTr(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return 0m;
        var clean = raw.Replace("₺", "").Replace("TL", "").Trim();
        if (decimal.TryParse(clean, NumberStyles.Number, new CultureInfo("tr-TR"), out var tr)) return tr;
        if (decimal.TryParse(clean, NumberStyles.Number, CultureInfo.InvariantCulture, out var inv)) return inv;
        return 0m;
    }

    private static string CanonicalKey(string header)
    {
        var norm = header.Trim().ToLowerInvariant()
            .Replace("ı", "i").Replace("İ", "i").Replace("ğ", "g").Replace("ü", "u")
            .Replace("ş", "s").Replace("ö", "o").Replace("ç", "c")
            .Replace(" ", "").Replace("_", "").Replace("-", "");

        return norm switch
        {
            "kod" or "sku" or "urunkodu" or "code" => "code",
            "marka" or "brand" => "brand",
            "desen" or "pattern" => "pattern",
            "mevsim" or "season" => "season",
            "ebat" or "olcu" or "lastikebadi" or "tiresize" or "size" => "tiresize",
            "barkod" or "barcode" => "barcode",
            "dot" => "dot",
            "alis" or "alisfiyati" or "purchaseprice" => "purchaseprice",
            "toptan" or "toptanfiyati" or "wholesaleprice" => "wholesaleprice",
            "satis" or "satisfiyati" or "perakende" or "saleprice" => "saleprice",
            "depo" or "warehouse" => "warehouse",
            "miktar" or "adet" or "stok" or "quantity" => "quantity",
            "minstok" or "minimumstok" or "minstock" => "minstock",
            _ => norm
        };
    }
}
