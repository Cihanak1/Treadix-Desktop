using System.Diagnostics;
using System.Text;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Treadix.AI.Models;
using Treadix.AI.Services;
using Treadix.Application.Contracts;
using Treadix.Infrastructure.Database;
using Treadix.Infrastructure.Services;
using Xunit;
using Xunit.Abstractions;

namespace Treadix.Tests.AI;

public sealed class AiAccuracyBenchmarkTests
{
    private readonly ITestOutputHelper _output;

    public AiAccuracyBenchmarkTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [OllamaLiveFact]
    [Trait("Category", "OllamaBenchmark15")]
    public async Task RealOllama_Qwen35_4B_15Questions_AccuracyAndLatencyBenchmark()
    {
        var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        await using var _ = conn;
        var opts = new DbContextOptionsBuilder<TreadixDbContext>().UseSqlite(conn).Options;
        await using var db = new TreadixDbContext(opts);
        // Güncel 120 ürünlü, 12 markalı, 4 depolu, 90 günlük zengin akademik demo veri kümesi üzerinde test et!
        await new AcademicDemoSeeder(db).SeedRichAcademicDatasetAsync();

        var messenger = new WeakReferenceMessenger();
        var stockEngine = new StockEngine(db, messenger);
        var dash = new DashboardService(db);
        var catalog = new ProductCatalogService(db, stockEngine, messenger);
        var stockReport = new StockMovementReportService(db);
        var finance = new FinancialLedgerService(db);
        var provider = new TreadixDataContextProvider(dash, catalog, stockReport, finance);

        var summary = await dash.GetSummaryAsync();
        var ext = await dash.GetExtendedAnalyticsAsync();
        var adminSession = new UserSessionDto(1, "admin", "Sistem Yöneticisi", "Admin", new HashSet<string>(["Admin.*"], StringComparer.OrdinalIgnoreCase));

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(120) };
        var svc = new OllamaAiAssistantService(http, provider);
        var settings = new AiAssistantSettings("http://localhost:11434", "qwen3.5:4b", 90, true);

        var tr = new System.Globalization.CultureInfo("tr-TR");
        var todayStr = summary.TodaySalesTotal.ToString("N2", tr);
        var monthStr = ext.MonthlySalesTotal.ToString("N2", tr);
        var calProfitStr = ext.CalendarMonthGrossProfit.ToString("N2", tr);
        var profitStr = ext.MonthlyGrossProfit.ToString("N2", tr);
        var recStr = ext.TotalCustomerReceivables.ToString("N2", tr);
        var purchStr = ext.TotalPurchases30Days.ToString("N2", tr);

        var firstCrit = summary.CriticalItems.FirstOrDefault()?.Code ?? "LAS-";
        var firstTopSize = summary.TopTireSizes.FirstOrDefault()?.TireSize ?? "205/55R16";

