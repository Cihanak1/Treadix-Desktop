using Microsoft.EntityFrameworkCore;
using Treadix.Domain.Entities;
using Treadix.Domain.Enums;
using Treadix.Domain.Time;

namespace Treadix.Infrastructure.Database;

public sealed class DatabaseBootstrapper
{
    private readonly TreadixDbContext _db;

    public DatabaseBootstrapper(TreadixDbContext db)
    {
        _db = db;
    }

    public async Task InitializeAsync(bool seedDemoData = false, CancellationToken ct = default)
    {
        await _db.Database.EnsureCreatedAsync(ct);

        if (!await _db.Roles.AnyAsync(ct))
        {
            _db.Roles.AddRange(
                new Role { Name = "Admin", Description = "Sistem Yöneticisi" },
                new Role { Name = "Manager", Description = "Depo / Şube Yöneticisi" },
                new Role { Name = "User", Description = "Operasyon Kullanıcısı" });
            await _db.SaveChangesAsync(ct);
        }

        if (!await _db.Permissions.AnyAsync(ct))
        {
            var perms = new[]
            {
                new Permission { Code = "Admin.*", Name = "Tam Yönetim", Category = "System" },
                new Permission { Code = "Stock.*", Name = "Stok ve Ürün Yönetimi", Category = "Inventory" },
                new Permission { Code = "Purchase.*", Name = "Satın Alma İşlemleri", Category = "Operations" },
                new Permission { Code = "Sales.*", Name = "Satış İşlemleri", Category = "Operations" },
                new Permission { Code = "Warehouse.*", Name = "Transfer ve Sayım", Category = "Warehouse" }
            };
            _db.Permissions.AddRange(perms);
            await _db.SaveChangesAsync(ct);

            var adminRole = await _db.Roles.FirstAsync(r => r.Name == "Admin", ct);
            foreach (var p in perms)
            {
                _db.RolePermissions.Add(new RolePermission { RoleId = adminRole.Id, PermissionId = p.Id });
            }
            await _db.SaveChangesAsync(ct);
        }

        if (!await _db.Users.AnyAsync(ct))
        {
            var adminRole = await _db.Roles.FirstAsync(r => r.Name == "Admin", ct);
            // Verified legacy-compatible PBKDF2-HMAC-SHA256 hash for initial 'admin' setup account
            _db.Users.Add(new User
            {
                RoleId = adminRole.Id,
                Username = "admin",
                Email = "admin@treadix.com",
                PasswordHash = "7bb8c5501817d8542a84e13497c4b45832e768a9dc21383f8dd527f36c0b75d9",
                PasswordSalt = "00112233445566778899aabbccddeeff",
                FullName = "Sistem Yöneticisi",
                Active = true,
                ForcePasswordChange = false
            });
            await _db.SaveChangesAsync(ct);
        }

        if (seedDemoData && !await _db.Brands.AnyAsync(ct))
        {
            await SeedDemoDatasetAsync(ct);
        }
    }

