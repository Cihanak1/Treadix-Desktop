using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using Microsoft.Extensions.DependencyInjection;
using Treadix.Desktop.DevExpress.Services;
using Treadix.Infrastructure.Services;

namespace Treadix.Desktop.DevExpress.Views.Settings;

public sealed class SettingsView : BaseModuleControl
{
    private readonly UserPreferencesStore _preferences;
    private readonly ComboBoxEdit _cmbTheme = new();
    private readonly CheckEdit _chkDemoMode = new() { Text = "Akademik Demo Modu (Yerel SQLite)" };
    private readonly TextEdit _txtPgUrl = new();
    private readonly TextEdit _txtPrinter = new();
    private readonly ComboBoxEdit _cmbLabelLang = new();
    private readonly TextEdit _txtComPort = new();
    private readonly TextEdit _txtOllamaUrl = new();
    private readonly TextEdit _txtOllamaModel = new();
    private readonly SpinEdit _spOllamaTimeout = new();
    private readonly CheckEdit _chkAiEnabled = new() { Text = "Treadix AI Asistanı Etkinleştir" };

    public override string ModuleTitle => "Sistem Ayarları ve Hakkında";
    public override string ModuleSubtitle => "Veritabanı, tema, yazıcı, barkod ve Ollama AI yapılandırması";

    public SettingsView(
        IServiceScopeFactory scopeFactory,
        AppSessionContext session,
        UiNotificationService notifications,
        DevExpressThemeManager themeManager,
        UserPreferencesStore preferences)
        : base(scopeFactory, session, notifications, themeManager)
    {
        _preferences = preferences;

        _cmbTheme.Properties.TextEditStyle = global::DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbTheme.Properties.Items.AddRange(new object[] { "Açık Tema (WXI)", "Koyu Tema (WXI Darkness)" });

        _cmbLabelLang.Properties.TextEditStyle = global::DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbLabelLang.Properties.Items.AddRange(new object[] { "ZPL", "EPL", "ESC-POS" });

        _spOllamaTimeout.Properties.MinValue = 10;
        _spOllamaTimeout.Properties.MaxValue = 300;
        _spOllamaTimeout.Properties.IsFloatValue = false;

        var layout = new LayoutControl { Dock = DockStyle.Fill, Padding = new Padding(12) };
        var root = layout.Root;
        root.GroupBordersVisible = false;

        var gGen = root.AddGroup("Görünüm ve Veritabanı");
        gGen.AddItem("Tema (WXI / WXI Darkness)", _cmbTheme);
        gGen.AddItem("", _chkDemoMode);
        gGen.AddItem("PostgreSQL Bağlantı Adresi", _txtPgUrl);

        var gHw = root.AddGroup("Yazıcı ve Barkod Ayarları");
        gHw.AddItem("Varsayılan Termal Yazıcı", _txtPrinter);
        gHw.AddItem("Etiket Dili", _cmbLabelLang);
        gHw.AddItem("Barkod Okuyucu COM Port", _txtComPort);

        var gAi = root.AddGroup("Treadix AI Asistan (Yerel Ollama)");
        gAi.AddItem("", _chkAiEnabled);
        gAi.AddItem("Ollama API Adresi", _txtOllamaUrl);
        gAi.AddItem("Varsayılan Model", _txtOllamaModel);
        gAi.AddItem("Zaman Aşımı (Saniye)", _spOllamaTimeout);

        var gAbout = root.AddGroup("Uygulama Hakkında");
        var lblAbout = new LabelControl
        {
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Text = "Treadix — Lastik Satış, Stok ve Cari Hesap Yönetim Sistemi (v1.0.0)\n" +
                   "Geliştirici: 250541107 Cihan AKALIN — Fırat Üniversitesi Teknoloji Fakültesi Yazılım Mühendisliği (2. Sınıf)\n" +
                   "Ders: YMH219 Nesne Tabanlı Programlama | Altyapı: .NET 10 LTS, DevExpress WinForms 26.2.3, PostgreSQL 16 / SQLite, PDFsharp, ClosedXML, Ollama\n" +
                   "Not: Bu ortam akademik demo verileriyle izole çalışmaktadır; üretim lisans sunucusuna veya gerçek müşteri verilerine bağlanmaz."
        };
        gAbout.AddItem("", lblAbout);

        GridStyleHelper.StyleEditor(_cmbTheme, "Açık (WXI) veya Koyu (WXI Darkness) tema seçimi");
        GridStyleHelper.StyleEditor(_txtPgUrl, "PostgreSQL bağlantı dizesi (Demo modu kapalıyken)");
        GridStyleHelper.StyleEditor(_txtPrinter, "Varsayılan termal etiket yazıcısı");
        GridStyleHelper.StyleEditor(_txtComPort, "Seri port barkod okuyucu (örn: COM3)");
        GridStyleHelper.StyleEditor(_txtOllamaUrl, "Yerel Ollama sunucu adresi (varsayılan: http://localhost:11434)");
        GridStyleHelper.StyleEditor(_txtOllamaModel, "Kullanılacak yerel dil modeli (örn: qwen3.5:4b)");

        var toolbar = GridStyleHelper.CreateToolbarPanel(50);
        var flow = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, WrapContents = false, BackColor = Color.Transparent };
        flow.Controls.Add(TreadixButtonStyles.CreateButton("Ayarları Kaydet", ButtonVariant.Primary, (_, _) => SavePreferences(), "save", 142, "Tüm sistem ve tema tercihlerini kaydet"));
        flow.Controls.Add(TreadixButtonStyles.CreateButton("Şifremi Değiştir", ButtonVariant.Secondary, async (_, _) => await ChangeMyPasswordAsync(), "lock", 144, "Aktif kullanıcı parolasını güncelle"));
        toolbar.Controls.Add(flow);