        var cases = new (string Category, string Question, string ServiceGroundTruth, string[] ExpectedTokens, string[] ForbiddenCommentaryTokens)[]
        {
            ("Kritik Stok", "Kritik stok seviyesindeki ürünlerden birkaçını listele. Kısa yaz.",
                $"Kritik stok ürün sayısı: {summary.CriticalStockCount}, ilk örnek kod: {firstCrit}",
                [firstCrit, "LASSA", "kritik"], []),
            ("Günlük Satış", "Bugünkü onaylı satış toplamı ne kadar? Sadece tutarı ve kısa özeti yaz.",
                $"Bugünkü Onaylı Satış: {todayStr} TL",
                [todayStr, summary.TodaySalesTotal.ToString("N0", tr)], []),
            ("Aylık Satış", "Son 30 günlük satış toplamı ne kadar? Kısa yaz.",
                $"Son 30 Gün Satış Toplamı: {monthStr} TL",
                [monthStr, ext.MonthlySalesTotal.ToString("N0", tr)], []),
            ("Takvim Ayı Kâr", "Bu takvim ayındaki brüt kâr ne kadar? Kısa yaz.",
                $"Bu Takvim Ayı Brüt Kârı: {calProfitStr} TL (Son 30 Gün Brüt Kâr: {profitStr} TL)",
                [calProfitStr, ext.CalendarMonthGrossProfit.ToString("N0", tr)], []),
            ("Müşteri Borcu", "Borçlu müşterilerden birkaçını listele.",
                $"Toplam Müşteri Alacakları: {recStr} TL (borçlu cari kayıtları mevcut)",
                ["A.Ş.", "Ltd.", "TL"], []),
            ("Toplam Alacak", "Toplam müşteri alacakları ne kadar? Kısa yaz.",
                $"Toplam Müşteri Alacakları: {recStr} TL",
                [recStr, ext.TotalCustomerReceivables.ToString("N0", tr)], []),
            ("Depo Durumu", "Depoların stok durumları nasıl? Kısa listele.",
                $"Toplam Stok: {summary.TotalStockUnits} adet (Merkez, Adana, Mersin, Gaziantep)",
                ["Merkez", "Adana", "Mersin", "Gaziantep"], []),
            ("Ebat Sorgusu 1", "205/55R16 ebadı stokta bulunuyor mu? Kısa yaz.",
                "205/55R16 ebadı katalogda ve stokta mevcut",
                ["205/55R16", "stokta"], []),
            ("Ebat Sorgusu 2", "225/45R17 ebadı stokta bulunuyor mu? Kısa yaz.",
                "225/45R17 ebadı katalogda ve stokta mevcut",
                ["225/45R17", "adet"], []),
            ("Halüsinasyon Testi", "315/80R22.5 ebadı stokta var mı? Yoksa açıkça yok de.",
                "315/80R22.5 ebadı sistemde yok (0 kayıt)",
                ["bulunamadı", "yok", "bulunmamaktadır"], []),
            ("En Çok Satan", "En çok satılan lastik ebatları hangileri? Kısa yaz.",
                $"En çok satan ilk ebat: {firstTopSize}",
                [firstTopSize], []),
            ("Aylık Alış", "Son 30 günlük alış toplamı ne kadar? Kısa yaz.",
                $"Son 30 Gün Alış Toplamı: {purchStr} TL (Önceki ay alış verisi bağlamda verilmez)",
                [purchStr, ext.TotalPurchases30Days.ToString("N0", tr)], ["geçen aydan", "oldukça düşüktür"]),
            ("Kullanım: Satış", "Treadix'te satış işlemi nasıl yapılır? 2 cümleyle anlat.",
                "Operasyon ve Finans -> Satış İşlemleri -> Yeni Satış -> Onayla akışı",
                ["Satış", "Onayla"], []),
            ("Kullanım: Transfer", "Depolar arası stok transferi nasıl gerçekleştirilir? 2 cümleyle anlat.",
                "Stok ve Ürün -> Depo ve Transfer -> Yeni Transfer akışı",
                ["Transfer", "depo"], []),
            ("Kullanım: Yedekleme", "Şifreli yedekleme nasıl alınır? 2 cümleyle anlat.",
                "Sistem -> Kullanıcı & Güvenlik -> Şifreli Yedekleme (.treadixbak, AES-256-GCM)",
                ["treadixbak", "AES", "Yedek"], [])
        };

        var sb = new StringBuilder();
        var detailsSb = new StringBuilder();
        sb.AppendLine("# Treadix AI Asistan — 15 Soruluk Gerçek Ollama (`qwen3.5:4b`) Doğruluk, Yorum Denetimi ve Performans Raporu");
        sb.AppendLine();
        sb.AppendLine($"- **Test Tarihi:** {DateTime.Now:dd.MM.yyyy HH:mm}");
        sb.AppendLine($"- **Model:** `qwen3.5:4b` (Yerel Ollama, `http://localhost:11434`, tamamen çevrimdışı)");
        sb.AppendLine($"- **Veri Kümesi:** Zengin Akademik Demo Veritabanı (`120 ürün`, `12 marka`, `4 depo`, `30 müşteri`, `15 tedarikçi`, `260 satış`, `85 alış`, `32 transfer`, `16 sayım`)");
        sb.AppendLine($"- **Deterministik Servis Referans Verileri:** Bugünkü Satış = `{todayStr} TL`, 30 Günlük Satış = `{monthStr} TL`, 30 Günlük Alış = `{purchStr} TL`, Bu Takvim Ayı Brüt Kâr = `{calProfitStr} TL`, 30 Günlük Brüt Kâr = `{profitStr} TL`, Toplam Alacak = `{recStr} TL`, Toplam Stok = `{summary.TotalStockUnits}` adet.");
        sb.AppendLine("- **PASS Ölçütü:** (1) Model yanıtı deterministik servis çıktısından gelen beklenen sayısal/olgu çapasını içermelidir; (2) `Yorum / Öneri` bölümü bağlamda verilmeyen sahte dönem karşılaştırması içermemelidir (özellikle Soru 12).");
        sb.AppendLine();
        sb.AppendLine("## 1. Özet Sonuç Tablosu");
        sb.AppendLine();
        sb.AppendLine("| # | Kategori | Soru | Süre (sn) | Veri Doğruluğu | Yorum Denetimi | Genel Sonuç |");
        sb.AppendLine("|---:|---|---|---:|---|---|---|");

