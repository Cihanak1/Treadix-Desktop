using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Microsoft.Extensions.DependencyInjection;
using Treadix.Application.Contracts;
using Treadix.Desktop.DevExpress.Services;
using Treadix.Infrastructure.Services;

namespace Treadix.Desktop.DevExpress.Views.Auth;

public sealed class LoginForm : XtraForm
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly DevExpressThemeManager _themeManager;
    private readonly UserPreferencesStore _preferences;

    private readonly TextEdit _txtUsername = new();
    private readonly ButtonEdit _txtPassword = new();
    private readonly LabelControl _lblError = new();
    private readonly LabelControl _lblStatus = new();
    private readonly SimpleButton _btnLogin;
    private bool _passwordVisible;

    public UserSessionDto? AuthenticatedSession { get; private set; }

    public LoginForm(IServiceScopeFactory scopeFactory, UserPreferencesStore preferences, DevExpressThemeManager themeManager)
    {
        _scopeFactory = scopeFactory;
        _preferences = preferences;
        _themeManager = themeManager;

        Text = "Treadix ERP — Oturum Aç";
        Icon = BrandAssetProvider.CreateAppIcon();
        Size = new Size(460, 445);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;

        var root = new PanelControl
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(36, 28, 36, 24)
        };

        // Top Emerald Brand Bar
        var accentTop = new Panel { Dock = DockStyle.Top, Height = 4, BackColor = _themeManager.AccentPrimary };

        var pic = new PictureEdit
        {
            Image = BrandAssetProvider.CreateLogoBitmap(52),
            Size = new Size(52, 52),
            Location = new Point(36, 28),
            Properties = { BorderStyle = BorderStyles.NoBorder, ReadOnly = true, ShowMenu = false, SizeMode = PictureSizeMode.Zoom }
        };
        pic.BackColor = Color.Transparent;

        var lblTitle = new LabelControl
        {
            Text = "TREADIX ERP",
            Font = new Font("Segoe UI", 17f, FontStyle.Bold),
            Location = new Point(100, 28),
            AutoSizeMode = LabelAutoSizeMode.Default
        };
        lblTitle.Appearance.ForeColor = _themeManager.AccentPrimary;

        var lblSub = new LabelControl
        {
            Text = "Lastik Satış, Stok ve Cari Hesap Yönetimi",
            Font = new Font("Segoe UI", 9.2f),
            Location = new Point(100, 58),
            AutoSizeMode = LabelAutoSizeMode.Default
        };
        lblSub.Appearance.ForeColor = _themeManager.TextSecondary;

        var lblUser = new LabelControl { Text = "Kullanıcı Adı", Font = DevExpressThemeManager.UiLabelFont, Location = new Point(36, 108) };
        _txtUsername.Location = new Point(36, 130);
        _txtUsername.Size = new Size(372, 34);
        _txtUsername.Properties.Appearance.Font = new Font("Segoe UI", 10f);
        _txtUsername.Text = preferences.Current.DemoMode ? "admin" : string.Empty;
        _txtUsername.Properties.NullValuePrompt = "Kullanıcı adınızı girin...";
        _txtUsername.Properties.NullValuePromptShowForEmptyValue = true;
        GridStyleHelper.StyleEditor(_txtUsername, "Kullanıcı adınızı girin");

        var lblPass = new LabelControl { Text = "Şifre", Font = DevExpressThemeManager.UiLabelFont, Location = new Point(36, 178) };
        _txtPassword.Location = new Point(36, 200);
        _txtPassword.Size = new Size(372, 34);
        _txtPassword.Properties.Appearance.Font = new Font("Segoe UI", 10f);
        _txtPassword.Properties.UseSystemPasswordChar = true;
        _txtPassword.Text = preferences.Current.DemoMode ? "admin" : string.Empty;
        _txtPassword.Properties.NullValuePrompt = "Şifrenizi girin...";
        _txtPassword.Properties.NullValuePromptShowForEmptyValue = true;
        _txtPassword.Properties.Buttons[0].Kind = ButtonPredefines.Glyph;
        _txtPassword.Properties.Buttons[0].Caption = "Göster";
        _txtPassword.Properties.Buttons[0].Width = 58;
        GridStyleHelper.StyleEditor(_txtPassword, "Parolanızı girin");
        _txtPassword.ButtonClick += (_, _) => TogglePasswordVisibility();

        _lblError.Location = new Point(36, 242);
        _lblError.Size = new Size(372, 24);
        _lblError.AutoSizeMode = LabelAutoSizeMode.None;
        _lblError.Appearance.ForeColor = _themeManager.StatusDanger;
        _lblError.Font = new Font("Segoe UI", 8.8f, FontStyle.Bold);
        _lblError.Text = string.Empty;

        _btnLogin = TreadixButtonStyles.CreateButton("Giriş Yap", ButtonVariant.Primary, async (s, _) =>
            await TreadixButtonStyles.RunAsync((SimpleButton)s!, TryLoginAsync, "Doğrulanıyor...", false), "check", 372, "Treadix oturumunu başlat (Enter)");
        _btnLogin.Location = new Point(36, 274);
        _btnLogin.Height = 40;
        _btnLogin.Appearance.Font = new Font("Segoe UI", 10f, FontStyle.Bold);

        _lblStatus.Location = new Point(36, 322);
        _lblStatus.Size = new Size(372, 20);
        _lblStatus.AutoSizeMode = LabelAutoSizeMode.None;
        _lblStatus.Appearance.ForeColor = _themeManager.TextMuted;
        _lblStatus.Font = new Font("Segoe UI", 8.5f);
        _lblStatus.Text = string.Empty;

        var lblEnv = new LabelControl
        {
            Text = preferences.Current.DemoMode
                ? "Akademik Demo Ortamı — Varsayılan Giriş: admin / admin"
                : "Kurumsal Veritabanı Modu (PostgreSQL)",
            Font = new Font("Segoe UI", 8.5f, FontStyle.Italic),
            Location = new Point(36, 354),
            AutoSizeMode = LabelAutoSizeMode.Default
        };
        lblEnv.Appearance.ForeColor = _themeManager.TextMuted;

        root.Controls.AddRange([pic, lblTitle, lblSub, lblUser, _txtUsername, lblPass, _txtPassword, _lblError, _btnLogin, _lblStatus, lblEnv]);
        Controls.Add(root);
        Controls.Add(accentTop);
        AcceptButton = _btnLogin;
    }

    private void TogglePasswordVisibility()
    {
        _passwordVisible = !_passwordVisible;
        _txtPassword.Properties.UseSystemPasswordChar = !_passwordVisible;
        _txtPassword.Properties.Buttons[0].Caption = _passwordVisible ? "Gizle" : "Göster";
    }

    private async Task TryLoginAsync()
    {
        _lblError.Text = string.Empty;
        _lblStatus.Text = "Kimlik bilgileri doğrulanıyor...";
        _btnLogin.Enabled = false;
        Cursor = Cursors.WaitCursor;
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var auth = scope.ServiceProvider.GetRequiredService<AuthAndRbacService>();
            var res = await auth.LoginAsync(_txtUsername.Text, _txtPassword.Text);
            if (!res.Success || res.Session is null)
            {
                _lblError.Text = res.ErrorMessage ?? "Kullanıcı adı veya şifre hatalı.";
                _lblStatus.Text = string.Empty;
                return;
            }

            AuthenticatedSession = res.Session;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            _lblError.Text = ex.Message;
            _lblStatus.Text = string.Empty;
        }
        finally
        {
            if (!IsDisposed)
            {
                _btnLogin.Enabled = true;
                Cursor = Cursors.Default;
            }
        }
    }
}
