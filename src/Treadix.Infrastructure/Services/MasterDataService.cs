using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Treadix.Application.Contracts;
using Treadix.Application.Validation;
using Treadix.Domain.Entities;
using Treadix.Infrastructure.Database;

namespace Treadix.Infrastructure.Services;

public sealed class MasterDataService
{
    private readonly TreadixDbContext _db;

    public MasterDataService(TreadixDbContext db)
    {
        _db = db;
    }

    // ── Brands ───────────────────────────────────────────────────────────
    public async Task<PagedResult<Brand>> GetBrandsAsync(string? search = null, int page = 1, int pageSize = 50, CancellationToken ct = default)
    {
        var query = _db.Brands.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToUpperInvariant();
            query = query.Where(b => b.Name.ToUpper().Contains(term));
        }

        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(b => b.Name).Skip((Math.Max(1, page) - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<Brand>(items, total, Math.Max(1, page), pageSize);
    }

    public async Task<Brand> SaveBrandAsync(Brand brand, CancellationToken ct = default)
    {
        brand.Name = brand.Name.Trim().ToUpperInvariant();
        await new BrandValidator().ValidateAndThrowAsync(brand, ct);

        if (brand.Id == 0)
        {
            brand.CreatedAt = brand.UpdatedAt = DateTimeOffset.UtcNow;
            _db.Brands.Add(brand);
        }
        else
        {
            var existing = await _db.Brands.FindAsync([brand.Id], ct) ?? throw new InvalidOperationException("Marka bulunamadı.");
            existing.Name = brand.Name;
            existing.Active = brand.Active;
            existing.UpdatedAt = DateTimeOffset.UtcNow;
            brand = existing;
        }

        await _db.SaveChangesAsync(ct);
        return brand;
    }

    public async Task DeleteBrandAsync(long id, CancellationToken ct = default)
    {
        var entity = await _db.Brands.FindAsync([id], ct) ?? throw new InvalidOperationException("Marka bulunamadı.");
        _db.Brands.Remove(entity);
        await _db.SaveChangesAsync(ct);
    }

    // ── Seasons ──────────────────────────────────────────────────────────
    public async Task<IReadOnlyList<Season>> GetSeasonsAsync(CancellationToken ct = default) =>
        await _db.Seasons.AsNoTracking().OrderBy(s => s.Name).ToListAsync(ct);

    public async Task<Season> SaveSeasonAsync(Season season, CancellationToken ct = default)
    {
        season.Name = season.Name.Trim();
        await new SeasonValidator().ValidateAndThrowAsync(season, ct);

        if (season.Id == 0)
        {
            season.CreatedAt = season.UpdatedAt = DateTimeOffset.UtcNow;
            _db.Seasons.Add(season);
        }
        else
        {
            var existing = await _db.Seasons.FindAsync([season.Id], ct) ?? throw new InvalidOperationException("Mevsim bulunamadı.");
            existing.Name = season.Name;
            existing.UpdatedAt = DateTimeOffset.UtcNow;
            season = existing;
        }

        await _db.SaveChangesAsync(ct);
        return season;
    }

    // ── Patterns ─────────────────────────────────────────────────────────
    public async Task<IReadOnlyList<Pattern>> GetPatternsAsync(long? brandId = null, CancellationToken ct = default)
    {
        var query = _db.Patterns.AsNoTracking().Include(p => p.Brand).Include(p => p.Season).AsQueryable();
        if (brandId.HasValue && brandId.Value > 0)
        {
            query = query.Where(p => p.BrandId == brandId.Value);
        }
        return await query.OrderBy(p => p.Name).ToListAsync(ct);
    }

    public async Task<Pattern> SavePatternAsync(Pattern pattern, CancellationToken ct = default)
    {
        pattern.Name = pattern.Name.Trim().ToUpperInvariant();
        await new PatternValidator().ValidateAndThrowAsync(pattern, ct);

        if (pattern.Id == 0)
        {
            pattern.CreatedAt = pattern.UpdatedAt = DateTimeOffset.UtcNow;
            _db.Patterns.Add(pattern);
        }
        else
        {
            var existing = await _db.Patterns.FindAsync([pattern.Id], ct) ?? throw new InvalidOperationException("Desen bulunamadı.");
            existing.Name = pattern.Name;
            existing.BrandId = pattern.BrandId;
            existing.SeasonId = pattern.SeasonId;
            existing.Active = pattern.Active;
            existing.UpdatedAt = DateTimeOffset.UtcNow;
            pattern = existing;
        }

        await _db.SaveChangesAsync(ct);
        return pattern;
    }

    // ── Warehouses ───────────────────────────────────────────────────────
    public async Task<IReadOnlyList<Warehouse>> GetWarehousesAsync(CancellationToken ct = default) =>
        await _db.Warehouses.AsNoTracking().OrderBy(w => w.Name).ToListAsync(ct);

    public async Task<Warehouse> SaveWarehouseAsync(Warehouse warehouse, CancellationToken ct = default)
    {
        warehouse.Code = warehouse.Code.Trim().ToUpperInvariant();
        warehouse.Name = warehouse.Name.Trim();
        warehouse.Address = warehouse.Address?.Trim();
        await new WarehouseValidator().ValidateAndThrowAsync(warehouse, ct);

        if (warehouse.IsDefault)
        {
            var others = await _db.Warehouses.Where(w => w.IsDefault && w.Id != warehouse.Id).ToListAsync(ct);
            foreach (var o in others) o.IsDefault = false;
        }

        if (warehouse.Id == 0)
        {
            warehouse.CreatedAt = warehouse.UpdatedAt = DateTimeOffset.UtcNow;
            _db.Warehouses.Add(warehouse);
        }
        else
        {
            var existing = await _db.Warehouses.FindAsync([warehouse.Id], ct) ?? throw new InvalidOperationException("Depo bulunamadı.");
            existing.Code = warehouse.Code;
            existing.Name = warehouse.Name;
            existing.Address = warehouse.Address;
            existing.IsDefault = warehouse.IsDefault;
            existing.Active = warehouse.Active;
            existing.UpdatedAt = DateTimeOffset.UtcNow;
            warehouse = existing;
        }

        await _db.SaveChangesAsync(ct);
        return warehouse;
    }

    // ── Suppliers ────────────────────────────────────────────────────────
    public async Task<PagedResult<Supplier>> GetSuppliersAsync(string? search = null, int page = 1, int pageSize = 50, CancellationToken ct = default)
    {
        var query = _db.Suppliers.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToUpperInvariant();
            query = query.Where(s => s.Name.ToUpper().Contains(term) || s.TaxNumber.Contains(term) || s.Code.ToUpper().Contains(term));
        }

        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(s => s.Name).Skip((Math.Max(1, page) - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<Supplier>(items, total, Math.Max(1, page), pageSize);
    }

    public async Task<Supplier> SaveSupplierAsync(Supplier supplier, CancellationToken ct = default)
    {
        supplier.Code = supplier.Code.Trim().ToUpperInvariant();
        supplier.Name = supplier.Name.Trim();
        supplier.TaxNumber = supplier.TaxNumber.Trim();
        supplier.Email = supplier.Email?.Trim();
        supplier.Phone = supplier.Phone?.Trim();
        supplier.Address = supplier.Address?.Trim();
        await new SupplierValidator().ValidateAndThrowAsync(supplier, ct);

        if (supplier.Id == 0)
        {
            supplier.CreatedAt = supplier.UpdatedAt = DateTimeOffset.UtcNow;
            _db.Suppliers.Add(supplier);
        }
        else
        {
            var existing = await _db.Suppliers.FindAsync([supplier.Id], ct) ?? throw new InvalidOperationException("Tedarikçi bulunamadı.");
            existing.Code = supplier.Code;
            existing.Name = supplier.Name;
            existing.ContactPerson = supplier.ContactPerson?.Trim();
            existing.TaxNumber = supplier.TaxNumber;
            existing.TaxOffice = supplier.TaxOffice?.Trim();
            existing.Phone = supplier.Phone;
            existing.Email = supplier.Email;
            existing.Address = supplier.Address;
            existing.Active = supplier.Active;
            existing.UpdatedAt = DateTimeOffset.UtcNow;
            supplier = existing;
        }

        await _db.SaveChangesAsync(ct);
        return supplier;
    }

    // ── Customers ────────────────────────────────────────────────────────
    public async Task<PagedResult<Customer>> GetCustomersAsync(string? search = null, int page = 1, int pageSize = 50, CancellationToken ct = default)
    {
        var query = _db.Customers.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToUpperInvariant();
            query = query.Where(c => c.Name.ToUpper().Contains(term) || c.TaxNumber.Contains(term) || c.Code.ToUpper().Contains(term));
        }

        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(c => c.Name).Skip((Math.Max(1, page) - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<Customer>(items, total, Math.Max(1, page), pageSize);
    }

    public async Task<Customer> SaveCustomerAsync(Customer customer, CancellationToken ct = default)
    {
        customer.Code = customer.Code.Trim().ToUpperInvariant();
        customer.Name = customer.Name.Trim();
        customer.TaxNumber = customer.TaxNumber.Trim();
        customer.Email = customer.Email?.Trim();
        customer.Phone = customer.Phone?.Trim();
        customer.Address = customer.Address?.Trim();
        await new CustomerValidator().ValidateAndThrowAsync(customer, ct);

        if (customer.Id == 0)
        {
            customer.CreatedAt = customer.UpdatedAt = DateTimeOffset.UtcNow;
            _db.Customers.Add(customer);
        }
        else
        {
            var existing = await _db.Customers.FindAsync([customer.Id], ct) ?? throw new InvalidOperationException("Müşteri bulunamadı.");
            existing.Code = customer.Code;
            existing.Name = customer.Name;
            existing.TaxNumber = customer.TaxNumber;
            existing.TaxOffice = customer.TaxOffice?.Trim();
            existing.Phone = customer.Phone;
            existing.Email = customer.Email;
            existing.Address = customer.Address;
            existing.Active = customer.Active;
            existing.UpdatedAt = DateTimeOffset.UtcNow;
            customer = existing;
        }

        await _db.SaveChangesAsync(ct);
        return customer;
    }
}