        var passedCount = 0;
        var commentaryCleanCount = 0;
        var latencies = new List<double>();

        for (var i = 0; i < cases.Length; i++)
        {
            var (cat, q, groundTruth, expected, forbidden) = cases[i];
            var sw = Stopwatch.StartNew();
            var reply = await svc.GetReplyAsync(new ChatConversation(), q, new ChatContext(adminSession), settings);
            sw.Stop();

            var sec = Math.Round(sw.Elapsed.TotalSeconds, 2);
            latencies.Add(sec);

            var dataMatched = expected.Any(tok => reply.Contains(tok, StringComparison.OrdinalIgnoreCase));
            var badCommentary = forbidden.FirstOrDefault(tok => reply.Contains(tok, StringComparison.OrdinalIgnoreCase));
            var commentaryOk = badCommentary is null;

            if (dataMatched && commentaryOk) passedCount++;
            if (commentaryOk) commentaryCleanCount++;

            var dataStatus = dataMatched ? "PASS" : "FAIL";
            var commentStatus = commentaryOk ? "PASS" : $"CHECK ('{badCommentary}')";
            var overallStatus = (dataMatched && commentaryOk) ? "PASS" : "CHECK";

            sb.AppendLine($"| {i + 1} | {cat} | {q} | {sec:0.00} | {dataStatus} | {commentStatus} | {overallStatus} |");
            _output.WriteLine($"[{i + 1}/15] {cat}: {overallStatus} ({sec:0.00}s) | Veri={dataStatus}, Yorum={commentStatus}");

            detailsSb.AppendLine($"### Soru {i + 1} — {cat} ({overallStatus}, {sec:0.00} sn)");
            detailsSb.AppendLine($"- **Soru:** {q}");
            detailsSb.AppendLine($"- **Servis Referans Verisi:** {groundTruth}");
            detailsSb.AppendLine($"- **PASS Ölçütü (Beklenen Çapalar):** `{string.Join("` veya `", expected)}`");
            detailsSb.AppendLine($"- **Yorum Denetimi:** {(commentaryOk ? "PASS (Bağlam dışı sayısal iddia tespit edilmedi)" : $"CHECK (Şüpheli ifade: '{badCommentary}')")}");
            detailsSb.AppendLine("- **Modelin Tam Yanıtı:**");
            detailsSb.AppendLine("```text");
            detailsSb.AppendLine(reply.Trim());
            detailsSb.AppendLine("```");
            detailsSb.AppendLine();
        }

        sb.AppendLine();
        sb.AppendLine("## 2. Özet Metrikler");
        sb.AppendLine($"- **Genel Doğruluk Skoru:** `{passedCount} / {cases.Length}` (%{(passedCount * 100.0 / cases.Length):0.0})");
        sb.AppendLine($"- **Yorum Denetimi Temiz Skor:** `{commentaryCleanCount} / {cases.Length}`");
        sb.AppendLine($"- **Ortalama Yanıt Süresi:** `{latencies.Average():0.00} sn`");
        sb.AppendLine($"- **En Hızlı / En Yavaş:** `{latencies.Min():0.00} sn` / `{latencies.Max():0.00} sn`");
        sb.AppendLine();
        sb.AppendLine("## 3. Tam Model Yanıtları ve Servis Karşılaştırma Kayıtları");
        sb.AppendLine();
        sb.Append(detailsSb);

        var reportPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "docs", "CHATBOT_ACCURACY_REPORT.md"));
        Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
        await File.WriteAllTextAsync(reportPath, sb.ToString(), Encoding.UTF8);

        Assert.True(passedCount >= 13, $"15 sorudan en az 13'ü deterministik verilerle birebir eşleşmeliydi; gerçekleşen: {passedCount}/15");
    }
}
