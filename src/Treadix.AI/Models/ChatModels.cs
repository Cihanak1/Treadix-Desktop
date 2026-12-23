using Treadix.Application.Contracts;

namespace Treadix.AI.Models;

public sealed class ChatMessage
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Role { get; set; } = "user"; // "user" | "assistant" | "system"
    public string Content { get; set; } = string.Empty;
    public DateTimeOffset TimestampUtc { get; set; } = DateTimeOffset.UtcNow;
    public string? DataSummaryHeader { get; set; }
}

public sealed class ChatConversation
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = "Yeni Sohbet";
    public string DataSourceLabel { get; set; } = "Akademik Demo (120 Ürün)";
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public List<ChatMessage> Messages { get; set; } = [];
}

public sealed record ChatContext(
    UserSessionDto UserSession,
    string ActiveModule = "Genel",
    string? AdditionalContext = null);

public sealed record AiAssistantSettings(
    string BaseUrl = "http://localhost:11434",
    string Model = "qwen3.5:4b",
    int TimeoutSeconds = 90,
    bool Enabled = true);

public sealed record AiHealthStatus(
    bool IsReachable,
    IReadOnlyList<string> AvailableModels,
    bool SelectedModelAvailable,
    string StatusMessage);
