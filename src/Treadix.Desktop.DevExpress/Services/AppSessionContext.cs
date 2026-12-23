using Treadix.Application.Contracts;
using Treadix.Infrastructure.Services;

namespace Treadix.Desktop.DevExpress.Services;

public sealed class AppSessionContext
{
    public UserSessionDto? CurrentUser { get; private set; }
    public event EventHandler<UserSessionDto?>? SessionChanged;

    public long UserId => CurrentUser?.UserId ?? 1;
    public string Username => CurrentUser?.Username ?? "admin";
    public string FullName => CurrentUser?.FullName ?? "Sistem Yöneticisi";
    public string RoleName => CurrentUser?.RoleName ?? "Admin";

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