    private async Task SeedDemoDatasetAsync(CancellationToken ct)
    {
        var yaz = new Season { Name = "Yaz" };
        var kis = new Season { Name = "Kış" };
        var dort = new Season { Name = "Dört Mevsim" };
        _db.Seasons.AddRange(yaz, kis, dort);

        var lassa = new Brand { Name = "LASSA", Active = true };
        var petlas = new Brand { Name = "PETLAS", Active = true };
        var michelin = new Brand { Name = "MICHELIN", Active = true };
        var bridgestone = new Brand { Name = "BRIDGESTONE", Active = true };
        var continental = new Brand { Name = "CONTINENTAL", Active = true };
        _db.Brands.AddRange(lassa, petlas, michelin, bridgestone, continental);

        var wMerkez = new Warehouse { Name = "Merkez Depo", Code = "WH-MERKEZ", Address = "Organize Sanayi Bölgesi 1. Cad. No:14", IsDefault = true, Active = true };
        var wAdana = new Warehouse { Name = "Adana Şube Depo", Code = "WH-ADANA", Address = "Adana Oto Sanayi Sitesi No:12", Active = true };
        var wMersin = new Warehouse { Name = "Mersin Lojistik", Code = "WH-MERSIN", Address = "Mersin Serbest Bölge Yolu No:45", Active = true };
        _db.Warehouses.AddRange(wMerkez, wAdana, wMersin);

        _db.Suppliers.AddRange(
            new Supplier { Code = "TED-001", Name = "Brisa Bridgestone Sabancı A.Ş.", TaxNumber = "18700123456", TaxOffice = "Kocaeli", Phone = "0262 316 4000", Email = "siparis@brisa.com.tr", Address = "İzmit / Kocaeli", Active = true },
            new Supplier { Code = "TED-002", Name = "Petlas Lastik Sanayi A.Ş.", TaxNumber = "72900456789", TaxOffice = "Kırşehir", Phone = "0386 252 6000", Email = "satis@petlas.com.tr", Address = "Kırşehir", Active = true },
            new Supplier { Code = "TED-003", Name = "Michelin Türkiye Tic. Ltd.", TaxNumber = "62100789123", TaxOffice = "Büyük Mükellefler", Phone = "0212 319 5000", Email = "bayi@michelin.com.tr", Address = "İstanbul", Active = true });

        _db.Customers.AddRange(
            new Customer { Code = "MUS-001", Name = "Akalın Otomotiv & Filo A.Ş.", TaxNumber = "11223344556", TaxOffice = "Seyhan", Phone = "0322 455 1020", Email = "satinalma@akalinoto.com.tr", Address = "Adana", Balance = 14850.00m, Active = true },
            new Customer { Code = "MUS-002", Name = "Yılmaz Lojistik Nakliyat Ltd.", TaxNumber = "22334455667", TaxOffice = "Akdeniz", Phone = "0324 238 8090", Email = "filo@yilmazlojistik.com.tr", Address = "Mersin", Balance = 0m, Active = true },
            new Customer { Code = "MUS-003", Name = "Güneş Perakende Lastik Servisi", TaxNumber = "33445566778", TaxOffice = "Çukurova", Phone = "0532 410 9988", Email = "info@guneslastik.com", Address = "Adana", Balance = 4200.00m, Active = true });

        await _db.SaveChangesAsync(ct);

        var pIce2 = new Pattern { BrandId = lassa.Id, SeasonId = kis.Id, Name = "ICEWAYS 2", Active = true };
        var pDrive = new Pattern { BrandId = lassa.Id, SeasonId = yaz.Id, Name = "DRIVEWAYS", Active = true };
        var pPt741 = new Pattern { BrandId = petlas.Id, SeasonId = yaz.Id, Name = "VELOX SPORT PT741", Active = true };
        var pPrimacy = new Pattern { BrandId = michelin.Id, SeasonId = yaz.Id, Name = "PRIMACY 4+", Active = true };
        var pTuranza = new Pattern { BrandId = bridgestone.Id, SeasonId = yaz.Id, Name = "TURANZA T005", Active = true };
        var pTs870 = new Pattern { BrandId = continental.Id, SeasonId = kis.Id, Name = "WINTERCONTACT TS 870", Active = true };
        _db.Patterns.AddRange(pIce2, pDrive, pPt741, pPrimacy, pTuranza, pTs870);
        await _db.SaveChangesAsync(ct);

        var products = new[]
        {
            new Product { Code = "LAS-2055516-ICE2", BrandId = lassa.Id, PatternId = pIce2.Id, SeasonId = kis.Id, Width = 205, Height = 55, Radius = 16m, LoadIndex = 91, SpeedIndex = "H", DotWeek = 38, DotYear = 2025, Dot = "3825", TlTt = "TL", ProductionCountry = "Türkiye", VehicleType = "Binek", PurchasePrice = 2150m, WholesalePrice = 2480m, SalePrice = 2850m, VatRate = 20, MinimumStock = 8 },
            new Product { Code = "LAS-2155517-DRW", BrandId = lassa.Id, PatternId = pDrive.Id, SeasonId = yaz.Id, Width = 215, Height = 55, Radius = 17m, LoadIndex = 94, SpeedIndex = "W", DotWeek = 12, DotYear = 2026, Dot = "1226", TlTt = "TL", ProductionCountry = "Türkiye", VehicleType = "Binek", PurchasePrice = 2550m, WholesalePrice = 2900m, SalePrice = 3350m, VatRate = 20, MinimumStock = 6 },
            new Product { Code = "PET-1956515-PT741", BrandId = petlas.Id, PatternId = pPt741.Id, SeasonId = yaz.Id, Width = 195, Height = 65, Radius = 15m, LoadIndex = 91, SpeedIndex = "V", DotWeek = 18, DotYear = 2026, Dot = "1826", TlTt = "TL", ProductionCountry = "Türkiye", VehicleType = "Binek", PurchasePrice = 1680m, WholesalePrice = 1950m, SalePrice = 2290m, VatRate = 20, MinimumStock = 10 },
            new Product { Code = "MCH-2055516-P4P", BrandId = michelin.Id, PatternId = pPrimacy.Id, SeasonId = yaz.Id, Width = 205, Height = 55, Radius = 16m, LoadIndex = 91, SpeedIndex = "V", DotWeek = 08, DotYear = 2026, Dot = "0826", TlTt = "TL", ProductionCountry = "Almanya", VehicleType = "Binek", PurchasePrice = 3250m, WholesalePrice = 3650m, SalePrice = 4150m, VatRate = 20, MinimumStock = 8 },
            new Product { Code = "BRD-2254517-T005", BrandId = bridgestone.Id, PatternId = pTuranza.Id, SeasonId = yaz.Id, Width = 225, Height = 45, Radius = 17m, LoadIndex = 94, SpeedIndex = "Y", DotWeek = 14, DotYear = 2026, Dot = "1426", RunFlat = true, Xl = true, TlTt = "TL", ProductionCountry = "Japonya", VehicleType = "Binek", PurchasePrice = 3900m, WholesalePrice = 4450m, SalePrice = 4990m, VatRate = 20, MinimumStock = 6 },
            new Product { Code = "CON-2055516-TS870", BrandId = continental.Id, PatternId = pTs870.Id, SeasonId = kis.Id, Width = 205, Height = 55, Radius = 16m, LoadIndex = 91, SpeedIndex = "H", DotWeek = 42, DotYear = 2025, Dot = "4225", Xl = true, TlTt = "TL", ProductionCountry = "Almanya", VehicleType = "Binek", PurchasePrice = 3450m, WholesalePrice = 3890m, SalePrice = 4420m, VatRate = 20, MinimumStock = 8 }
        };
        _db.Products.AddRange(products);
        await _db.SaveChangesAsync(ct);

        for (var i = 0; i < products.Length; i++)
        {
            _db.ProductBarcodes.Add(new ProductBarcode
            {
                ProductId = products[i].Id,
                Barcode = $"86900001000{i + 1:00}"
            });
        }

        var adminUser = await _db.Users.FirstAsync(ct);
        var initialStocks = new (Product p, Warehouse w, int qty)[]
        {
            (products[0], wMerkez, 32), (products[0], wAdana, 12),
            (products[1], wMerkez, 24), (products[1], wMersin, 4),  // Kritik
            (products[2], wMerkez, 48), (products[2], wAdana, 2),   // Kritik
            (products[3], wMerkez, 40), (products[3], wMersin, 16),
            (products[4], wMerkez, 3),                              // Kritik
            (products[5], wMerkez, 2), (products[5], wAdana, 1)     // Kritik
        };

        foreach (var (p, w, qty) in initialStocks)
        {
            _db.Stocks.Add(new Stock { ProductId = p.Id, WarehouseId = w.Id, Quantity = qty });
            _db.StockMovements.Add(new StockMovement
            {
                ProductId = p.Id,
                WarehouseId = w.Id,
                UserId = adminUser.Id,
                MovementType = StockMovementType.Purchase,
                Quantity = qty,
                Note = "Başlangıç envanter girişi"
            });
        }

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = adminUser.Id,
            Username = adminUser.Username,
            Category = "System",
            Action = "SeedCompleted",
            Module = "Bootstrap",
            AffectedTable = "products",
            NewValuesJson = "{\"products\":6,\"warehouses\":3}"
        });

        await _db.SaveChangesAsync(ct);

        // Synthetic academic presentation operations across last 5 days for realistic Dashboard & Operations views
        var customers = await _db.Customers.OrderBy(c => c.Id).ToListAsync(ct);
        var suppliers = await _db.Suppliers.OrderBy(s => s.Id).ToListAsync(ct);
        var now = DateTimeOffset.UtcNow;

        _db.PurchaseOrders.AddRange(
            new PurchaseOrder
            {
                SupplierId = suppliers[0].Id,
                UserId = adminUser.Id,
                WarehouseId = wMerkez.Id,
                Status = DocumentStatus.Confirmed,
                OrderedAt = now.AddDays(-3),
                ReceivedAt = now.AddDays(-3),
                Note = "Demo sezon öncesi stok tedariği",
                Items =
                [
                    new PurchaseOrderItem { ProductId = products[0].Id, Quantity = 20, UnitPrice = 2150m, DiscountRate = 5m, VatRate = 20 },
                    new PurchaseOrderItem { ProductId = products[1].Id, Quantity = 12, UnitPrice = 2550m, DiscountRate = 0m, VatRate = 20 }
                ]
            },
            new PurchaseOrder
            {
                SupplierId = suppliers[1].Id,
                UserId = adminUser.Id,
                WarehouseId = wAdana.Id,
                Status = DocumentStatus.Pending,
                OrderedAt = now.AddDays(-1),
                Note = "Demo onay bekleyen tedarik siparişi",
                Items =
                [
                    new PurchaseOrderItem { ProductId = products[2].Id, Quantity = 16, UnitPrice = 1680m, DiscountRate = 3m, VatRate = 20 }
                ]
            });

        _db.Sales.AddRange(
            new Sale
            {
                CustomerId = customers[0].Id,
                UserId = adminUser.Id,
                WarehouseId = wMerkez.Id,
                Status = DocumentStatus.Confirmed,
                SoldAt = now.AddDays(-2),
                Note = "Demo filo kış lastiği satışı",
                Items =
                [
                    new SaleItem { ProductId = products[0].Id, Quantity = 8, UnitPrice = 2850m, DiscountRate = 5m, VatRate = 20 }
                ]
            },
            new Sale
            {
                CustomerId = customers[1].Id,
                UserId = adminUser.Id,
                WarehouseId = wMerkez.Id,
                Status = DocumentStatus.Confirmed,
                SoldAt = DateRangeHelper.GetLocalDayRange(now).FromUtcInclusive is var todayStart && (now - todayStart) > TimeSpan.FromHours(2)
                    ? now.AddHours(-2)
                    : todayStart.AddSeconds(Math.Max(1, (int)(now - todayStart).TotalSeconds / 2)),
                Note = "Demo günlük perakende/filo satışı",
                Items =
                [
                    new SaleItem { ProductId = products[3].Id, Quantity = 4, UnitPrice = 4150m, DiscountRate = 0m, VatRate = 20 },
                    new SaleItem { ProductId = products[2].Id, Quantity = 4, UnitPrice = 2290m, DiscountRate = 2m, VatRate = 20 }
                ]
            });

        _db.Transfers.Add(new Transfer
        {
            SourceWarehouseId = wMerkez.Id,
            DestinationWarehouseId = wAdana.Id,
            UserId = adminUser.Id,
            Status = DocumentStatus.Confirmed,
            TransferredAt = now.AddDays(-1),
            Note = "Demo şube stok sevkiyatı",
            Items = [new TransferItem { ProductId = products[0].Id, Quantity = 8 }]
        });

        _db.InventoryCounts.Add(new InventoryCount
        {
            WarehouseId = wMerkez.Id,
            UserId = adminUser.Id,
            Status = DocumentStatus.Confirmed,
            CountedAt = now.AddDays(-1),
            Note = "Demo dönem sonu fiziksel sayımı",
            Items =
            [
                new InventoryCountItem { ProductId = products[0].Id, CurrentQuantity = 32, CountedQuantity = 32 },
                new InventoryCountItem { ProductId = products[4].Id, CurrentQuantity = 3, CountedQuantity = 3 }
            ]
        });

        await _db.SaveChangesAsync(ct);
    }
}
