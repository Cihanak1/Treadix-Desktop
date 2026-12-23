using System.Drawing;
using DevExpress.XtraEditors;
using Microsoft.Extensions.DependencyInjection;
using Treadix.Application.Contracts;
using Treadix.Desktop.DevExpress.Services;
using Treadix.Domain.Enums;
using Treadix.Hardware.Printing;
using Treadix.Infrastructure.Services;

namespace Treadix.Desktop.DevExpress.Views.Hardware;

public sealed class HardwareAndLabelView : BaseModuleControl
{
    private readonly LookUpEdit _cmbProduct = new();
    private readonly ComboBoxEdit _cmbProtocol = new();
    private readonly TextEdit _txtPrinterName = new();
    private readonly MemoEdit _txtPreview = new();
    private IReadOnlyList<ProductCatalogItemDto> _products = [];

    public override string ModuleTitle => "Barkod ve Termal Etiket";
    public override string ModuleSubtitle => "ZPL II / EPL / ESC-POS termal etiket komut üretimi, önizleme ve ham yazıcı gönderimi";

    public HardwareAndLabelView(
        IServiceScopeFactory scopeFactory,
        AppSessionContext session,
        UiNotificationService notifications,
        DevExpressThemeManager themeManager,
        UserPreferencesStore preferences)
        : base(scopeFactory, session, notifications, themeManager)
    {
        var toolbar = GridStyleHelper.CreateToolbarPanel(50);
        var flow = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, WrapContents = false, BackColor = Color.Transparent };

        _cmbProduct.Width = 240;
        _cmbProduct.Properties.DisplayMember = "Code";
        _cmbProduct.Properties.ValueMember = "Id";
        _cmbProduct.EditValueChanged += (_, _) => RenderLabelPreview();

        _cmbProtocol.Width = 120;
        _cmbProtocol.Properties.TextEditStyle = global::DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbProtocol.Properties.Items.AddRange(new object[] { PrinterProtocol.Zpl2, PrinterProtocol.Epl, PrinterProtocol.EscPos });
        _cmbProtocol.SelectedIndex = 0;
        _cmbProtocol.SelectedIndexChanged += (_, _) => RenderLabelPreview();

        _txtPrinterName.Width = 180;
        _txtPrinterName.Text = preferences.Current.DefaultPrinterName;
        _txtPrinterName.Properties.NullValuePrompt = "Windows Yazıcı Adı";
        _txtPrinterName.Properties.NullValuePromptShowForEmptyValue = true;

        flow.Controls.Add(new LabelControl { Text = "Ürün:", Margin = new Padding(0, 7, 6, 0) });
        flow.Controls.Add(_cmbProduct);
        flow.Controls.Add(new LabelControl { Text = "Dil:", Margin = new Padding(10, 7, 6, 0) });
        flow.Controls.Add(_cmbProtocol);
        flow.Controls.Add(GridStyleHelper.CreateToolbarButton("Önizle", (_, _) => RenderLabelPreview(), primary: true, width: 92));
        flow.Controls.Add(new LabelControl { Text = "Yazıcı:", Margin = new Padding(10, 7, 6, 0) });
        flow.Controls.Add(_txtPrinterName);
        flow.Controls.Add(GridStyleHelper.CreateToolbarButton("Yazıcıya Gönder", (_, _) => SendToPrinter(), width: 126));

        toolbar.Controls.Add(flow);

        _txtPreview.Dock = DockStyle.Fill;
        _txtPreview.Properties.ReadOnly = true;
        _txtPreview.Font = DevExpressThemeManager.MonoFont;

        var host = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 8, 12, 12) };
        host.Controls.Add(_txtPreview);

        Controls.Add(host);
        Controls.Add(toolbar);
    }

    public override async Task RefreshDataAsync(CancellationToken ct = default)
    {
        await RunSafeAsync(async token =>
        {
            using var scope = ScopeFactory.CreateScope();
            var catalog = scope.ServiceProvider.GetRequiredService<ProductCatalogService>();
            _products = (await catalog.SearchAsync(new ProductFilterQuery(PageSize: 100), token)).Items;
            _cmbProduct.Properties.DataSource = _products;
            if (_products.Count > 0 && _cmbProduct.EditValue is null) _cmbProduct.EditValue = _products[0].Id;
            RenderLabelPreview();
        });
    }

    private void RenderLabelPreview()
    {
        if (_cmbProduct.EditValue is not long pid) return;
        var p = _products.FirstOrDefault(x => x.Id == pid);
        if (p is null) return;

        using var scope = ScopeFactory.CreateScope();
        var engine = scope.ServiceProvider.GetRequiredService<LabelDesignerEngine>();
        var protocol = _cmbProtocol.SelectedItem is PrinterProtocol pr ? pr : PrinterProtocol.Zpl2;

        var data = new LabelRenderData(
            p.Code,
            p.BrandName,
            p.TireSize,
            p.Barcodes.FirstOrDefault() ?? p.Code,
            $"{p.SalePrice:N2} TL",
            string.IsNullOrEmpty(p.Dot) ? "0000" : p.Dot);

        _txtPreview.Text = engine.Render(protocol, data);
    }

    private void SendToPrinter()
    {
        if (string.IsNullOrWhiteSpace(_txtPrinterName.Text))
        {
            Notifications.Warning("Yazıcı Seçilmedi", "Lütfen geçerli bir Windows termal yazıcı adı girin.");
            return;
        }
        using var scope = ScopeFactory.CreateScope();
        var printer = scope.ServiceProvider.GetRequiredService<IRawPrinter>();
        var ok = printer.SendRawString(_txtPrinterName.Text.Trim(), _txtPreview.Text, "Treadix Etiket");
        if (ok) Notifications.Success("Yazdırma Gönderildi", _txtPrinterName.Text.Trim());
        else Notifications.Warning("Yazdırma Başarısız", "Belirtilen yazıcı bulunamadı veya erişilemedi.");
    }
}
