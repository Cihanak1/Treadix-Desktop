using DevExpress.XtraEditors;
using Microsoft.Extensions.DependencyInjection;
using Treadix.Desktop.DevExpress.Services;

namespace Treadix.Desktop.DevExpress.Views;

public sealed class PlaceholderModuleControl : BaseModuleControl
{
    private readonly string _title;
    private readonly LabelControl _label;

    public override string ModuleTitle => _title;

    public PlaceholderModuleControl(
        string title,
        IServiceScopeFactory scopeFactory,
        AppSessionContext session,
        UiNotificationService notifications,
        DevExpressThemeManager themeManager)
        : base(scopeFactory, session, notifications, themeManager)
    {
        _title = title;
        Padding = new Padding(24);
        _label = new LabelControl
        {
            Text = $"{title} modülü yükleniyor...",
            Font = DevExpressThemeManager.UiSectionFont,
            Dock = DockStyle.Top
        };
        Controls.Add(_label);
    }
}