        Controls.Add(layout);
        Controls.Add(toolbar);
        LoadFromStore();
    }

    protected override void OnThemeChanged(bool isDark)
    {
        _cmbTheme.EditValue = isDark ? "Koyu Tema (WXI Darkness)" : "Açık Tema (WXI)";
    }

    public override Task RefreshDataAsync(CancellationToken ct = default)
    {
        _cmbTheme.EditValue = ThemeManager.IsDark ? "Koyu Tema (WXI Darkness)" : "Açık Tema (WXI)";
        return Task.CompletedTask;
    }

    private void LoadFromStore()
    {
        var p = _preferences.Current;
        _cmbTheme.EditValue = string.Equals(p.ThemeMode, "Dark", StringComparison.OrdinalIgnoreCase)
            ? "Koyu Tema (WXI Darkness)"
            : "Açık Tema (WXI)";
        _chkDemoMode.Checked = p.DemoMode;
        _txtPgUrl.Text = p.DatabaseUrl;
        _txtPrinter.Text = p.DefaultPrinterName;
        _cmbLabelLang.EditValue = p.LabelLanguage;
        _txtComPort.Text = p.BarcodeComPort;
        _chkAiEnabled.Checked = p.AiAssistantEnabled;
        _txtOllamaUrl.Text = p.OllamaBaseUrl;
        _txtOllamaModel.Text = p.OllamaModel;
        _spOllamaTimeout.Value = Math.Clamp(p.OllamaTimeoutSeconds, 10, 300);
    }

    private void SavePreferences()
    {
        var p = _preferences.Current;
        p.ThemeMode = _cmbTheme.Text.Contains("Koyu", StringComparison.OrdinalIgnoreCase) ? "Dark" : "Light";
        p.DemoMode = _chkDemoMode.Checked;
        p.DatabaseProvider = _chkDemoMode.Checked ? "sqlite" : "postgresql";
        p.DatabaseUrl = _txtPgUrl.Text.Trim();
        p.DefaultPrinterName = _txtPrinter.Text.Trim();
        p.LabelLanguage = _cmbLabelLang.Text;
        p.BarcodeComPort = _txtComPort.Text.Trim();
        p.AiAssistantEnabled = _chkAiEnabled.Checked;
        p.OllamaBaseUrl = string.IsNullOrWhiteSpace(_txtOllamaUrl.Text) ? "http://localhost:11434" : _txtOllamaUrl.Text.Trim();
        p.OllamaModel = string.IsNullOrWhiteSpace(_txtOllamaModel.Text) ? "qwen3.5:4b" : _txtOllamaModel.Text.Trim();
        p.OllamaTimeoutSeconds = (int)_spOllamaTimeout.Value;

        _preferences.Save();
        ThemeManager.ApplyTheme(p.ThemeMode == "Dark", persist: false);
        Notifications.Success("Ayarlar Kaydedildi", "Tercihler kalıcı olarak kaydedildi.");
    }

    private async Task ChangeMyPasswordAsync()
    {
        var cur = XtraInputBox.Show("Mevcut şifrenizi girin:", "Şifre Değiştir", "");
        if (string.IsNullOrEmpty(cur)) return;
        var next = XtraInputBox.Show("Yeni şifrenizi girin (en az 6 karakter):", "Şifre Değiştir", "");
        if (string.IsNullOrEmpty(next)) return;

        await RunSafeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var auth = scope.ServiceProvider.GetRequiredService<AuthAndRbacService>();
            await auth.ChangeOwnPasswordAsync(Session.UserId, cur, next, ct);
            Notifications.Success("Şifre Değiştirildi", "Hesap şifreniz güvenle güncellendi.");
        });
    }
}
