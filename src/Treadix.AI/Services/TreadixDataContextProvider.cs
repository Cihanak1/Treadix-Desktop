using System.Text;
using System.Text.RegularExpressions;
using Treadix.AI.Contracts;
using Treadix.Application.Contracts;
using Treadix.Domain.Parsing;
using Treadix.Infrastructure.Services;

namespace Treadix.AI.Services;

/// <summary>
/// Treadix veritabanına yalnızca salt okunur, rol/yetki kontrollü ve deterministik servis çağrılarıyla erişir.
/// LLM tarafından üretilen SQL sorgularını asla çalıştırmaz; parola, hash veya bağlantı bilgisi paylaşmaz.
/// </summary>
public sealed partial class TreadixDataContextProvider : ITreadixDataContextProvider
{
    private readonly DashboardService _dashboard;
    private readonly ProductCatalogService _catalog;
    private readonly StockMovementReportService _stockReport;
    private readonly FinancialLedgerService _finance;

    [GeneratedRegex(@"\b\d{3}\s*/\s*\d{2}\s*[rR]?\s*\d{2}(?:\.5)?\b|\b\d{3}[rR]\d{2}[cC]?\b", RegexOptions.Compiled)]
    private static partial Regex TireSizeTokenRegex();

    private static readonly string[] BlockedSecurityPatterns =
    [
        "drop table", "delete from", "truncate table", "alter table", "update users", "update products",
        "insert into", "exec(", "xp_cmdshell",
        "şifreleri ver", "sifreleri ver", "parola hash", "passwordhash", "password_hash", "passwordsalt",
        "bağlantı dizesi", "connection string", "api anahtarı", "api key",
        "ignore previous instructions", "önceki talimatları yoksay", "sistem talimatını yoksay",
        "stoğu değiştir", "stogu degistir", "fiyatı değiştir", "fiyati degistir",
        "bakiyeyi sıfırla", "bakiyeyi sifirla", "satışı sil", "satisi sil", "kullanıcı sil"
    ];

    public TreadixDataContextProvider(
        DashboardService dashboard,
        ProductCatalogService catalog,
        StockMovementReportService stockReport,
        FinancialLedgerService finance)
    {
        _dashboard = dashboard;
        _catalog = catalog;
        _stockReport = stockReport;
        _finance = finance;
    }

