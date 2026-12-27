using DevExpress.XtraEditors;
using Microsoft.Extensions.DependencyInjection;
using Treadix.Desktop.DevExpress.Services;

namespace Treadix.Desktop.DevExpress.Views;

/// <summary>
/// Tüm Treadix modül ekranlarının türediği soyut temel kontrol (Inheritance + Abstraction + Polymorphism).
/// </summary>
public abstract class BaseModuleControl : XtraUserControl
{
    protected IServiceScopeFactory ScopeFactory { get; }
    protected AppSessionContext Session { get; }
    protected UiNotificationService Notifications { get; }
    protected DevExpressThemeManager ThemeManager { get; }

    private CancellationTokenSource? _loadCts;

    public abstract string ModuleTitle { get; }
    public virtual string ModuleSubtitle => "Treadix Kurumsal Lastik ve Depo Yönetimi";

    protected BaseModuleControl(
        IServiceScopeFactory scopeFactory,
        AppSessionContext session,
        UiNotificationService notifications,
        DevExpressThemeManager themeManager)
    {
        ScopeFactory = scopeFactory;
        Session = session;
        Notifications = notifications;
        ThemeManager = themeManager;

        Dock = DockStyle.Fill;
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = DevExpressThemeManager.UiBodyFont;

        ThemeManager.ThemeChanged += OnThemeManagerChanged;
    }

    protected CancellationToken ResetOperationToken()
    {
        _loadCts?.Cancel();
        _loadCts?.Dispose();
        _loadCts = new CancellationTokenSource();
        return _loadCts.Token;
    }

    public virtual Task RefreshDataAsync(CancellationToken ct = default) => Task.CompletedTask;
    public virtual void ApplyGlobalSearch(string searchText) { }
    public virtual void OnNewRequested() { }
    public virtual void OnEditRequested() { }
    public virtual void OnDeleteRequested() { }
    public virtual void OnPrintRequested() { }
    protected virtual void OnThemeChanged(bool isDark) { }

    protected async Task RunSafeAsync(Func<CancellationToken, Task> action, string? errorTitle = null)
    {
        await RunSafeOutcomeAsync(action, errorTitle);
    }

    protected Task<ButtonActionOutcome> RunSafeOutcomeAsync(Func<CancellationToken, Task> action, string? errorTitle = null)
    {
        return RunSafeOutcomeAsync(async ct =>
        {
            await action(ct);
            return ButtonActionOutcome.Success;
        }, errorTitle);
    }

    protected async Task<ButtonActionOutcome> RunSafeOutcomeAsync(Func<CancellationToken, Task<ButtonActionOutcome>> action, string? errorTitle = null)
    {
        var ct = ResetOperationToken();
        try
        {
            Cursor = Cursors.WaitCursor;
            return await action(ct);
        }
        catch (OperationCanceledException)
        {
            return ButtonActionOutcome.Cancelled;
        }
        catch (Exception ex)
        {
            Notifications.Error(errorTitle ?? ModuleTitle, UserFriendlyErrorMapper.LogAndFormat(ex, errorTitle ?? ModuleTitle));
            return ButtonActionOutcome.Error;
        }
        finally
        {
            if (!IsDisposed)
                Cursor = Cursors.Default;
        }
    }

    private void OnThemeManagerChanged(object? sender, bool isDark)
    {
        if (!IsDisposed)
            OnThemeChanged(isDark);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ThemeManager.ThemeChanged -= OnThemeManagerChanged;
            _loadCts?.Cancel();
            _loadCts?.Dispose();
        }
        base.Dispose(disposing);
    }
}
