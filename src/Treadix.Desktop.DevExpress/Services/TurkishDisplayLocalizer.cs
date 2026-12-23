using Treadix.Domain.Enums;

namespace Treadix.Desktop.DevExpress.Services;

/// <summary>
/// Veritabanı enum değerlerini ve RBAC mekanizmasını değiştirmeden yalnızca arayüz görüntüleme metinlerini Türkçeleştirir.
/// </summary>
public static class TurkishDisplayLocalizer
{
    public static string DocumentStatusText(DocumentStatus status) => status switch
    {
        DocumentStatus.Pending => "Bekliyor",
        DocumentStatus.Confirmed => "Onaylandı",
        DocumentStatus.Cancelled => "İptal Edildi",
        DocumentStatus.Received => "Teslim Alındı",
        _ => status.ToString()
    };

    public static DocumentStatus? ParseDocumentStatusFilter(string? text) => text switch
    {
        "Bekliyor" or "Pending" => DocumentStatus.Pending,
        "Onaylandı" or "Confirmed" => DocumentStatus.Confirmed,
        "İptal Edildi" or "Cancelled" => DocumentStatus.Cancelled,
        "Teslim Alındı" or "Received" => DocumentStatus.Received,
        _ => null
    };

    public static string RoleDisplayName(string? roleName) => (roleName ?? string.Empty).Trim() switch
    {
        var r when r.Equals("Admin", StringComparison.OrdinalIgnoreCase) => "Yönetici",
        var r when r.Equals("Manager", StringComparison.OrdinalIgnoreCase) => "Müdür",
        var r when r.Equals("User", StringComparison.OrdinalIgnoreCase) => "Kullanıcı",
        var other when !string.IsNullOrEmpty(other) => other,
        _ => "Kullanıcı"
    };

    public static string MovementTypeText(StockMovementType type) => type switch
    {
        StockMovementType.Purchase => "Alış",
        StockMovementType.Sale => "Satış",
        StockMovementType.TransferIn => "Transfer Giriş",
        StockMovementType.TransferOut => "Transfer Çıkış",
        StockMovementType.Adjustment => "Düzeltme / Sayım",
        StockMovementType.Return => "İade",
        _ => type.ToString()
    };
}
