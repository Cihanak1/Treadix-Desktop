using Treadix.Application.Contracts;
using Treadix.Infrastructure.Services;

namespace Treadix.Desktop.DevExpress.Services;

/// <summary>
/// Aktif kullanıcı oturumunu taşır. Oturum yokken hiçbir zaman varsayılan Admin yetkisi vermez.
/// </summary>
public sealed class AppSessionContext
{
    public UserSessionDto? CurrentUser { get; private set; }
    public event EventHandler<UserSessionDto?>? SessionChanged;

    public bool IsAuthenticated => CurrentUser is not null;
    public long UserId => CurrentUser?.UserId ?? 0;
    public string Username => CurrentUser?.Username ?? string.Empty;
    public string FullName => CurrentUser?.FullName ?? "Oturum Açılmadı";
    public string RoleName => CurrentUser?.RoleName ?? "Guest";

    public void SetSession(UserSessionDto? session)
    {
        CurrentUser = session;
        SessionChanged?.Invoke(this, session);
    }

    public bool HasPermission(string requiredPermission)
    {
        if (CurrentUser is null)
            return false;
        return AuthAndRbacService.HasPermission(CurrentUser, requiredPermission);
    }
}
