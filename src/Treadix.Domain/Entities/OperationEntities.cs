using Treadix.Domain.Enums;

namespace Treadix.Domain.Entities;

public sealed class Stock
{
    public long Id { get; set; }
    public long ProductId { get; set; }
    public Product? Product { get; set; }
    public long WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }
    public int Quantity { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class PurchaseOrder : AuditableEntity
{
    public long SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public long UserId { get; set; }
    public User? User { get; set; }
    public long WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }
    public DocumentStatus Status { get; set; } = DocumentStatus.Pending;
    public string? Note { get; set; }
    public DateTimeOffset OrderedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ReceivedAt { get; set; }
    public ICollection<PurchaseOrderItem> Items { get; set; } = new List<PurchaseOrderItem>();
}

public sealed class PurchaseOrderItem : AuditableEntity
{
    public long PurchaseOrderId { get; set; }
    public PurchaseOrder? PurchaseOrder { get; set; }
    public long ProductId { get; set; }
    public Product? Product { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountRate { get; set; }
    public int VatRate { get; set; } = 20;
}

public sealed class Sale : AuditableEntity
{
    public long? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public long UserId { get; set; }
    public User? User { get; set; }
    public long WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }
    public DocumentStatus Status { get; set; } = DocumentStatus.Pending;
    public string? Note { get; set; }
    public DateTimeOffset SoldAt { get; set; } = DateTimeOffset.UtcNow;
    public ICollection<SaleItem> Items { get; set; } = new List<SaleItem>();
}

public sealed class SaleItem : AuditableEntity
{
    public long SaleId { get; set; }
    public Sale? Sale { get; set; }
    public long ProductId { get; set; }
    public Product? Product { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountRate { get; set; }
    public int VatRate { get; set; } = 20;
}

public sealed class Transfer : AuditableEntity
{
    public long SourceWarehouseId { get; set; }
    public Warehouse? SourceWarehouse { get; set; }
    public long DestinationWarehouseId { get; set; }
    public Warehouse? DestinationWarehouse { get; set; }
    public long UserId { get; set; }
    public User? User { get; set; }
    public DocumentStatus Status { get; set; } = DocumentStatus.Pending;
    public string? Note { get; set; }
    public DateTimeOffset TransferredAt { get; set; } = DateTimeOffset.UtcNow;
    public ICollection<TransferItem> Items { get; set; } = new List<TransferItem>();
}

public sealed class TransferItem : AuditableEntity
{
    public long TransferId { get; set; }
    public Transfer? Transfer { get; set; }
    public long ProductId { get; set; }
    public Product? Product { get; set; }
    public int Quantity { get; set; }
}

public sealed class InventoryCount : AuditableEntity
{
    public long WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }
    public long UserId { get; set; }
    public User? User { get; set; }
    public DocumentStatus Status { get; set; } = DocumentStatus.Pending;
    public string? Note { get; set; }
    public DateTimeOffset CountedAt { get; set; } = DateTimeOffset.UtcNow;
    public ICollection<InventoryCountItem> Items { get; set; } = new List<InventoryCountItem>();
}

public sealed class InventoryCountItem : AuditableEntity
{
    public long InventoryCountId { get; set; }
    public InventoryCount? InventoryCount { get; set; }
    public long ProductId { get; set; }
    public Product? Product { get; set; }
    public int CurrentQuantity { get; set; }
    public int CountedQuantity { get; set; }
    public int Difference => CountedQuantity - CurrentQuantity;
}

public sealed class StockMovement : AuditableEntity
{
    public long ProductId { get; set; }
    public Product? Product { get; set; }
    public long WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }
    public long UserId { get; set; }
    public User? User { get; set; }
    public long? PurchaseOrderId { get; set; }
    public long? SaleId { get; set; }
    public long? TransferId { get; set; }
    public long? InventoryCountId { get; set; }
    public StockMovementType MovementType { get; set; }
    public int Quantity { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset MovedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class SystemLicense : AuditableEntity
{
    public string LicenseKey { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string MachineHash { get; set; } = string.Empty;
    public LicenseType LicenseType { get; set; } = LicenseType.Trial;
    public DateTimeOffset IssueDate { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset ExpireDate { get; set; } = DateTimeOffset.UtcNow.AddDays(30);
    public DateTimeOffset? GraceUntil { get; set; }
    public string Signature { get; set; } = string.Empty;
    public LicenseStatus Status { get; set; } = LicenseStatus.Trial;
    public DateTimeOffset? LastValidation { get; set; }
    public int ActivationCount { get; set; }
}
