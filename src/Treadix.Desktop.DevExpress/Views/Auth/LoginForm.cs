using System.Drawing;
using DevExpress.XtraEditors;
using Microsoft.Extensions.DependencyInjection;
using Treadix.Application.Contracts;
using Treadix.Desktop.DevExpress.Services;
using Treadix.Infrastructure.Services;

namespace Treadix.Desktop.DevExpress.Views.Auth;

public sealed class LoginForm : XtraForm
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TextEdit _txtUsername = new();
    private readonly TextEdit _txtPassword = new();
    private readonly LabelControl _lblError = new();
    private readonly SimpleButton _btnLogin;

    public UserSessionDto? AuthenticatedSession { get; private set; }

    public LoginForm(IServiceScopeFactory scopeFactory, UserPreferencesStore preferences)
    {
        _scopeFactory = scopeFactory;

        Text = "Treadix ERP — Kullanıcı Girişi";
        Icon = BrandAssetProvider.CreateAppIcon();
        Size = new Size(440, 390);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;

        var root = new PanelControl
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(32, 24, 32, 24)
        };

        var pic = new PictureEdit
        {
            Image = BrandAssetProvider.CreateLogoBitmap(48),
            Size = new Size(48, 48),
            Location = new Point(32, 24),
            Properties = { BorderStyle = BorderStyles.NoBorder, ReadOnly = true, ShowMenu = false, SizeMode = PictureSizeMode.Zoom }
        };
        pic.BackColor = Color.Transparent;

        var lblTitle = new LabelControl
        {
            Text = "TREADIX ERP",
            Font = new Font("Segoe UI", 16f, FontStyle.Bold),
            Location = new Point(92, 24),
            AutoSizeMode = LabelAutoSizeMode.Default
        };
        lblTitle.Appearance.ForeColor = Color.FromArgb(13, 122, 95);

        var lblSub = new LabelControl
        {
            Text = "Lastik Satış, Stok ve Cari Hesap Yönetimi",
            Font = new Font("Segoe UI", 9f),
            Location = new Point(92, 52),
            AutoSizeMode = LabelAutoSizeMode.Default
        };

        var lblUser = new LabelControl { Text = "Kullanıcı Adı", Font = DevExpressThemeManager.UiLabelFont, Location = new Point(32, 98) };
        _txtUsername.Location = new Point(32, 118);
        _txtUsername.Size = new Size(360, 32);
        _txtUsername.Text = preferences.Current.DemoMode ? "admin" : string.Empty;
        _txtUsername.Properties.NullValuePrompt = "Kullanıcı adınızı girin...";
        _txtUsername.Properties.NullValuePromptShowForEmptyValue = true;

        var lblPass = new LabelControl { Text = "Şifre", Font = DevExpressThemeManager.UiLabelFont, Location = new Point(32, 162) };
        _txtPassword.Location = new Point(32, 182);
        _txtPassword.Size = new Size(360, 32);
        _txtPassword.Properties.UseSystemPasswordChar = true;
        _txtPassword.Text = preferences.Current.DemoMode ? "admin" : string.Empty;
        _txtPassword.Properties.NullValuePrompt = "Şifrenizi girin...";
        _txtPassword.Properties.NullValuePromptShowForEmptyValue = true;

        _lblError.Location = new Point(32, 222);
        _lblError.Size = new Size(360, 22);
        _lblError.AutoSizeMode = LabelAutoSizeMode.None;
        _lblError.Appearance.ForeColor = Color.FromArgb(185, 28, 28);
        _lblError.Text = string.Empty;

        _btnLogin = GridStyleHelper.CreateToolbarButton("Giriş Yap", async (_, _) => await TryLoginAsync(), primary: true, width: 360);
        _btnLogin.Location = new Point(32, 252);
        _btnLogin.Height = 38;

        var lblDemo = new LabelControl
        {
            Text = preferences.Current.DemoMode
                ? "Akademik Demo Modu (SQLite) — Varsayılan: admin / admin"
                : "PostgreSQL Bağlantı Modu",
            Font = new Font("Segoe UI", 8.2f, FontStyle.Italic),
            Location = new Point(32, 304),
            AutoSizeMode = LabelAutoSizeMode.Default
        };

        root.Controls.AddRange([pic, lblTitle, lblSub, lblUser, _txtUsername, lblPass, _txtPassword, _lblError, _btnLogin, lblDemo]);
        Controls.Add(root);
        AcceptButton = _btnLogin;
    }

    private async Task TryLoginAsync()
    {
        _lblError.Text = string.Empty;
        _btnLogin.Enabled = false;
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var auth = scope.ServiceProvider.GetRequiredService<AuthAndRbacService>();
            var res = await auth.LoginAsync(_txtUsername.Text, _txtPassword.Text);
            if (!res.Success || res.Session is null)
            {
                _lblError.Text = res.ErrorMessage ?? "Giriş başarısız.";
                return;
            }

            AuthenticatedSession = res.Session;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            _lblError.Text = ex.Message;
        }
        finally
        {
            if (!IsDisposed) _btnLogin.Enabled = true;
        }
    }
}
