using System.Drawing;
using System.Drawing.Drawing2D;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using DevExpress.XtraTab;
using Microsoft.Extensions.DependencyInjection;
using Treadix.Application.Contracts;
using Treadix.Desktop.DevExpress.Services;
using Treadix.Domain.Enums;
using Treadix.Hardware.Printing;
using Treadix.Infrastructure.Services;
using ZXing;
using ZXing.Common;

namespace Treadix.Desktop.DevExpress.Views.Hardware;

public sealed class HardwareAndLabelView : BaseModuleControl
{
    private readonly XtraTabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly LookUpEdit _cmbProduct = new();
    private readonly ComboBoxEdit _cmbLabelSize = new();
    private readonly ComboBoxEdit _cmbProtocol = new();
    private readonly SpinEdit _spCopies = new() { Value = 1 };
    private readonly TextEdit _txtPrinterName = new();
    private readonly PictureEdit _picLabelPreview = new();
    private readonly MemoEdit _txtRawCommands = new();

    private IReadOnlyList<ProductCatalogItemDto> _products = [];

    public override string ModuleTitle => "Barkod ve Termal Etiket Tasarımı";
    public override string ModuleSubtitle => "Görsel lastik etiketi önizleme, Code-128 barkod üretimi ve ZPL II / EPL / ESC-POS yazdırma";

