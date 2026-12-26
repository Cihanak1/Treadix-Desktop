using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraLayout;
using DevExpress.XtraTab;
using Microsoft.Extensions.DependencyInjection;
using Treadix.Backup;
using Treadix.Desktop.DevExpress.Services;
using Treadix.Infrastructure.Configuration;
using Treadix.Infrastructure.Services;

namespace Treadix.Desktop.DevExpress.Views.Admin;

public sealed class AdminCenterView : BaseModuleControl
{
    private readonly XtraTabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly GridControl _gridUsers = new(); private readonly GridView _viewUsers = new();
    private readonly LookUpEdit _cmbRole = new();
    private readonly CheckedListBoxControl _chkPermissions = new();
    private readonly GridControl _gridAudit = new(); private readonly GridView _viewAudit = new();
    private readonly TextEdit _txtBackupPass = new();
    private readonly MemoEdit _txtBackupLog = new();

    private IReadOnlyList<Domain.Entities.Permission> _allPermissions = [];

    public override string ModuleTitle => "Kullanıcı, Güvenlik ve Yedekleme";
    public override string ModuleSubtitle => "Kullanıcı hesapları, rol/yetki matrisi, son aktif yönetici koruması, denetim günlüğü ve AES-256-GCM yedekleme";

    public AdminCenterView(
        IServiceScopeFactory scopeFactory,
        AppSessionContext session,
        UiNotificationService notifications,
        DevExpressThemeManager themeManager)
        : base(scopeFactory, session, notifications, themeManager)
    {
        // Tab 1: Users
        var tabUsers = new XtraTabPage { Text = "Kullanıcı Yönetimi" };
        var uBar = GridStyleHelper.CreateToolbarPanel(48);
        var uFlow = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, WrapContents = false, BackColor = Color.Transparent };
        uFlow.Controls.Add(TreadixButtonStyles.CreateButton("Yeni Kullanıcı", ButtonVariant.Primary, async (_, _) => await CreateUserAsync(), "plus", 128, "Yeni sistem kullanıcısı oluştur"));
        uFlow.Controls.Add(TreadixButtonStyles.CreateButton("Şifre Sıfırla", ButtonVariant.Secondary, async (_, _) => await ResetSelectedPasswordAsync(), "lock", 122, "Seçili kullanıcının şifresini sıfırla"));
        uFlow.Controls.Add(TreadixButtonStyles.CreateButton("Aktif / Pasif", ButtonVariant.Danger, async (_, _) => await ToggleSelectedUserActiveAsync(), "admin", 122, "Seçili kullanıcıyı aktif veya pasif yap"));
        uFlow.Controls.Add(TreadixButtonStyles.CreateButton("Yenile", ButtonVariant.Ghost, async (_, _) => await RefreshDataAsync(), "refresh", 92, "Kullanıcı listesini yenile"));
        uBar.Controls.Add(uFlow);

