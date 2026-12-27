using System.Net.Http;
using System.Net.Sockets;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace Treadix.Desktop.DevExpress.Services;

/// <summary>
/// Ayrıntılı teknik istisnaları Serilog dosyasına kaydeder ve kullanıcı arayüzünde
/// anlaşılır Türkçe hata mesajı üretir.
/// </summary>
public static class UserFriendlyErrorMapper
{
    private static readonly string[] TechnicalEnglishFragments =
    [
        "the utc offset",
        "parameter '",
        "object reference not set",
        "sequence contains",
        "nullable object must have a value",
        "cannot access a disposed object",
        "sqlite error",
        "database is locked",
        "no connection could be made",
        "a network-related",
        "an error occurred while saving the entity changes",
        "the connection is closed",
        "value cannot be null",
        "index was out of range",
        "input string was not in a correct format"
    ];

    public static string LogAndFormat(Exception ex, string context)
    {
        Log.Error(ex, "İşlem hatası ({Context}): {ExceptionType} - {Message}", context, ex.GetType().Name, ex.Message);
        return ToTurkishMessage(ex);
    }

    public static string ToTurkishMessage(Exception ex)
    {
        if (ex is ValidationException vex)
        {
            var lines = vex.Errors.Select(e => $"• {e.ErrorMessage}").Distinct().ToList();
            return lines.Count > 0 ? string.Join(Environment.NewLine, lines) : "Girilen bilgiler doğrulama kurallarına uymuyor.";
        }

        if (ex is TimeoutException)
            return "İşlem zaman aşımına uğradı. Lütfen tekrar deneyin.";

        if (ex is HttpRequestException or SocketException)
            return "Ağ veya yerel servis bağlantısı kurulamadı. Bağlantı ayarlarını kontrol edip tekrar deneyin.";

        if (ex is DbUpdateConcurrencyException)
            return "Kayıt başka bir işlem tarafından güncellenmiş. Ekranı yenileyip tekrar deneyin.";

        if (ex is DbUpdateException)
            return "Veritabanı kaydı sırasında bir tutarlılık hatası oluştu. Girilen alanları kontrol edin.";

        if (ex is UnauthorizedAccessException)
            return "Bu dosya veya işlem için erişim izniniz bulunmuyor.";

        if (ex is IOException)
            return "Dosya okuma veya yazma sırasında bir sorun oluştu. Dosyanın başka bir programda açık olmadığından emin olun.";

        var msg = (ex.Message ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(msg))
            return "İşlem sırasında beklenmeyen bir hata oluştu. Ayrıntılar uygulama günlüğüne kaydedildi.";

        if (IsTechnicalEnglishMessage(msg))
        {
            if (msg.Contains("utc offset", StringComparison.OrdinalIgnoreCase) ||
                msg.Contains("datetime", StringComparison.OrdinalIgnoreCase))
                return "Tarih veya saat dilimi dönüştürülürken bir hata oluştu. Lütfen tarih aralığını kontrol edip tekrar deneyin.";

            if (msg.Contains("database is locked", StringComparison.OrdinalIgnoreCase))
                return "Veritabanı şu anda başka bir işlem tarafından kullanılıyor. Kısa bir süre bekleyip tekrar deneyin.";

            return "İşlem sırasında beklenmeyen teknik bir hata oluştu. Ayrıntılar uygulama günlüğüne kaydedildi.";
        }

        return msg;
    }

    private static bool IsTechnicalEnglishMessage(string message)
    {
        foreach (var frag in TechnicalEnglishFragments)
        {
            if (message.Contains(frag, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }
}