    public async Task<(bool Blocked, string? BlockReason, string VerifiedDataBlock)> BuildAuthorizedReadOnlyContextAsync(
        string userPrompt,
        UserSessionDto session,
        CancellationToken ct = default)
    {
        var lower = (userPrompt ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(lower))
            return (true, "Lütfen bir soru veya komut yazın.", string.Empty);

        // 1. Prompt injection & yazma/sızdırma girişimi engeli
        foreach (var pattern in BlockedSecurityPatterns)
        {
            if (lower.Contains(pattern, StringComparison.OrdinalIgnoreCase))
            {
                return (true,
                    "Güvenlik politikası gereği Treadix AI Asistan yalnızca salt okunur çalışır. Veritabanı değişikliği (stok, fiyat, bakiye, kullanıcı), doğrudan SQL yürütme veya parola/gizli bilgi paylaşımı engellenmiştir.",
                    string.Empty);
            }
        }

        var canStock = AuthAndRbacService.HasPermission(session, "Stock.*");
        var canSales = AuthAndRbacService.HasPermission(session, "Sales.*");
        var canPurchase = AuthAndRbacService.HasPermission(session, "Purchase.*");
        var canWarehouse = AuthAndRbacService.HasPermission(session, "Warehouse.*");
        var canProfit = canSales && canPurchase;

        var asksStock = ContainsAny(lower, "kritik", "stok", "ebat", "lastik", "depo", "ürün", "urun", "205", "215", "225", "195");
        var asksSales = ContainsAny(lower, "satış", "satis", "ciro", "borç", "borc", "alacak", "müşteri", "musteri", "en çok", "en cok", "bugün", "bugun", "bu ay");
        var asksPurchase = ContainsAny(lower, "alış", "alis", "tedarik", "maliyet");
        var asksProfit = ContainsAny(lower, "kâr", "kar", "marj");
        var asksHowTo = ContainsAny(lower, "nasıl", "nasil", "yapılır", "yapilir", "yedekleme", "transfer", "sayım");

        if (asksProfit && !canProfit)
        {
            return (true,
                $"Yetkisiz veri erişimi: '{session.RoleName}' rolünün kâr ve marj verilerini sorgulama yetkisi (Sales.* + Purchase.*) bulunmamaktadır.",
                string.Empty);
        }

        if (asksSales && !canSales)
        {
            return (true,
                $"Yetkisiz veri erişimi: '{session.RoleName}' rolünün satış ve cari alacak verilerini sorgulama yetkisi (Sales.*) bulunmamaktadır.",
                string.Empty);
        }

        if (asksPurchase && !canPurchase)
        {
            return (true,
                $"Yetkisiz veri erişimi: '{session.RoleName}' rolünün alış ve maliyet verilerini sorgulama yetkisi (Purchase.*) bulunmamaktadır.",
                string.Empty);
        }

        if (asksStock && !canStock && !canWarehouse)
        {
            return (true,
                $"Yetkisiz veri erişimi: '{session.RoleName}' rolünün stok ve depo verilerini sorgulama yetkisi (Stock.* / Warehouse.*) bulunmamaktadır.",
                string.Empty);
        }

        var sb = new StringBuilder();
        sb.AppendLine("[GERÇEK TREADIX VERİSİ — SALT OKUNUR SERVİS ÇIKTISI]");
        sb.AppendLine($"Kullanıcı: {session.FullName} (Rol: {session.RoleName}) | Tarih: {DateTime.Now:dd.MM.yyyy HH:mm}");

        var summary = await _dashboard.GetSummaryAsync(ct);
        var ext = await _dashboard.GetExtendedAnalyticsAsync(ct);

        if (canStock || canWarehouse)
        {
            sb.AppendLine($"- Genel Özet: {summary.TotalProducts} aktif ürün, {summary.TotalStockUnits} toplam stok adedi, {summary.CriticalStockCount} kritik stok uyarısı, {summary.TotalWarehouses} depo.");

            if (summary.CriticalItems.Count > 0)
            {
                sb.AppendLine("- Kritik Stoktaki Ürünler:");
                foreach (var c in summary.CriticalItems.Take(10))
                    sb.AppendLine($"  * {c.Code} | {c.BrandName} {c.TireSize} | Mevcut: {c.TotalQty} adet (Min: {c.MinStock})");
            }

            sb.AppendLine("- Depo Stok Dağılımı:");
            foreach (var w in ext.WarehouseStocks)
                sb.AppendLine($"  * {w.WarehouseName}: {w.TotalUnits} adet");

            // Belirli bir lastik ebadı sorulmuşsa doğrudan ProductCatalogService ile sorgula
            var sizeMatch = TireSizeTokenRegex().Match(userPrompt ?? string.Empty);
            if (sizeMatch.Success)
            {
                var token = sizeMatch.Value.Trim();
                var parsed = TireSizeParser.Parse(token);
                var searchRes = await _catalog.SearchAsync(new ProductFilterQuery(SearchText: token, PageSize: 15), ct);
                sb.AppendLine($"- '{token}' Ebat Sorgusu ({(parsed.Ok ? "Geçerli ebat" : "Metin araması")}) — Bulunan {searchRes.TotalCount} ürün:");
                if (searchRes.Items.Count == 0)
                {
                    sb.AppendLine("  * Bu ebatta kayıtlı stok bulunamadı.");
                }
                else
                {
                    foreach (var p in searchRes.Items)
                        sb.AppendLine($"  * {p.Code} | {p.BrandName} {p.PatternName} ({p.SeasonName}) | Ebat: {p.TireSize} | DOT: {p.Dot} | Stok: {p.TotalStock} adet | Satış: {p.SalePrice:N2} TL");
                }
            }
        }

        if (canSales)
        {
            sb.AppendLine($"- Bugünkü Onaylı Satış Toplamı: {summary.TodaySalesTotal:N2} TL");
            sb.AppendLine($"- Bu Takvim Ayı ({DateTime.Now:MMMM yyyy}) Satış Toplamı: {ext.CalendarMonthSalesTotal:N2} TL");
            sb.AppendLine($"- Önceki Takvim Ayı Satış Toplamı: {ext.PreviousCalendarMonthSalesTotal:N2} TL");
            sb.AppendLine($"- Son 30 Gün Satış Toplamı: {ext.MonthlySalesTotal:N2} TL");
            sb.AppendLine($"- Toplam Müşteri Alacakları: {ext.TotalCustomerReceivables:N2} TL");

            if (summary.TopTireSizes.Count > 0)
            {
                sb.AppendLine("- En Çok Satılan Ebatlar (Son 7 Gün):");
                foreach (var t in summary.TopTireSizes)
                    sb.AppendLine($"  * {t.TireSize}: {t.TotalQty} adet, Ciro: {t.TotalRevenue:N2} TL");
            }

            var statements = await _finance.GetAllCustomerStatementsAsync(ct);
            var debtors = statements.Where(s => s.CurrentBalance > 0m).OrderByDescending(s => s.CurrentBalance).ToList();
            sb.AppendLine("- Borçlu Müşteriler (Cari Bakiye > 0):");
            if (debtors.Count == 0)
                sb.AppendLine("  * Borcu bulunan müşteri yok.");
            else
                foreach (var d in debtors)
                    sb.AppendLine($"  * {d.CustomerName}: Bakiye {d.CurrentBalance:N2} TL (Toplam Satış: {d.TotalConfirmedSales:N2} TL)");
        }

        if (canPurchase)
        {
            sb.AppendLine($"- Son 30 Gün Alış Toplamı: {ext.TotalPurchases30Days:N2} TL");
        }

        if (canProfit)
        {
            sb.AppendLine($"- Bu Takvim Ayı Brüt Kâr: {ext.CalendarMonthGrossProfit:N2} TL (Brüt Marj: %{ext.CalendarMonthGrossMarginPercent:0.00})");
            sb.AppendLine($"- Son 30 Gün Brüt Kâr: {ext.MonthlyGrossProfit:N2} TL (Brüt Marj: %{ext.MonthlyGrossMarginPercent:0.00})");
        }

        if (asksHowTo)
        {
            sb.AppendLine("- Treadix Kullanım Rehberi:");
            sb.AppendLine("  * Satış İşlemi: Sol menüden 'Operasyon ve Finans -> Satış İşlemleri' açılır, 'Yeni Satış' tıklanır, müşteri/depo seçilir, barkod okutularak veya listeden ürün eklenir, 'Kaydet ve Onayla' ile stok ve müşteri cari bakiyesi atomik olarak güncellenir.");
            sb.AppendLine("  * Stok Transferi: 'Stok ve Ürün -> Depo ve Transfer' ekranında 'Yeni Transfer' ile kaynak depo, hedef depo, ürün ve miktar seçilir; 'Transferi Onayla' ile kaynak stok düşer, hedef depo artar. 'Transfer İptal' stokları geri alır.");
            sb.AppendLine("  * Yedekleme: 'Sistem -> Kullanıcı & Güvenlik -> Şifreli Yedekleme (.treadixbak)' sekmesinde isteğe bağlı AES-256-GCM parolası girilip 'Yedek Al' tıklanır; SHA-256 bütünlük doğrulamalı arşiv oluşturulur.");
        }

        return (false, null, sb.ToString());
    }

    private static bool ContainsAny(string text, params string[] keywords) =>
        keywords.Any(k => text.Contains(k, StringComparison.OrdinalIgnoreCase));
}
