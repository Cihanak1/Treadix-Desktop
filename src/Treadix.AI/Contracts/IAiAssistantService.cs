using Treadix.AI.Models;
using Treadix.Application.Contracts;

namespace Treadix.AI.Contracts;

public interface IAiAssistantService
{
    Task<AiHealthStatus> CheckHealthAsync(AiAssistantSettings settings, CancellationToken ct = default);

    IAsyncEnumerable<string> StreamReplyAsync(
        ChatConversation conversation,
        string userPrompt,
        ChatContext context,
        AiAssistantSettings settings,
        CancellationToken ct = default);

    Task<string> GetReplyAsync(
        ChatConversation conversation,
        string userPrompt,
        ChatContext context,
        AiAssistantSettings settings,
        CancellationToken ct = default);
}

public interface ITreadixDataContextProvider
{
    Task<(bool Blocked, string? BlockReason, string VerifiedDataBlock)> BuildAuthorizedReadOnlyContextAsync(
        string userPrompt,
        UserSessionDto session,
        CancellationToken ct = default);
}
