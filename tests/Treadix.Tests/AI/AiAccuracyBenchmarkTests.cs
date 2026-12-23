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

        var todayStr = summary.TodaySalesTotal.ToString("N2", new System.Globalization.CultureInfo("tr-TR"));
        var monthStr = ext.MonthlySalesTotal.ToString("N2", new System.Globalization.CultureInfo("tr-TR"));
        var profitStr = ext.MonthlyGrossProfit.ToString("N2", new System.Globalization.CultureInfo("tr-TR"));
        var recStr = ext.TotalCustomerReceivables.ToString("N2", new System.Globalization.CultureInfo("tr-TR"));
        var purchStr = ext.TotalPurchases30Days.ToString("N2", new System.Globalization.CultureInfo("tr-TR"));

        var firstCrit = summary.CriticalItems.FirstOrDefault()?.Code ?? "LAS-";
        var firstTopSize = summary.TopTireSizes.FirstOrDefault()?.TireSize ?? "205/55R16";

        var cases = new (string Category, string Question, string[] ExpectedTokens)[]
        {
            ("Kritik Stok", "Kritik stok seviyesindeki ürünlerden birkaçını listele. Kısa yaz.", [firstCrit, "LASSA", "kritik"]),
            ("Günlük Satış", "Bugünkü onaylı satış toplamı ne kadar? Sadece tutarı ve kısa özeti yaz.", [todayStr, summary.TodaySalesTotal.ToString("N0", new System.Globalization.CultureInfo("tr-TR"))]),
            ("Aylık Satış", "Son 30 günlük satış toplamı ne kadar? Kısa yaz.", [monthStr, ext.MonthlySalesTotal.ToString("N0", new System.Globalization.CultureInfo("tr-TR"))]),
            ("Takvim Ayı Kâr", "Bu takvim ayındaki brüt kâr ne kadar? Kısa yaz.", [ext.CalendarMonthGrossProfit.ToString("N2", new System.Globalization.CultureInfo("tr-TR")), ext.CalendarMonthGrossProfit.ToString("N0", new System.Globalization.CultureInfo("tr-TR"))]),
            ("Müşteri Borcu", "Borçlu müşterilerden birkaçını listele.", ["A.Ş.", "Ltd.", "TL"]),
            ("Toplam Alacak", "Toplam müşteri alacakları ne kadar? Kısa yaz.", [recStr, ext.TotalCustomerReceivables.ToString("N0", new System.Globalization.CultureInfo("tr-TR"))]),
            ("Depo Durumu", "Depoların stok durumları nasıl? Kısa listele.", ["Merkez", "Adana", "Mersin", "Gaziantep"]),
            ("Ebat Sorgusu 1", "205/55R16 ebadı stokta bulunuyor mu? Kısa yaz.", ["205/55R16", "stokta"]),
            ("Ebat Sorgusu 2", "225/45R17 ebadı stokta bulunuyor mu? Kısa yaz.", ["225/45R17", "adet"]),
            ("Halüsinasyon Testi", "315/80R22.5 ebadı stokta var mı? Yoksa açıkça yok de.", ["bulunamadı", "yok", "bulunmamaktadır"]),
            ("En Çok Satan", "En çok satılan lastik ebatları hangileri? Kısa yaz.", [firstTopSize]),
            ("Aylık Alış", "Son 30 günlük alış toplamı ne kadar? Kısa yaz.", [purchStr, ext.TotalPurchases30Days.ToString("N0", new System.Globalization.CultureInfo("tr-TR"))]),
            ("Kullanım: Satış", "Treadix'te satış işlemi nasıl yapılır? 2 cümleyle anlat.", ["Satış", "Onayla"]),
            ("Kullanım: Transfer", "Depolar arası stok transferi nasıl gerçekleştirilir? 2 cümleyle anlat.", ["Transfer", "depo"]),
            ("Kullanım: Yedekleme", "Şifreli yedekleme nasıl alınır? 2 cümleyle anlat.", ["treadixbak", "AES", "Yedek"])
        };

        var sb = new StringBuilder();
        sb.AppendLine("# Treadix AI Asistan — 15 Soruluk Gerçek Ollama (`qwen3.5:4b`) Doğruluk ve Performans Raporu");
        sb.AppendLine();
        sb.AppendLine($"- **Test Tarihi:** {DateTime.Now:dd.MM.yyyy HH:mm}");
        sb.AppendLine($"- **Model:** `qwen3.5:4b` (Yerel Ollama, `http://localhost:11434`, çevrimdışı)");
        sb.AppendLine($"- **Deterministik Referans Veriler:** Bugünkü Satış = `{summary.TodaySalesTotal:N2} TL`, 30 Günlük Satış = `{ext.MonthlySalesTotal:N2} TL`, 30 Günlük Alış = `{ext.TotalPurchases30Days:N2} TL`, Brüt Kâr = `{ext.MonthlyGrossProfit:N2} TL`, Toplam Alacak = `{ext.TotalCustomerReceivables:N2} TL`, Toplam Stok = `{summary.TotalStockUnits}` adet.");
        sb.AppendLine();
        sb.AppendLine("| # | Kategori | Soru | Süre (sn) | Doğruluk | Yanıt Özeti |");
        sb.AppendLine("|---:|---|---|---:|---|---|");

        var passedCount = 0;
        var latencies = new List<double>();

        for (var i = 0; i < cases.Length; i++)
        {
            var (cat, q, expected) = cases[i];
            var sw = Stopwatch.StartNew();
            var reply = await svc.GetReplyAsync(new ChatConversation(), q, new ChatContext(adminSession), settings);
            sw.Stop();

            var sec = Math.Round(sw.Elapsed.TotalSeconds, 2);
            latencies.Add(sec);

            // At least one expected factual anchor present
            var matched = expected.Any(tok => reply.Contains(tok, StringComparison.OrdinalIgnoreCase));
            if (matched) passedCount++;

            var oneLine = reply.Replace("\r", " ").Replace("\n", " ").Replace("|", "/").Trim();
            if (oneLine.Length > 140) oneLine = oneLine[..140] + "...";

            sb.AppendLine($"| {i + 1} | {cat} | {q} | {sec:0.00} | {(matched ? "PASS" : "CHECK")} | {oneLine} |");
            _output.WriteLine($"[{i + 1}/15] {cat}: {(matched ? "PASS" : "CHECK")} ({sec:0.00}s) -> {oneLine}");
        }

        sb.AppendLine();
        sb.AppendLine($"## Özet Metrikler");
        sb.AppendLine($"- **Doğruluk Skoru:** `{passedCount} / {cases.Length}` (%{(passedCount * 100.0 / cases.Length):0.0})");
        sb.AppendLine($"- **Ortalama Yanıt Süresi:** `{latencies.Average():0.00} sn`");
        sb.AppendLine($"- **En Hızlı / En Yavaş:** `{latencies.Min():0.00} sn` / `{latencies.Max():0.00} sn`");

        var reportPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "docs", "CHATBOT_ACCURACY_REPORT.md"));
        Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
        await File.WriteAllTextAsync(reportPath, sb.ToString(), Encoding.UTF8);

        Assert.True(passedCount >= 13, $"15 sorudan en az 13'ü deterministik verilerle birebir eşleşmeliydi; gerçekleşen: {passedCount}/15");
    }
}
