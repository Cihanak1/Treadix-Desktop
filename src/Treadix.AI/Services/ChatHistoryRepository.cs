using System.Text.Json;
using Treadix.AI.Models;
using Treadix.Infrastructure.Configuration;

namespace Treadix.AI.Services;

public sealed class ChatHistoryRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _directory;

    public ChatHistoryRepository(string? customDirectory = null)
    {
        _directory = customDirectory ?? Path.Combine(AppPaths.LocalDataRoot, "ai_history");
        Directory.CreateDirectory(_directory);
    }

    public async Task SaveConversationAsync(ChatConversation conversation, CancellationToken ct = default)
    {
        conversation.UpdatedAtUtc = DateTimeOffset.UtcNow;
        var path = GetPath(conversation.Id);
        var json = JsonSerializer.Serialize(conversation, JsonOptions);
        await File.WriteAllTextAsync(path, json, ct);
    }

    public async Task<IReadOnlyList<ChatConversation>> LoadAllAsync(CancellationToken ct = default)
    {
        if (!Directory.Exists(_directory)) return [];
        var list = new List<ChatConversation>();
        foreach (var file in Directory.GetFiles(_directory, "*.json"))
        {
            try
            {
                var json = await File.ReadAllTextAsync(file, ct);
                var conv = JsonSerializer.Deserialize<ChatConversation>(json, JsonOptions);
                if (conv is not null) list.Add(conv);
            }
            catch
            {
                // Bozuk sohbet dosyası uygulamayı durdurmaz.
            }
        }
        return list.OrderByDescending(c => c.UpdatedAtUtc).ToList();
    }

    public void DeleteConversation(string conversationId)
    {
        var path = GetPath(conversationId);
        if (File.Exists(path)) File.Delete(path);
    }

    private string GetPath(string id)
    {
        var safe = new string(id.Where(char.IsLetterOrDigit).ToArray());
        if (string.IsNullOrEmpty(safe)) safe = Guid.NewGuid().ToString("N");
        return Path.Combine(_directory, $"{safe}.json");
    }
}