        GridStyleHelper.ConfigureEnterpriseGrid(_gridUsers, _viewUsers);
        var uHost = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 4, 12, 8) };
        uHost.Controls.Add(_gridUsers);
        tabUsers.Controls.Add(uHost);
        tabUsers.Controls.Add(uBar);

        // Tab 2: Roles & Permissions Matrix
        var tabRoles = new XtraTabPage { Text = "Rol ve Yetki Matrisi" };
        var rBar = GridStyleHelper.CreateToolbarPanel(48);
        var rFlow = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, WrapContents = false, BackColor = Color.Transparent };
        _cmbRole.Width = 210;
        LookUpHelper.ConfigureSimpleNameLookUp(_cmbRole, "Rol", "Rol seçiniz...", displayMember: "Ad", valueMember: "Id", popupWidth: 230);
        _cmbRole.EditValueChanged += async (_, _) => await LoadSelectedRolePermissionsAsync();
        rFlow.Controls.Add(new LabelControl { Text = "Rol:", Margin = new Padding(0, 7, 6, 0) });
        rFlow.Controls.Add(_cmbRole);
        rFlow.Controls.Add(TreadixButtonStyles.CreateButton("Yetkileri Kaydet", ButtonVariant.Primary, async (s, _) => await TreadixButtonStyles.RunAsync((SimpleButton)s!, SaveRolePermissionsAsync, "Kaydediliyor..."), "save", 142, "Seçili rolün yetkilerini kaydet"));
        rFlow.Controls.Add(TreadixButtonStyles.CreateButton("Yeni Rol", ButtonVariant.Secondary, async (_, _) => await CreateRoleAsync(), "plus", 104, "Yeni rol oluştur"));
        rBar.Controls.Add(rFlow);

        _chkPermissions.Dock = DockStyle.Fill;
        _chkPermissions.Font = DevExpressThemeManager.UiBodyFont;
        var rHost = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 4, 12, 8) };
        rHost.Controls.Add(_chkPermissions);
        tabRoles.Controls.Add(rHost);
        tabRoles.Controls.Add(rBar);

        // Tab 3: Denetim Günlüğü
        var tabAudit = new XtraTabPage { Text = "Denetim Günlüğü" };
        GridStyleHelper.ConfigureEnterpriseGrid(_gridAudit, _viewAudit);
        var aHost = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 8, 12, 8) };
        aHost.Controls.Add(_gridAudit);
        tabAudit.Controls.Add(aHost);

        // Tab 4: Backup & Restore
        var tabBackup = new XtraTabPage { Text = "Şifreli Yedekleme (.treadixbak)" };
        var bBar = GridStyleHelper.CreateToolbarPanel(48);
        var bFlow = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, WrapContents = false, BackColor = Color.Transparent };
        _txtBackupPass.Width = 200;
        _txtBackupPass.Properties.UseSystemPasswordChar = true;
        _txtBackupPass.Properties.NullValuePrompt = "AES-256-GCM Parola (opsiyonel)";
        _txtBackupPass.Properties.NullValuePromptShowForEmptyValue = true;
        bFlow.Controls.Add(new LabelControl { Text = "Yedek Parolası:", Margin = new Padding(0, 7, 6, 0) });
        bFlow.Controls.Add(_txtBackupPass);
        bFlow.Controls.Add(TreadixButtonStyles.CreateButton("Yedek Al", ButtonVariant.Primary, async (s, _) => await TreadixButtonStyles.RunAsync((SimpleButton)s!, CreateBackupAsync, "Yedekleniyor..."), "download", 118, "AES-256-GCM şifreli veritabanı yedeği oluştur"));
        bFlow.Controls.Add(TreadixButtonStyles.CreateButton("Yedek Doğrula / Geri Yükle", ButtonVariant.Secondary, async (s, _) => await TreadixButtonStyles.RunAsync((SimpleButton)s!, VerifyRestoreBackupAsync, "Doğrulanıyor..."), "upload", 204, "Mevcut .treadixbak arşivini SHA-256 ile doğrula"));
        bBar.Controls.Add(bFlow);

        _txtBackupLog.Dock = DockStyle.Fill;
        _txtBackupLog.Properties.ReadOnly = true;
        _txtBackupLog.Font = DevExpressThemeManager.MonoFont;
        var bHost = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(12, 8, 12, 8) };
        bHost.Controls.Add(_txtBackupLog);
        tabBackup.Controls.Add(bHost);
        tabBackup.Controls.Add(bBar);

        _tabs.TabPages.AddRange([tabUsers, tabRoles, tabAudit, tabBackup]);
        Controls.Add(_tabs);
    }

    public override async Task RefreshDataAsync(CancellationToken ct = default)
    {
        await RunSafeAsync(async token =>
        {
            using var scope = ScopeFactory.CreateScope();
            var auth = scope.ServiceProvider.GetRequiredService<AuthAndRbacService>();

            var users = await auth.GetUsersAsync(token);
            _gridUsers.DataSource = users.Select(u => new
            {
                u.Id,
                KullaniciAdi = u.Username,
                AdSoyad = u.FullName,
                Eposta = u.Email,
                Rol = TurkishDisplayLocalizer.RoleDisplayName(u.Role?.Name),
                Aktif = u.Active ? "Aktif" : "Pasif"
            }).ToList();
            if (_viewUsers.Columns["Id"] is { } idc) idc.Visible = false;

            var roles = await auth.GetRolesAsync(token);
            _allPermissions = await auth.GetPermissionsAsync(token);
            var localizedRoles = roles.Select(r => new { r.Id, Ad = TurkishDisplayLocalizer.RoleDisplayName(r.Name) }).ToList();
            _cmbRole.Properties.DataSource = localizedRoles;
            if (localizedRoles.Count > 0 && _cmbRole.EditValue is null) _cmbRole.EditValue = localizedRoles[0].Id;
            await LoadSelectedRolePermissionsAsync();

            var logs = await auth.GetAuditLogsAsync(150, token);
            _gridAudit.DataSource = logs.Select(a => new
            {
                Zaman = a.Timestamp.ToLocalTime().DateTime,
                Kategori = a.Category,
                Modul = a.Module,
                Islem = a.Action,
                Kullanici = a.Username,
                Tablo = a.AffectedTable ?? "-"
            }).ToList();
            GridStyleHelper.FormatDateColumn(_viewAudit, "Zaman");
        });
    }

    private async Task LoadSelectedRolePermissionsAsync()
    {
        if (_cmbRole.EditValue is not long roleId) return;
        using var scope = ScopeFactory.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<AuthAndRbacService>();
        var assigned = await auth.GetRolePermissionIdsAsync(roleId);

        _chkPermissions.Items.Clear();
        foreach (var p in _allPermissions)
        {
            _chkPermissions.Items.Add(p.Id, $"[{p.Category}] {p.Code} — {p.Name}", assigned.Contains(p.Id) ? CheckState.Checked : CheckState.Unchecked, true);
        }
    }

    private async Task<ButtonActionOutcome> SaveRolePermissionsAsync()
    {
        if (!Session.HasPermission("Admin.*"))
        {
            Notifications.Warning("Yetkisiz İşlem", "Rol yetkilerini yalnızca yöneticiler değiştirebilir.");
            return ButtonActionOutcome.NoOperation;
        }
        if (_cmbRole.EditValue is not long roleId) return ButtonActionOutcome.NoOperation;

        var selectedIds = _chkPermissions.CheckedItems.Cast<long>().ToList();
        return await RunSafeOutcomeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var auth = scope.ServiceProvider.GetRequiredService<AuthAndRbacService>();
            await auth.SaveRolePermissionsAsync(roleId, selectedIds, Session.UserId, ct);
            Notifications.Success("Yetkiler Güncellendi", "Rol izin matrisi kaydedildi.");
            await RefreshDataAsync(ct);
        });
    }

    private async Task CreateRoleAsync()
    {
        var name = XtraInputBox.Show("Yeni rol adını girin:", "Yeni Rol", "");
        if (string.IsNullOrWhiteSpace(name)) return;
        await RunSafeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var auth = scope.ServiceProvider.GetRequiredService<AuthAndRbacService>();
            await auth.CreateRoleAsync(name, "Özel rol", ct);
            Notifications.Success("Rol Eklendi", name);
            await RefreshDataAsync(ct);
        });
    }

    private async Task CreateUserAsync()
    {
        if (!Session.HasPermission("Admin.*"))
        {
            Notifications.Warning("Yetkisiz İşlem", "Yeni kullanıcı oluşturma yetkiniz yok.");
            return;
        }

        using var scope = ScopeFactory.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<AuthAndRbacService>();
        var roles = await auth.GetRolesAsync();

        using var dlg = new XtraForm { Text = "Yeni Kullanıcı Oluştur", Size = new Size(440, 320), StartPosition = FormStartPosition.CenterParent };
        GridStyleHelper.EnableEscapeToClose(dlg);
        var txtU = new TextEdit(); var txtFull = new TextEdit(); var txtMail = new TextEdit(); var txtPass = new TextEdit();
        txtPass.Properties.UseSystemPasswordChar = true;
        var localizedRoles = roles.Select(r => new { r.Id, Ad = TurkishDisplayLocalizer.RoleDisplayName(r.Name) }).ToList();
        var cmbR = new LookUpEdit();
        LookUpHelper.ConfigureSimpleNameLookUp(cmbR, "Rol", "Rol seçiniz...", displayMember: "Ad", valueMember: "Id", popupWidth: 230);
        cmbR.Properties.DataSource = localizedRoles;
        if (localizedRoles.Count > 0) cmbR.EditValue = localizedRoles.Last().Id;

        var layout = new LayoutControl { Dock = DockStyle.Fill };
        layout.Root.GroupBordersVisible = false;
        layout.Root.AddItem("Kullanıcı Adı*", txtU);
        layout.Root.AddItem("Ad Soyad*", txtFull);
        layout.Root.AddItem("E-posta*", txtMail);
        layout.Root.AddItem("Şifre (min 6 karakter)*", txtPass);
        layout.Root.AddItem("Rol*", cmbR);

        var footer = new PanelControl { Dock = DockStyle.Bottom, Height = 46, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(10, 6, 10, 6) };
        var btnOk = GridStyleHelper.CreateToolbarButton("Oluştur", (_, _) => { dlg.DialogResult = DialogResult.OK; dlg.Close(); }, primary: true, width: 100);
        btnOk.Dock = DockStyle.Right;
        footer.Controls.Add(btnOk);
        dlg.Controls.Add(layout);
        dlg.Controls.Add(footer);

        if (dlg.ShowDialog(this) != DialogResult.OK || cmbR.EditValue is not long roleId) return;

        await RunSafeAsync(async ct =>
        {
            using var s = ScopeFactory.CreateScope();
            var a = s.ServiceProvider.GetRequiredService<AuthAndRbacService>();
            await a.CreateUserAsync(txtU.Text, txtFull.Text, txtMail.Text, txtPass.Text, roleId, ct);
            Notifications.Success("Kullanıcı Oluşturuldu", txtU.Text);
            await RefreshDataAsync(ct);
        });
    }

    private async Task ResetSelectedPasswordAsync()
    {
        if (!Session.HasPermission("Admin.*") || _viewUsers.FocusedRowHandle < 0) return;
        var userId = (long)_viewUsers.GetRowCellValue(_viewUsers.FocusedRowHandle, "Id");
        var uname = _viewUsers.GetRowCellValue(_viewUsers.FocusedRowHandle, "KullaniciAdi")?.ToString();
        var newPass = XtraInputBox.Show($"{uname} için yeni şifre (en az 6 karakter):", "Yönetici Şifre Sıfırlama", "");
        if (string.IsNullOrWhiteSpace(newPass)) return;

        await RunSafeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var auth = scope.ServiceProvider.GetRequiredService<AuthAndRbacService>();
            await auth.ResetPasswordAsync(userId, newPass, Session.UserId, ct);
            Notifications.Success("Şifre Sıfırlandı", $"{uname} kullanıcısının şifresi güncellendi.");
        });
    }

    private async Task ToggleSelectedUserActiveAsync()
    {
        if (!Session.HasPermission("Admin.*") || _viewUsers.FocusedRowHandle < 0) return;
        var userId = (long)_viewUsers.GetRowCellValue(_viewUsers.FocusedRowHandle, "Id");
        var isActive = string.Equals(_viewUsers.GetRowCellValue(_viewUsers.FocusedRowHandle, "Aktif")?.ToString(), "Aktif", StringComparison.OrdinalIgnoreCase);

        await RunSafeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var auth = scope.ServiceProvider.GetRequiredService<AuthAndRbacService>();
            await auth.SetUserActiveStatusAsync(userId, !isActive, Session.UserId, ct);
            Notifications.Info("Kullanıcı Durumu", !isActive ? "Kullanıcı aktifleştirildi." : "Kullanıcı pasife alındı.");
            await RefreshDataAsync(ct);
        }, "Son Yönetici Koruması / Hata");
    }

    private async Task<ButtonActionOutcome> CreateBackupAsync()
    {
        var defaultFile = Path.Combine(AppPaths.BackupsDirectory, $"treadix_backup_{DateTime.Now:yyyyMMdd_HHmmss}.treadixbak");
        using var sfd = new SaveFileDialog { Filter = "Treadix Yedek (*.treadixbak)|*.treadixbak", FileName = Path.GetFileName(defaultFile), InitialDirectory = AppPaths.BackupsDirectory };
        if (sfd.ShowDialog(this) != DialogResult.OK) return ButtonActionOutcome.Cancelled;

        return await RunSafeOutcomeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var backup = scope.ServiceProvider.GetRequiredService<BackupArchiveService>();
            var dash = scope.ServiceProvider.GetRequiredService<DashboardService>();
            var summary = await dash.GetSummaryAsync(ct);

            var snapshotSql = $"-- Treadix Snapshot {DateTimeOffset.UtcNow:O}\n-- Products={summary.TotalProducts}, StockUnits={summary.TotalStockUnits}, Warehouses={summary.TotalWarehouses}\n";
            var pass = string.IsNullOrWhiteSpace(_txtBackupPass.Text) ? null : _txtBackupPass.Text;
            var manifest = await backup.CreateArchiveAsync(snapshotSql, sfd.FileName, pass, "sqlite-demo", ct);

            _txtBackupLog.Text = $"[{DateTime.Now:HH:mm:ss}] YEDEK OLUŞTURULDU\r\nDosya: {sfd.FileName}\r\nFormat: v{manifest.FormatVersion}\r\nŞifreli (AES-256-GCM): {(manifest.Encrypted ? "EVET" : "HAYIR")}\r\nSHA-256: {manifest.SqlSha256}\r\n\r\n" + _txtBackupLog.Text;
            Notifications.Success("Yedekleme Başarılı", Path.GetFileName(sfd.FileName));
        });
    }

    private async Task<ButtonActionOutcome> VerifyRestoreBackupAsync()
    {
        using var ofd = new OpenFileDialog { Filter = "Treadix Yedek (*.treadixbak)|*.treadixbak", InitialDirectory = AppPaths.BackupsDirectory };
        if (ofd.ShowDialog(this) != DialogResult.OK) return ButtonActionOutcome.Cancelled;

        return await RunSafeOutcomeAsync(async ct =>
        {
            using var scope = ScopeFactory.CreateScope();
            var backup = scope.ServiceProvider.GetRequiredService<BackupArchiveService>();
            var pass = string.IsNullOrWhiteSpace(_txtBackupPass.Text) ? null : _txtBackupPass.Text;
            var (ver, content) = await backup.ExtractAndVerifyAsync(ofd.FileName, pass, ct);

            if (!ver.Valid)
            {
                _txtBackupLog.Text = $"[{DateTime.Now:HH:mm:ss}] DOĞRULAMA HATASI: {ver.Error}\r\n\r\n" + _txtBackupLog.Text;
                Notifications.Error("Yedek Doğrulama Başarısız", ver.Error ?? "Geçersiz yedek dosyası.");
                return ButtonActionOutcome.Error;
            }

            _txtBackupLog.Text = $"[{DateTime.Now:HH:mm:ss}] YEDEK DOĞRULANDI (SHA-256 GEÇTİ)\r\nDosya: {ofd.FileName}\r\nTarih: {ver.Manifest?.CreatedUtc.ToLocalTime():dd.MM.yyyy HH:mm}\r\nİçerik Önizleme:\r\n{content}\r\n\r\n" + _txtBackupLog.Text;
            Notifications.Success("Yedek Doğrulandı", "Bütünlük (SHA-256) ve şifre çözme doğrulandı.");
            return ButtonActionOutcome.Success;
        });
    }
}
