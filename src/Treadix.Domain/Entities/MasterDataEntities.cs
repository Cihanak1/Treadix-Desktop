namespace Treadix.Domain.Entities;

public sealed class Brand : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public bool Active { get; set; } = true;
}

public sealed class Season : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
}

public sealed class Pattern : AuditableEntity
{
    public long BrandId { get; set; }
    public Brand? Brand { get; set; }
    public long SeasonId { get; set; }
    public Season? Season { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool Active { get; set; } = true;
}

public sealed class Warehouse : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Address { get; set; }
    public bool IsDefault { get; set; }
    public bool Active { get; set; } = true;
}

public sealed class Supplier : AuditableEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? ContactPerson { get; set; }
    public string TaxNumber { get; set; } = string.Empty;
    public string? TaxOffice { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public bool Active { get; set; } = true;
}

public sealed class Customer : AuditableEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string TaxNumber { get; set; } = string.Empty;
    public string? TaxOffice { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public decimal Balance { get; set; }
    public bool Active { get; set; } = true;
}

public sealed class Product : AuditableEntity
{
    public string Code { get; set; } = string.Empty;
    public long BrandId { get; set; }
    public Brand? Brand { get; set; }
    public long PatternId { get; set; }
    public Pattern? Pattern { get; set; }
    public long SeasonId { get; set; }
    public Season? Season { get; set; }

    public int Width { get; set; }
    public int Height { get; set; }
    public decimal Radius { get; set; }
    public int LoadIndex { get; set; }
    public string SpeedIndex { get; set; } = string.Empty;
    public int DotWeek { get; set; }
    public int DotYear { get; set; }
    public string? Dot { get; set; }

    public bool RunFlat { get; set; }
    public bool Xl { get; set; }
    public string TlTt { get; set; } = "TL";
    public string? ProductionCountry { get; set; }
    public string? VehicleType { get; set; }
    public string? UsageType { get; set; }
    public string? SidewallType { get; set; }
    public string? CarcassStructure { get; set; }

    public decimal PurchasePrice { get; set; }
    public decimal WholesalePrice { get; set; }
    public decimal SalePrice { get; set; }
    public int VatRate { get; set; } = 20;
    public int MinimumStock { get; set; }
    public string? QrCode { get; set; }
    public bool Active { get; set; } = true;

    public ICollection<ProductBarcode> Barcodes { get; set; } = new List<ProductBarcode>();
    public ICollection<Stock> Stocks { get; set; } = new List<Stock>();
}

public sealed class ProductBarcode : AuditableEntity
{
    public long ProductId { get; set; }
    public Product? Product { get; set; }
    public string Barcode { get; set; } = string.Empty;
}
