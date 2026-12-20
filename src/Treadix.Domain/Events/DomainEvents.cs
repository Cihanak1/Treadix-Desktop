namespace Treadix.Domain.Events;

public interface IDomainEvent
{
    DateTimeOffset OccurredAt { get; }
    long? ActorUserId { get; }
}

public sealed record UserLoggedInEvent(long UserId, string Username, DateTimeOffset OccurredAt) : IDomainEvent
{
    public long? ActorUserId => UserId;
}

public sealed record UserLoggedOutEvent(long UserId, string Username, DateTimeOffset OccurredAt) : IDomainEvent
{
    public long? ActorUserId => UserId;
}

public sealed record PasswordChangedEvent(long UserId, long? ActorUserId, DateTimeOffset OccurredAt) : IDomainEvent;
public sealed record ProductCreatedEvent(long ProductId, string ProductCode, long? ActorUserId, DateTimeOffset OccurredAt) : IDomainEvent;
public sealed record ProductUpdatedEvent(long ProductId, string ProductCode, long? ActorUserId, DateTimeOffset OccurredAt) : IDomainEvent;
public sealed record ProductDeletedEvent(long ProductId, string ProductCode, long? ActorUserId, DateTimeOffset OccurredAt) : IDomainEvent;
public sealed record PurchaseConfirmedEvent(long PurchaseOrderId, long WarehouseId, long? ActorUserId, DateTimeOffset OccurredAt) : IDomainEvent;
public sealed record SalesConfirmedEvent(long SaleId, long WarehouseId, long? ActorUserId, DateTimeOffset OccurredAt) : IDomainEvent;
public sealed record TransferConfirmedEvent(long TransferId, long SourceWarehouseId, long DestinationWarehouseId, long? ActorUserId, DateTimeOffset OccurredAt) : IDomainEvent;
public sealed record InventoryConfirmedEvent(long InventoryCountId, long WarehouseId, long? ActorUserId, DateTimeOffset OccurredAt) : IDomainEvent;
public sealed record StockChangedEvent(long ProductId, long WarehouseId, int QuantityDelta, int NewQuantity, long? ActorUserId, DateTimeOffset OccurredAt) : IDomainEvent;
public sealed record BackupStartedEvent(string TargetPath, long? ActorUserId, DateTimeOffset OccurredAt) : IDomainEvent;
public sealed record BackupCompletedEvent(string TargetPath, long SizeBytes, long? ActorUserId, DateTimeOffset OccurredAt) : IDomainEvent;
public sealed record BackupFailedEvent(string Error, long? ActorUserId, DateTimeOffset OccurredAt) : IDomainEvent;
public sealed record RestoreStartedEvent(string SourcePath, long? ActorUserId, DateTimeOffset OccurredAt) : IDomainEvent;
public sealed record RestoreCompletedEvent(string SourcePath, long? ActorUserId, DateTimeOffset OccurredAt) : IDomainEvent;
public sealed record RestoreFailedEvent(string Error, long? ActorUserId, DateTimeOffset OccurredAt) : IDomainEvent;
public sealed record RoleAssignedEvent(long UserId, long RoleId, long? ActorUserId, DateTimeOffset OccurredAt) : IDomainEvent;
public sealed record PermissionAssignedEvent(long RoleId, long PermissionId, bool Granted, long? ActorUserId, DateTimeOffset OccurredAt) : IDomainEvent;
