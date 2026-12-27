using Microsoft.EntityFrameworkCore;
using Treadix.Domain.Entities;
using Treadix.Domain.Enums;
using Treadix.Domain.Finance;
using Treadix.Domain.Time;
using Treadix.Infrastructure.Services;

namespace Treadix.Infrastructure.Database;

/// <summary>
/// Akademik sunum ve görsel kalite için 120 ürün, 12 marka, 4 depo, 30 müşteri, 15 tedarikçi,
/// son 90 güne dağıtılmış 260 satış, 85 alış, 32 transfer, 16 sayım, tahsilat ve ödeme kayıtları üretir.
/// Tamamen sentetik ve tekrar çalıştırılabilir (idempotent) yapıdadır.
/// </summary>
public sealed class AcademicDemoSeeder
{
    private readonly TreadixDbContext _db;

    public AcademicDemoSeeder(TreadixDbContext db)
    {
        _db = db;
    }

    public async Task SeedRichAcademicDatasetAsync(CancellationToken ct = default)
    {
        await new DatabaseBootstrapper(_db).InitializeAsync(seedDemoData: false, ct);

        // Idempotent koruma: Zaten zengin veri kümesi yüklendiyse tekrar üretme
        if (await _db.Products.CountAsync(ct) >= 100)
            return;

        var rng = new Random(20261223); // Deterministik, tutarlı akademik veri
        var now = DateTimeOffset.UtcNow;

        // 1. Ek Roller & Kullanıcılar
        var roles = await _db.Roles.ToListAsync(ct);
        var adminRole = roles.First(r => r.Name == "Admin");
        var managerRole = roles.First(r => r.Name == "Manager");
        var userRole = roles.First(r => r.Name == "User");

        var perms = await _db.Permissions.ToListAsync(ct);
        foreach (var p in perms.Where(x => x.Code != "Admin.*"))
        {
            if (!await _db.RolePermissions.AnyAsync(rp => rp.RoleId == managerRole.Id && rp.PermissionId == p.Id, ct))
                _db.RolePermissions.Add(new RolePermission { RoleId = managerRole.Id, PermissionId = p.Id });
        }
        var salesPerm = perms.FirstOrDefault(x => x.Code == "Sales.*");
        var stockPerm = perms.FirstOrDefault(x => x.Code == "Stock.*");
        if (salesPerm is not null && !await _db.RolePermissions.AnyAsync(rp => rp.RoleId == userRole.Id && rp.PermissionId == salesPerm.Id, ct))
            _db.RolePermissions.Add(new RolePermission { RoleId = userRole.Id, PermissionId = salesPerm.Id });
        if (stockPerm is not null && !await _db.RolePermissions.AnyAsync(rp => rp.RoleId == userRole.Id && rp.PermissionId == stockPerm.Id, ct))
            _db.RolePermissions.Add(new RolePermission { RoleId = userRole.Id, PermissionId = stockPerm.Id });

        var demoUsers = new (string u, string full, string mail, long roleId)[]
        {
            ("depo.mudur", "Mehmet Kaya", "mehmet.kaya@treadix-demo.local", managerRole.Id),
            ("satis.uzman", "Ayşe Demir", "ayse.demir@treadix-demo.local", userRole.Id),
            ("kasiyer.merkez", "Emre Yıldız", "emre.yildiz@treadix-demo.local", userRole.Id)
        };
        foreach (var (u, full, mail, rId) in demoUsers)
        {
            if (!await _db.Users.AnyAsync(x => x.Username == u, ct))
            {
                _db.Users.Add(new User
                {
                    RoleId = rId,
                    Username = u,
                    Email = mail,
                    FullName = full,
                    PasswordHash = "7bb8c5501817d8542a84e13497c4b45832e768a9dc21383f8dd527f36c0b75d9",
                    PasswordSalt = "00112233445566778899aabbccddeeff",
                    Active = true
                });
            }
        }
        await _db.SaveChangesAsync(ct);

        var adminUser = await _db.Users.FirstAsync(u => u.Username == "admin", ct);
        var allUsers = await _db.Users.ToListAsync(ct);

        // 2. Mevsimler (3), Markalar (12), Depolar (4)
        var seasonNames = new[] { "Yaz", "Kış", "Dört Mevsim" };
        foreach (var sn in seasonNames)
        {
            if (!await _db.Seasons.AnyAsync(s => s.Name == sn, ct))
                _db.Seasons.Add(new Season { Name = sn });
        }

        var brandNames = new[]
        {
            "LASSA", "PETLAS", "MICHELIN", "BRIDGESTONE", "CONTINENTAL", "PIRELLI",
            "GOODYEAR", "HANKOOK", "YOKOHAMA", "FALKEN", "DUNLOP", "KUMHO"
        };
        foreach (var bn in brandNames)
        {
            if (!await _db.Brands.AnyAsync(b => b.Name == bn, ct))
                _db.Brands.Add(new Brand { Name = bn, Active = true });
        }

        var warehouseDefs = new (string code, string name, string addr, bool def)[]
        {
            ("WH-MERKEZ", "Merkez Depo", "Organize Sanayi Bölgesi 1. Cad. No:14, Elazığ", true),
            ("WH-ADANA", "Adana Şube Depo", "Adana Oto Sanayi Sitesi B Blok No:12", false),
            ("WH-MERSIN", "Mersin Lojistik", "Mersin Serbest Bölge Yolu No:45", false),
            ("WH-GAZIANTEP", "Gaziantep Bölge Depo", "Başpınar OSB 3. Bölge No:28", false)
        };
        foreach (var (code, name, addr, def) in warehouseDefs)
        {
            if (!await _db.Warehouses.AnyAsync(w => w.Code == code, ct))
                _db.Warehouses.Add(new Warehouse { Code = code, Name = name, Address = addr, IsDefault = def, Active = true });
        }
        await _db.SaveChangesAsync(ct);

        var seasons = await _db.Seasons.OrderBy(s => s.Id).ToListAsync(ct);
        var brands = await _db.Brands.OrderBy(b => b.Id).ToListAsync(ct);
        var warehouses = await _db.Warehouses.OrderBy(w => w.Id).ToListAsync(ct);

        // 3. Tedarikçiler (15) & Müşteriler (30)
        var supplierNames = new[]
        {
            "Brisa Bridgestone Sabancı A.Ş.", "Petlas Lastik Sanayi A.Ş.", "Michelin Türkiye Tic. Ltd.",
            "Continental Otomotiv Lastik A.Ş.", "Türk Pirelli Lastikleri A.Ş.", "Goodyear Lastikleri T.A.Ş.",
            "Hankook Lastikleri Türkiye Ltd.", "Yokohama Distribütörlük A.Ş.", "Sumitomo Rubber AKO (Falken)",
            "Anadolu Lastik Tedarik A.Ş.", "Marmara Oto Lastik Dağıtım Ltd.", "Ege Filo Lastik Toptan A.Ş.",
            "Çukurova Kauçuk ve Lastik Ltd.", "Karadeniz Ağır Vasıta Lastik A.Ş.", "Doğu Anadolu Oto Ekipman Ltd."
        };
        for (var i = 0; i < supplierNames.Length; i++)
        {
            var code = $"TED-{i + 1:000}";
            if (!await _db.Suppliers.AnyAsync(s => s.Code == code, ct))
            {
                _db.Suppliers.Add(new Supplier
                {
                    Code = code,
                    Name = supplierNames[i],
                    TaxNumber = $"{18700100000L + i * 11111L}",
                    TaxOffice = i % 2 == 0 ? "Büyük Mükellefler" : "Merkez",
                    Phone = $"0212 {310 + i:000} {4000 + i * 13:0000}",
                    Email = $"tedarik{i + 1}@treadix-demo.local",
                    Address = "Türkiye",
                    Active = true
                });
            }
        }

        var customerPrefixes = new[]
        {
            "Akalın Otomotiv & Filo A.Ş.", "Yılmaz Lojistik Nakliyat Ltd.", "Güneş Perakende Lastik Servisi",
            "Fırat Turizm Taşımacılık A.Ş.", "Harput Nakliyat ve Lojistik Ltd.", "Toros Kargo Dağıtım A.Ş.",
            "Özdemir Filo Kiralama Ltd.", "Karahan Ağır Nakliyat A.Ş.", "Demirbaş Oto Bakım Servisi",
            "Kaya Petrol ve Lastik Merkezi", "Çelik İnşaat Hafriyat Ltd.", "Anadolu Ekspres Kargo A.Ş.",
            "Yıldırım Otomotiv Ticaret Ltd.", "Akdeniz Soğuk Zincir Lojistik", "Seyhan Rent A Car A.Ş.",
            "Mezopotamya Tarım Makineleri", "Palandöken Seyahat A.Ş.", "Ege Konteyner Taşımacılık",
            "Boğaziçi Kurumsal Filo A.Ş.", "Başkent Servis ve Rot Balans", "Mersin Liman Lojistik Ltd.",
            "Gaziantep İhracat Nakliye A.Ş.", "Malatya Kayısı Lojistik Ltd.", "Diyarbakır Filo Bakım Merkezi",
            "Kayseri OSB Taşımacılık A.Ş.", "Konya Tarım Filo Hizmetleri", "Antalya Turizm Transfer Ltd.",
            "Bursa Oto Sanayi Lastik Evi", "İzmir Körfez Nakliyat A.Ş.", "Samsun Karadeniz Lojistik Ltd."
        };
        for (var i = 0; i < customerPrefixes.Length; i++)
        {
            var code = $"MUS-{i + 1:000}";
            if (!await _db.Customers.AnyAsync(c => c.Code == code, ct))
            {
                _db.Customers.Add(new Customer
                {
                    Code = code,
                    Name = customerPrefixes[i],
                    TaxNumber = $"{11223300000L + i * 10203L}",
                    TaxOffice = i % 3 == 0 ? "Hazar" : (i % 3 == 1 ? "Seyhan" : "Akdeniz"),
                    Phone = $"0532 {410 + i:000} {1000 + i * 37:0000}",
                    Email = $"musteri{i + 1}@treadix-demo.local",
                    Address = i % 4 == 0 ? "Elazığ" : (i % 4 == 1 ? "Adana" : (i % 4 == 2 ? "Mersin" : "Gaziantep")),
                    Balance = 0m,
                    Active = true
                });
            }
        }
        await _db.SaveChangesAsync(ct);

        var suppliers = await _db.Suppliers.OrderBy(s => s.Id).ToListAsync(ct);
        var customers = await _db.Customers.OrderBy(c => c.Id).ToListAsync(ct);

        // 4. Desenler ve 120 Gerçekçi Lastik Ürünü
        var patternTemplates = new (string name, int seasonIdx)[]
        {
            ("DRIVEWAYS", 0), ("ICEWAYS 2", 1), ("MULTIWAYS 2", 2),
            ("VELOX SPORT", 0), ("SNOWMASTER", 1), ("ALLSEASON PRO", 2),
            ("PRIMACY 4+", 0), ("ALPIN 6", 1), ("CROSSCLIMATE 2", 2),
            ("TURANZA T005", 0)
        };
        var tireSizes = new (int w, int h, decimal r, int load, string spd, string veh, decimal baseBuy)[]
        {
            (185, 65, 15m, 88, "H", "Binek", 1620m),
            (195, 65, 15m, 91, "V", "Binek", 1740m),
            (205, 55, 16m, 91, "V", "Binek", 2250m),
            (205, 60, 16m, 92, "H", "Binek", 2320m),
            (215, 55, 17m, 94, "W", "Binek", 2790m),
            (225, 45, 17m, 94, "Y", "Binek", 3080m),
            (225, 50, 17m, 98, "W", "Binek", 3290m),
            (225, 55, 18m, 98, "V", "SUV", 3650m),
            (235, 55, 18m, 100, "V", "SUV", 3890m),
            (245, 45, 18m, 100, "Y", "Binek", 4250m),
            (255, 55, 19m, 111, "W", "SUV", 4950m),
            (215, 65, 16m, 109, "R", "Ticari", 2890m)
        };

        var products = new List<Product>(120);
        var barcodeIdx = 1;
        for (var bIdx = 0; bIdx < brands.Count; bIdx++)
        {
            var brand = brands[bIdx];
            var brandPremium = bIdx is 2 or 3 or 4 or 5 ? 1.32m : (bIdx is 6 or 7 ? 1.15m : 1.00m);

            for (var pIdx = 0; pIdx < 10; pIdx++)
            {
                var (pName, sIdx) = patternTemplates[pIdx];
                var fullPatternName = $"{pName} {brand.Name[..3]}";
                var pattern = await _db.Patterns.FirstOrDefaultAsync(x => x.BrandId == brand.Id && x.Name == fullPatternName, ct);
                if (pattern is null)
                {
                    pattern = new Pattern { BrandId = brand.Id, SeasonId = seasons[sIdx].Id, Name = fullPatternName, Active = true };
                    _db.Patterns.Add(pattern);
                    await _db.SaveChangesAsync(ct);
                }

                var sz = tireSizes[(bIdx * 3 + pIdx) % tireSizes.Length];
                var buyPrice = FinancialCalculator.RoundCurrency(sz.baseBuy * brandPremium + rng.Next(-80, 140));
                var wholesale = FinancialCalculator.RoundCurrency(buyPrice * 1.14m);
                var salePrice = FinancialCalculator.RoundCurrency(buyPrice * 1.29m);
                var dotWeek = rng.Next(4, 48);
                var dotYear = dotWeek > 32 ? 2025 : 2026;
                var dotStr = $"{dotWeek:00}{dotYear % 100:00}";
                var sku = $"{brand.Name[..3]}-{sz.w}{sz.h}{(int)sz.r}-{pIdx + 1:00}";

                var prod = new Product
                {
                    Code = sku,
                    BrandId = brand.Id,
                    PatternId = pattern.Id,
                    SeasonId = seasons[sIdx].Id,
                    Width = sz.w,
                    Height = sz.h,
                    Radius = sz.r,
                    LoadIndex = sz.load,
                    SpeedIndex = sz.spd,
                    DotWeek = dotWeek,
                    DotYear = dotYear,
                    Dot = dotStr,
                    RunFlat = sz.r >= 18m && pIdx % 3 == 0,
                    Xl = sz.load >= 94,
                    TlTt = "TL",
                    ProductionCountry = bIdx < 2 ? "Türkiye" : (bIdx % 2 == 0 ? "Almanya" : "Japonya"),
                    VehicleType = sz.veh,
                    PurchasePrice = buyPrice,
                    WholesalePrice = wholesale,
                    SalePrice = salePrice,
                    VatRate = 20,
                    MinimumStock = rng.Next(6, 14),
                    Active = true
                };
                _db.Products.Add(prod);
                products.Add(prod);
            }
        }
        await _db.SaveChangesAsync(ct);

        foreach (var prod in products)
        {
            _db.ProductBarcodes.Add(new ProductBarcode
            {
                ProductId = prod.Id,
                Barcode = $"8699000{barcodeIdx++:00000}"
            });
        }
        await _db.SaveChangesAsync(ct);

        // 5. Başlangıç Stokları (Depo bazlı gerçekçi dağılım + ~12 kritik stok ürünü)
        var stockMap = new Dictionary<(long pId, long wId), Stock>();
        for (var i = 0; i < products.Count; i++)
        {
            var prod = products[i];
            var isCriticalProduct = i < 12; // İlk 12 ürün kasıtlı olarak kritik stokta
            for (var wIdx = 0; wIdx < warehouses.Count; wIdx++)
            {
                var wh = warehouses[wIdx];
                var qty = isCriticalProduct
                    ? (wIdx == 0 ? rng.Next(1, 4) : 0)
                    : (wIdx == 0 ? rng.Next(24, 65) : rng.Next(8, 28));

                if (qty == 0 && wIdx > 0) continue;

                var st = new Stock { ProductId = prod.Id, WarehouseId = wh.Id, Quantity = qty, UpdatedAt = now.AddDays(-89) };
                _db.Stocks.Add(st);
                stockMap[(prod.Id, wh.Id)] = st;

                _db.StockMovements.Add(new StockMovement
                {
                    ProductId = prod.Id,
                    WarehouseId = wh.Id,
                    UserId = adminUser.Id,
                    MovementType = StockMovementType.Purchase,
                    Quantity = qty,
                    Note = "Dönem başı devir stoğu",
                    MovedAt = now.AddDays(-89)
                });
            }
        }
        await _db.SaveChangesAsync(ct);

        // 6. Son 90 Güne Dağıtılmış 85 Alış Belgesi
        for (var i = 0; i < 85; i++)
        {
            var daysAgo = rng.Next(0, 88);
            var orderedAt = now.AddDays(-daysAgo).AddHours(-rng.Next(0, 8));
            var supplier = suppliers[rng.Next(suppliers.Count)];
            var wh = warehouses[rng.Next(warehouses.Count)];
            var status = i < 6 ? DocumentStatus.Pending : DocumentStatus.Confirmed;
            var lineCount = rng.Next(1, 4);
            var picked = products.Skip(12).OrderBy(_ => rng.Next()).Take(lineCount).ToList();

            var po = new PurchaseOrder
            {
                SupplierId = supplier.Id,
                WarehouseId = wh.Id,
                UserId = allUsers[rng.Next(allUsers.Count)].Id,
                Status = status,
                OrderedAt = orderedAt,
                ReceivedAt = status == DocumentStatus.Confirmed ? orderedAt.AddHours(2) : null,
                Note = $"Sezon tedarik siparişi #{i + 1:000}",
                Items = picked.Select(p => new PurchaseOrderItem
                {
                    ProductId = p.Id,
                    Quantity = rng.Next(4, 16),
                    UnitPrice = p.PurchasePrice,
                    DiscountRate = rng.Next(0, 6),
                    VatRate = p.VatRate
                }).ToList()
            };
            _db.PurchaseOrders.Add(po);

            if (status == DocumentStatus.Confirmed)
            {
                foreach (var item in po.Items)
                {
                    if (!stockMap.TryGetValue((item.ProductId, wh.Id), out var st))
                    {
                        st = new Stock { ProductId = item.ProductId, WarehouseId = wh.Id, Quantity = 0, UpdatedAt = orderedAt };
                        _db.Stocks.Add(st);
                        stockMap[(item.ProductId, wh.Id)] = st;
                    }
                    st.Quantity += item.Quantity;
                    st.UpdatedAt = orderedAt;
                }
            }
        }
        await _db.SaveChangesAsync(ct);

        // 7. Son 90 Güne Dağıtılmış 260 Satış Belgesi (Bugün, bu ay ve geçen ay dengeli)
        var todayLocalStart = DateRangeHelper.GetLocalDayRange(now).FromUtcInclusive;
        var secondsSinceLocalMidnight = Math.Max(1, (int)(now - todayLocalStart).TotalSeconds);
        for (var i = 0; i < 260; i++)
        {
            // İlk 8 satış bugüne, sonraki 65 satış bu aya, kalanlar 90 güne dağılsın
            var daysAgo = i < 8 ? 0 : (i < 75 ? rng.Next(1, Math.Max(2, now.Day)) : rng.Next(now.Day, 88));
            var soldAt = daysAgo == 0
                ? todayLocalStart.AddSeconds(rng.Next(0, secondsSinceLocalMidnight))
                : now.AddDays(-daysAgo).AddHours(-rng.Next(0, 7));
            var customer = customers[rng.Next(customers.Count)];
            var wh = warehouses[i % 3 == 0 ? 0 : rng.Next(warehouses.Count)];
            var status = i < 8 ? DocumentStatus.Confirmed : (i < 20 ? DocumentStatus.Pending : (i < 30 ? DocumentStatus.Cancelled : DocumentStatus.Confirmed));
            var lineCount = rng.Next(1, 4);
            var candidates = products.Skip(12).OrderBy(_ => rng.Next()).Take(lineCount).ToList();

            var items = new List<SaleItem>();
            foreach (var p in candidates)
            {
                var qty = rng.Next(2, 6);
                if (status == DocumentStatus.Confirmed)
                {
                    if (!stockMap.TryGetValue((p.Id, wh.Id), out var st) || st.Quantity < qty + 2)
                        continue;
                    st.Quantity -= qty;
                    st.UpdatedAt = soldAt;
                }

                items.Add(new SaleItem
                {
                    ProductId = p.Id,
                    Quantity = qty,
                    UnitPrice = p.SalePrice,
                    DiscountRate = rng.Next(0, 7),
                    VatRate = p.VatRate
                });
            }

            if (items.Count == 0) continue;

            var sale = new Sale
            {
                CustomerId = customer.Id,
                WarehouseId = wh.Id,
                UserId = allUsers[rng.Next(allUsers.Count)].Id,
                Status = status,
                SoldAt = soldAt,
                Note = daysAgo == 0 ? "Günlük filo / perakende satışı" : $"Satış belgesi #{i + 1:000}",
                Items = items
            };
            _db.Sales.Add(sale);

            if (status == DocumentStatus.Confirmed)
            {
                var total = FinancialCalculator.CalculateDocumentTotals(
                    items.Select(x => FinancialCalculator.CalculateLine(x.Quantity, x.UnitPrice, x.DiscountRate, x.VatRate))).GrandTotal;
                customer.Balance = FinancialCalculator.RoundCurrency(customer.Balance + total);
            }
        }
        await _db.SaveChangesAsync(ct);

        // 8. Gerçekçi Müşteri Tahsilatları (Müşteri bakiyelerinin %75-90'ı tahsil edilmiş gibi)
        foreach (var c in customers)
        {
            if (c.Balance <= 0m) continue;
            var collectRatio = rng.Next(65, 95) / 100m;
            var collected = FinancialCalculator.RoundCurrency(c.Balance * collectRatio);
            if (collected <= 0m) continue;

            var oldBal = c.Balance;
            c.Balance = FinancialCalculator.RoundCurrency(c.Balance - collected);
            _db.AuditLogs.Add(new AuditLog
            {
                UserId = adminUser.Id,
                Username = "admin",
                Category = "Finance",
                Action = "CustomerCollection",
                Module = "Customers",
                AffectedTable = "customers",
                AffectedId = c.Id,
                OldValuesJson = $"{{\"balance\":{oldBal}}}",
                NewValuesJson = $"{{\"balance\":{c.Balance},\"collected\":{collected},\"note\":\"Havale/EFT Tahsilatı\"}}",
                Timestamp = now.AddDays(-rng.Next(0, 15))
            });
        }

        // Tedarikçi Ödemeleri
        for (var i = 0; i < 15; i++)
        {
            var sup = suppliers[i];
            var paid = FinancialCalculator.RoundCurrency(rng.Next(25000, 95000));
            _db.AuditLogs.Add(new AuditLog
            {
                UserId = adminUser.Id,
                Username = "admin",
                Category = "Finance",
                Action = "SupplierPayment",
                Module = "Suppliers",
                AffectedTable = "suppliers",
                AffectedId = sup.Id,
                NewValuesJson = $"{{\"paid\":{paid},\"note\":\"Tedarikçi cari ödemesi\"}}",
                Timestamp = now.AddDays(-rng.Next(1, 25))
            });
        }

        // 9. 32 Depo Transferi & 16 Fiziksel Sayım
        for (var i = 0; i < 32; i++)
        {
            var srcWh = warehouses[0];
            var dstWh = warehouses[1 + (i % (warehouses.Count - 1))];
            var prod = products[12 + (i % 60)];
            var tr = new Transfer
            {
                SourceWarehouseId = srcWh.Id,
                DestinationWarehouseId = dstWh.Id,
                UserId = allUsers[rng.Next(allUsers.Count)].Id,
                Status = i < 4 ? DocumentStatus.Pending : DocumentStatus.Confirmed,
                TransferredAt = now.AddDays(-rng.Next(0, 60)),
                Note = $"Şube stok sevkiyatı #{i + 1:00}",
                Items = [new TransferItem { ProductId = prod.Id, Quantity = rng.Next(2, 8) }]
            };
            _db.Transfers.Add(tr);
        }

        for (var i = 0; i < 16; i++)
        {
            var wh = warehouses[i % warehouses.Count];
            var prod = products[i % 40];
            var cur = stockMap.TryGetValue((prod.Id, wh.Id), out var st) ? st.Quantity : 10;
            var delta = i % 3 == 0 ? 0 : (i % 2 == 0 ? 1 : -1);
            _db.InventoryCounts.Add(new InventoryCount
            {
                WarehouseId = wh.Id,
                UserId = allUsers[rng.Next(allUsers.Count)].Id,
                Status = i < 3 ? DocumentStatus.Pending : DocumentStatus.Confirmed,
                CountedAt = now.AddDays(-rng.Next(1, 50)),
                Note = $"Dönemsel raf sayımı #{i + 1:00}",
                Items = [new InventoryCountItem { ProductId = prod.Id, CurrentQuantity = cur, CountedQuantity = Math.Max(0, cur + delta) }]
            });
        }

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = adminUser.Id,
            Username = "admin",
            Category = "System",
            Action = "RichAcademicDemoSeeded",
            Module = "Bootstrap",
            AffectedTable = "products",
            NewValuesJson = "{\"products\":120,\"brands\":12,\"warehouses\":4,\"customers\":30,\"suppliers\":15,\"sales\":260,\"purchases\":85}"
        });

        await _db.SaveChangesAsync(ct);
    }
}