    public HardwareAndLabelView(
        IServiceScopeFactory scopeFactory,
        AppSessionContext session,
        UiNotificationService notifications,
        DevExpressThemeManager themeManager,
        UserPreferencesStore preferences)
        : base(scopeFactory, session, notifications, themeManager)
    {
        var tabVisual = new XtraTabPage { Text = "Görsel Etiket Tasarımı ve Yazdırma" };
        var tabAdvanced = new XtraTabPage { Text = "Gelişmiş (Ham ZPL / EPL / ESC-POS Komutları)" };

        // Left settings + Right visual thermal label preview
        var split = new SplitContainerControl { Dock = DockStyle.Fill, SplitterPosition = 380, FixedPanel = SplitFixedPanel.Panel1 };

        LookUpHelper.ConfigureProductLookUp(_cmbProduct, showPurchasePrice: false, showSalePrice: true, nullText: "Etiket basılacak ürünü seçin...");
        _cmbProduct.EditValueChanged += (_, _) => RenderLabelAndCommands();

        _cmbLabelSize.Properties.TextEditStyle = global::DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbLabelSize.Properties.Items.AddRange(new object[] { "60 x 40 mm (Standart)", "80 x 50 mm (Geniş)", "100 x 60 mm (Depo Raf)" });
        _cmbLabelSize.SelectedIndex = 0;
        GridStyleHelper.StyleEditor(_cmbLabelSize, "Termal etiket kağıt ölçüsü");
        _cmbLabelSize.SelectedIndexChanged += (_, _) => RenderLabelAndCommands();

        _cmbProtocol.Properties.TextEditStyle = global::DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbProtocol.Properties.Items.AddRange(new object[] { "ZPL II (Zebra Termal)", "EPL (Eltron Masaüstü)", "ESC/POS (Fiş / Termal)" });
        _cmbProtocol.SelectedIndex = 0;
        GridStyleHelper.StyleEditor(_cmbProtocol, "Termal yazıcı komut dili");
        _cmbProtocol.SelectedIndexChanged += (_, _) => RenderLabelAndCommands();

        _spCopies.Properties.MinValue = 1;
        _spCopies.Properties.MaxValue = 100;
        _spCopies.Properties.IsFloatValue = false;
        GridStyleHelper.StyleEditor(_spCopies, "Basılacak kopya adedi");

        _txtPrinterName.Text = preferences.Current.DefaultPrinterName;
        _txtPrinterName.Properties.NullValuePrompt = "Windows Termal Yazıcı Adı";
        _txtPrinterName.Properties.NullValuePromptShowForEmptyValue = true;
        GridStyleHelper.StyleEditor(_txtPrinterName, "Windows üzerinde kurulu termal yazıcı adı");

        var layout = new LayoutControl { Dock = DockStyle.Fill, Padding = new Padding(10) };
        layout.Root.GroupBordersVisible = false;
        var grp = layout.Root.AddGroup("Etiket ve Yazıcı Ayarları");
        grp.AddItem("Lastik Ürünü (SKU)", _cmbProduct);
        grp.AddItem("Etiket Boyutu", _cmbLabelSize);
        grp.AddItem("Yazıcı Dili", _cmbProtocol);
        grp.AddItem("Yazdırma Adedi", _spCopies);
        grp.AddItem("Hedef Yazıcı", _txtPrinterName);

        var btnPrint = GridStyleHelper.CreateToolbarButton("Termal Yazıcıya Gönder", (_, _) => SendToPrinter(), primary: true, width: 220);
        btnPrint.Height = 36;
        grp.AddItem("", btnPrint);

        var lblNotice = new LabelControl
        {
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Font = new Font("Segoe UI", 8.2f, FontStyle.Italic),
            Text = "Not: Sağdaki görsel önizleme, 203/300 DPI termal etiket düzeninin temsili çıktısıdır. Fiziksel yazıcı kafası ve kağıt sensörüne göre kenar boşluklarında küçük sapmalar olabilir."
        };
        grp.AddItem("", lblNotice);

        split.Panel1.Controls.Add(layout);

        var previewGroup = new GroupControl { Text = "Canlı Termal Etiket Önizlemesi", Dock = DockStyle.Fill, Padding = new Padding(18) };
        _picLabelPreview.Dock = DockStyle.Fill;
        _picLabelPreview.Properties.ReadOnly = true;
        _picLabelPreview.Properties.ShowMenu = false;
        _picLabelPreview.Properties.BorderStyle = BorderStyles.NoBorder;
        _picLabelPreview.Properties.SizeMode = PictureSizeMode.Zoom;
        previewGroup.Controls.Add(_picLabelPreview);
        split.Panel2.Controls.Add(previewGroup);

        tabVisual.Controls.Add(split);

        // Tab 2: Raw Commands
        _txtRawCommands.Dock = DockStyle.Fill;
        _txtRawCommands.Properties.ReadOnly = true;
        _txtRawCommands.Font = DevExpressThemeManager.MonoFont;
        var rawHost = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12) };
        rawHost.Controls.Add(_txtRawCommands);
        tabAdvanced.Controls.Add(rawHost);

        _tabs.TabPages.AddRange([tabVisual, tabAdvanced]);
        Controls.Add(_tabs);
    }

    public override async Task RefreshDataAsync(CancellationToken ct = default)
    {
        await RunSafeAsync(async token =>
        {
            using var scope = ScopeFactory.CreateScope();
            var catalog = scope.ServiceProvider.GetRequiredService<ProductCatalogService>();
            _products = (await catalog.SearchAsync(new ProductFilterQuery(PageSize: 150), token)).Items;
            _cmbProduct.Properties.DataSource = _products;
            if (_products.Count > 0 && _cmbProduct.EditValue is null) _cmbProduct.EditValue = _products[0].Id;
            RenderLabelAndCommands();
        });
    }

    private void RenderLabelAndCommands()
    {
        if (_cmbProduct.EditValue is not long pid) return;
        var p = _products.FirstOrDefault(x => x.Id == pid);
        if (p is null) return;

        var barcodeText = p.Barcodes.FirstOrDefault() ?? p.Code;
        var dotText = string.IsNullOrEmpty(p.Dot) ? "0000" : p.Dot;
        var priceText = $"{p.SalePrice:N2} ₺";

        using (var scope = ScopeFactory.CreateScope())
        {
            var engine = scope.ServiceProvider.GetRequiredService<LabelDesignerEngine>();
            var protocol = _cmbProtocol.SelectedIndex switch
            {
                1 => PrinterProtocol.Epl,
                2 => PrinterProtocol.EscPos,
                _ => PrinterProtocol.Zpl2
            };
            var data = new LabelRenderData(p.Code, p.BrandName, p.TireSize, barcodeText, $"{p.SalePrice:N2} TL", dotText);
            _txtRawCommands.Text = engine.Render(protocol, data);
        }

        var oldImg = _picLabelPreview.Image;
        _picLabelPreview.Image = RenderVisualLabelBitmap(p, barcodeText, dotText, priceText);
        oldImg?.Dispose();
    }

    private Bitmap RenderVisualLabelBitmap(ProductCatalogItemDto p, string barcodeText, string dotText, string priceText)
    {
        var (w, h) = _cmbLabelSize.SelectedIndex switch
        {
            1 => (560, 360),
            2 => (640, 390),
            _ => (480, 320)
        };

        var bmp = new Bitmap(w, h);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.Clear(Color.White);

        using var borderPen = new Pen(Color.FromArgb(30, 41, 59), 2.5f);
        g.DrawRectangle(borderPen, 6, 6, w - 12, h - 12);

        // Header bar
        using var brandBrush = new SolidBrush(Color.FromArgb(13, 122, 95));
        g.FillRectangle(brandBrush, 8, 8, w - 16, 44);
        using var whiteFont = new Font("Segoe UI", 14f, FontStyle.Bold);
        using var smallWhiteFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        g.DrawString(p.BrandName, whiteFont, Brushes.White, 18, 16);
        var seasonSize = g.MeasureString(p.SeasonName.ToUpperInvariant(), smallWhiteFont);
        g.DrawString(p.SeasonName.ToUpperInvariant(), smallWhiteFont, Brushes.White, w - seasonSize.Width - 20, 21);

        // Tire Size & Pattern
        using var sizeFont = new Font("Consolas", 22f, FontStyle.Bold);
        using var subFont = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        using var metaFont = new Font("Consolas", 10f, FontStyle.Regular);
        using var priceFont = new Font("Consolas", 18f, FontStyle.Bold);

        g.DrawString(p.TireSize, sizeFont, Brushes.Black, 18, 62);
        g.DrawString(p.PatternName, subFont, Brushes.DimGray, 20, 102);
        g.DrawString($"SKU: {p.Code}   |   DOT: {dotText}", metaFont, Brushes.Black, 20, 128);

        // Price Badge
        var priceRect = new Rectangle(w - 190, 118, 172, 42);
        using var priceBg = new SolidBrush(Color.FromArgb(241, 245, 249));
        g.FillRectangle(priceBg, priceRect);
        g.DrawRectangle(Pens.DarkSlateGray, priceRect);
        var pSz = g.MeasureString(priceText, priceFont);
        g.DrawString(priceText, priceFont, Brushes.Black, priceRect.X + (priceRect.Width - pSz.Width) / 2f, priceRect.Y + 6);

        // Real Code-128 Barcode via ZXing.Net BitMatrix
        var writer = new BarcodeWriterGeneric
        {
            Format = BarcodeFormat.CODE_128,
            Options = new EncodingOptions { Width = w - 48, Height = 84, Margin = 2, PureBarcode = true }
        };
        var matrix = writer.Encode(barcodeText);
        var barY = h - 122;
        var barX = 24;
        var scaleX = (float)(w - 48) / matrix.Width;
        for (var x = 0; x < matrix.Width; x++)
        {
            if (matrix[x, 0])
            {
                g.FillRectangle(Brushes.Black, barX + x * scaleX, barY, Math.Max(1f, scaleX), 76);
            }
        }

        // Barcode Digits Footer
        using var bcFont = new Font("Consolas", 11f, FontStyle.Bold);
        var bcSz = g.MeasureString(barcodeText, bcFont);
        g.DrawString(barcodeText, bcFont, Brushes.Black, (w - bcSz.Width) / 2f, barY + 80);

        return bmp;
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
        var copies = Math.Max(1, (int)_spCopies.Value);
        var ok = true;
        for (var i = 0; i < copies; i++)
        {
            if (!printer.SendRawString(_txtPrinterName.Text.Trim(), _txtRawCommands.Text, $"Treadix Etiket ({i + 1}/{copies})"))
            {
                ok = false;
                break;
            }
        }
        if (ok) Notifications.Success("Yazdırma Gönderildi", $"{_txtPrinterName.Text.Trim()} ({copies} adet)");
        else Notifications.Warning("Yazdırma Başarısız", "Belirtilen yazıcı bulunamadı veya fiziksel yazıcı bağlı değil.");
    }
}
