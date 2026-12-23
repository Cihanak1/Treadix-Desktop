using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Treadix.AI.Contracts;
using Treadix.AI.Models;

namespace Treadix.AI.Services;

/// <summary>
/// Yerel Ollama REST API (/api/tags ve /api/chat) üzerinden streaming destekli, tamamen çevrimdışı çalışan yapay zekâ servisi.
/// </summary>
public sealed class OllamaAiAssistantService : IAiAssistantService
{
    public const int MaxUserPromptLength = 4000;

    private readonly HttpClient _httpClient;
    private readonly ITreadixDataContextProvider _dataProvider;

    public OllamaAiAssistantService(HttpClient httpClient, ITreadixDataContextProvider dataProvider)
    {
        _httpClient = httpClient;
        _dataProvider = dataProvider;
    }

    public async Task<AiHealthStatus> CheckHealthAsync(AiAssistantSettings settings, CancellationToken ct = default)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(Math.Min(10, Math.Max(3, settings.TimeoutSeconds))));

            var baseUri = NormalizeBaseUrl(settings.BaseUrl);
            using var resp = await _httpClient.GetAsync($"{baseUri}/api/tags", cts.Token);
            if (!resp.IsSuccessStatusCode)
                return new AiHealthStatus(false, [], false, $"Ollama HTTP hatası: {(int)resp.StatusCode}");

            using var doc = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync(cts.Token), cancellationToken: cts.Token);
            var models = new List<string>();
            if (doc.RootElement.TryGetProperty("models", out var arr) && arr.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in arr.EnumerateArray())
                {
                    if (item.TryGetProperty("name", out var n) && n.GetString() is { Length: > 0 } name)
                        models.Add(name);
                }
            }

            var hasSelected = models.Any(m => m.Equals(settings.Model, StringComparison.OrdinalIgnoreCase)
                || m.StartsWith(settings.Model + ":", StringComparison.OrdinalIgnoreCase));

            var msg = hasSelected
                ? $"Bağlı ({settings.Model})"
                : $"Ollama çalışıyor ancak '{settings.Model}' modeli bulunamadı.";

            return new AiHealthStatus(true, models, hasSelected, msg);
        }
        catch (OperationCanceledException)
        {
            return new AiHealthStatus(false, [], false, "Ollama bağlantı zaman aşımı.");
        }
        catch (Exception)
        {
            return new AiHealthStatus(false, [], false, "Ollama servisine erişilemiyor (localhost:11434).");
        }
    }

    public async IAsyncEnumerable<string> StreamReplyAsync(
        ChatConversation conversation,
        string userPrompt,
        ChatContext context,
        AiAssistantSettings settings,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        var trimmed = (userPrompt ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            yield return "Lütfen boş olmayan bir soru yazın.";
            yield break;
        }

        if (trimmed.Length > MaxUserPromptLength)
        {
            yield return $"Mesajınız çok uzun ({trimmed.Length} karakter). Lütfen en fazla {MaxUserPromptLength} karakterlik bir soru sorun.";
            yield break;
        }

        if (!settings.Enabled)
        {
            yield return "Treadix AI Asistan şu anda Ayarlar ekranından devre dışı bırakılmıştır.";
            yield break;
        }

        var (blocked, blockReason, verifiedData) = await _dataProvider.BuildAuthorizedReadOnlyContextAsync(trimmed, context.UserSession, ct);
        if (blocked)
        {
            yield return blockReason ?? "Bu istek güvenlik veya yetki politikası nedeniyle reddedildi.";
            yield break;
        }

        var systemPrompt =
            "Sen Treadix ERP masaüstü uygulamasının yerel yapay zekâ yardımcısı 'Treadix AI Asistan'sın.\n" +
            "KURALLAR:\n" +
            "1. Her zaman doğal, net ve kısa Türkçe cevap ver.\n" +
            "2. Yalnızca aşağıda verilen [GERÇEK TREADIX VERİSİ] bloğundaki rakamları ve kayıtları kullan; veri yoksa kesinlikle sayı veya ürün uydurma, 'Sistemde bu kriterde kayıt bulunamadı' de.\n" +
            "3. Yanıtında mümkün olduğunca 'Gerçek Veriler' ve 'Yorum / Öneri' kısımlarını ayır.\n" +
            "4. 'Yorum / Öneri' kısmında da [GERÇEK TREADIX VERİSİ] bloğunda açıkça verilmemiş hiçbir önceki dönem karşılaştırması, yüzde oranı veya tahmini rakam üretme.\n" +
            "5. Veritabanını değiştiremez, SQL çalıştıramaz, şifre veya gizli bilgi paylaşamazsın.\n\n" +
            verifiedData;

        var messages = new List<object> { new { role = "system", content = systemPrompt } };

        // Son 6 mesajı bağlam olarak ekle (hafif ve hızlı)
        foreach (var m in conversation.Messages.TakeLast(6))
        {
            if (m.Role is "user" or "assistant")
                messages.Add(new { role = m.Role, content = m.Content });
        }
        messages.Add(new { role = "user", content = trimmed });

        var payload = new
        {
            model = settings.Model,
            stream = true,
            think = false,
            messages,
            options = new { temperature = 0.2, num_predict = 512 }
        };

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(settings.TimeoutSeconds, 10, 300)));

        HttpResponseMessage? response = null;
        string? setupError = null;
        try
        {
            var baseUri = NormalizeBaseUrl(settings.BaseUrl);
            using var req = new HttpRequestMessage(HttpMethod.Post, $"{baseUri}/api/chat")
            {
                Content = JsonContent.Create(payload)
            };
            response = await _httpClient.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, timeoutCts.Token);
            if (!response.IsSuccessStatusCode)
            {
                var errBody = await response.Content.ReadAsStringAsync(timeoutCts.Token);
                setupError = (int)response.StatusCode == 404
                    ? $"Seçili model '{settings.Model}' Ollama üzerinde bulunamadı. Ayarlardan yüklü bir model seçin."
                    : $"Ollama servis hatası ({(int)response.StatusCode}): {errBody}";
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            setupError = $"Yanıt oluşturma süresi ({settings.TimeoutSeconds} sn) aşıldı. Ollama modelini veya zaman aşımı ayarını kontrol edin.";
        }
        catch (HttpRequestException)
        {
            setupError = $"Yerel Ollama servisine ({settings.BaseUrl}) bağlanılamadı. Ollama çalışmıyor olsa bile Treadix'in diğer tüm modülleri normal şekilde çalışmaya devam eder.";
        }
        catch (Exception ex)
        {
            setupError = $"AI servisi beklenmeyen hata: {ex.Message}";
        }

        if (setupError is not null || response is null)
        {
            response?.Dispose();
            yield return setupError ?? "AI servisine ulaşılamadı.";
            yield break;
        }

        using (response)
        {
            await using var stream = await response.Content.ReadAsStreamAsync(timeoutCts.Token);
            using var reader = new StreamReader(stream, Encoding.UTF8);

            while (await reader.ReadLineAsync(timeoutCts.Token) is { } line)
            {
                timeoutCts.Token.ThrowIfCancellationRequested();
                if (string.IsNullOrWhiteSpace(line)) continue;

                string? chunk = null;
                bool done = false;
                try
                {
                    using var json = JsonDocument.Parse(line);
                    if (json.RootElement.TryGetProperty("message", out var msgEl) &&
                        msgEl.TryGetProperty("content", out var contentEl))
                    {
                        chunk = contentEl.GetString();
                    }
                    if (json.RootElement.TryGetProperty("done", out var doneEl) && doneEl.ValueKind == JsonValueKind.True)
                    {
                        done = true;
                    }
                }
                catch
                {
                    // Kısmi NDJSON satırı atlanır
                }

                if (!string.IsNullOrEmpty(chunk))
                    yield return chunk;

                if (done)
                    break;
            }
        }
    }

    public async Task<string> GetReplyAsync(
        ChatConversation conversation,
        string userPrompt,
        ChatContext context,
        AiAssistantSettings settings,
        CancellationToken ct = default)
    {
        var sb = new StringBuilder();
        await foreach (var token in StreamReplyAsync(conversation, userPrompt, context, settings, ct))
        {
            sb.Append(token);
        }
        return sb.ToString();
    }

    private static string NormalizeBaseUrl(string url) =>
        (string.IsNullOrWhiteSpace(url) ? "http://localhost:11434" : url.Trim()).TrimEnd('/');
}
