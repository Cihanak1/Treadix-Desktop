using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraBars.FluentDesignSystem;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using Microsoft.Extensions.DependencyInjection;
using Treadix.Desktop.DevExpress.Services;
using Treadix.Desktop.DevExpress.Views;

namespace Treadix.Desktop.DevExpress;

public sealed class MainShellForm : FluentDesignForm
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly AppSessionContext _session;
    private readonly UiNotificationService _notifications;
    private readonly DevExpressThemeManager _themeManager;
    private readonly UserPreferencesStore _preferences;

    private readonly AccordionControl _accordion;
    private readonly NavigationFrame _navigationFrame;
    private readonly PanelControl _topBar;
    private readonly PanelControl _statusBar;
    private readonly LabelControl _lblModuleTitle;
    private readonly LabelControl _lblModuleSubtitle;
    private readonly ButtonEdit _txtGlobalSearch;
    private readonly SimpleButton _btnThemeToggle;
    private readonly SimpleButton _btnNotifications;
    private readonly LabelControl _lblConnectionStatus;
    private readonly SimpleButton _btnUserProfile;
    private readonly LabelControl _lblStatusLeft;
    private readonly LabelControl _lblStatusShortcuts;
    private readonly LabelControl _lblStatusClock;
    private readonly System.Windows.Forms.Timer _clockTimer;

    private readonly Dictionary<string, (NavigationPage Page, BaseModuleControl Control)> _loadedModules = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, AccordionControlElement> _navElements = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Func<IServiceProvider, BaseModuleControl>> _moduleFactories = new(StringComparer.OrdinalIgnoreCase);
    private BaseModuleControl? _activeModule;
    public BaseModuleControl? ActiveModuleControl => _activeModule;

    public event EventHandler? LogoutRequested;

    public MainShellForm(
        IServiceProvider serviceProvider,
        IServiceScopeFactory scopeFactory,
        AppSessionContext session,
        UiNotificationService notifications,
        DevExpressThemeManager themeManager,
        UserPreferencesStore preferences)
    {
        _serviceProvider = serviceProvider;
        _scopeFactory = scopeFactory;
        _session = session;
        _notifications = notifications;
        _themeManager = themeManager;
        _preferences = preferences;

        Text = "Treadix ERP";
        Icon = BrandAssetProvider.CreateAppIcon();
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1366, 768);
        MinimumSize = new Size(1024, 640);
        AutoScaleMode = AutoScaleMode.Dpi;
        KeyPreview = true;
        EnableAcrylicAccent = false;

        var fluentControl = new FluentDesignFormControl
        {
            Dock = DockStyle.Top,
            Height = 42,
            FluentDesignForm = this
        };

        var navIcons = BrandAssetProvider.BuildNavigationSvgCollection();

        _accordion = new AccordionControl
        {
            Dock = DockStyle.Left,
            Width = 236,
            AllowItemSelection = true,
            ShowFilterControl = ShowFilterControl.Never,
            ScrollBarMode = ScrollBarMode.Auto,
            OptionsMinimizing = { AllowMinimizeMode = DefaultBoolean.True, State = AccordionControlState.Normal },
            HtmlImages = navIcons
        };
        _accordion.Appearance.Group.Normal.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        _accordion.Appearance.Item.Normal.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        _accordion.Appearance.Item.Hovered.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        _accordion.Appearance.Item.Pressed.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        _accordion.ElementClick += OnAccordionElementClick;

        // Brand Header inside FluentDesignFormControl
        var brandPanel = new PanelControl
        {
            Dock = DockStyle.Left,
            Width = 236,
            BorderStyle = BorderStyles.NoBorder
        };
        var picLogo = new PictureEdit
        {
            Image = BrandAssetProvider.CreateLogoBitmap(24),
            Size = new Size(26, 26),
            Location = new Point(12, 8),
            Properties =
            {
                BorderStyle = BorderStyles.NoBorder,
                ShowMenu = false,
                ReadOnly = true,
                SizeMode = PictureSizeMode.Zoom
            }
        };
        picLogo.BackColor = Color.Transparent;
        var lblBrand = new LabelControl
        {
            Text = "TREADIX ERP",
            Font = new Font("Segoe UI", 11f, FontStyle.Bold),
            Location = new Point(44, 10),
            AutoSizeMode = LabelAutoSizeMode.Default
        };
        lblBrand.Appearance.ForeColor = _themeManager.AccentPrimary;
        brandPanel.Controls.Add(picLogo);
        brandPanel.Controls.Add(lblBrand);

        // Top Action Bar (2-column TableLayoutPanel: Col 0 fills title/subtitle, Col 1 autosizes right actions)
        _topBar = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 70,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(16, 6, 16, 6)
        };

        var topGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var titleStack = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 2, 12, 0),
            BackColor = Color.Transparent
        };
        _lblModuleTitle = new LabelControl
        {
            Text = "Kontrol Paneli",
            Font = DevExpressThemeManager.UiTitleFont,
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical
        };
        _lblModuleSubtitle = new LabelControl
        {
            Text = "Treadix Kurumsal Lastik ve Depo Yönetimi",
            Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
            Dock = DockStyle.Top,
            Height = 20,
            AutoSizeMode = LabelAutoSizeMode.None,
            Appearance = { TextOptions = { Trimming = Trimming.EllipsisCharacter, VAlignment = VertAlignment.Center } }
        };
        titleStack.Controls.Add(_lblModuleSubtitle);
        titleStack.Controls.Add(_lblModuleTitle);

        var rightActions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 10, 0, 0),
            BackColor = Color.Transparent
        };

        _txtGlobalSearch = new ButtonEdit
        {
            Width = 230,
            Height = 30,
            Margin = new Padding(0, 0, 8, 0)
        };
        _txtGlobalSearch.Properties.NullValuePrompt = "Modül veya kayıt ara (Ctrl+K)...";
        _txtGlobalSearch.Properties.NullValuePromptShowForEmptyValue = true;
        _txtGlobalSearch.Properties.Buttons[0].Caption = "Ara";
        _txtGlobalSearch.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ExecuteGlobalSearch(_txtGlobalSearch.Text);
            }
        };
        _txtGlobalSearch.ButtonClick += (_, _) => ExecuteGlobalSearch(_txtGlobalSearch.Text);

        _lblConnectionStatus = new LabelControl
        {
            AutoSizeMode = LabelAutoSizeMode.None,
            Size = new Size(118, 28),
            Margin = new Padding(0, 1, 8, 0),
            Appearance =
            {
                TextOptions = { HAlignment = HorzAlignment.Center, VAlignment = VertAlignment.Center },
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            }
        };

        _btnThemeToggle = new SimpleButton
        {
            Text = "Koyu Tema",
            Width = 96,
            Height = 30,
            Margin = new Padding(0, 0, 8, 0)
        };
        _btnThemeToggle.Click += (_, _) => _themeManager.ToggleTheme();

        _btnNotifications = new SimpleButton
        {
            Text = "Bildirimler",
            Width = 88,
            Height = 30,
            Margin = new Padding(0, 0, 8, 0)
        };
        _btnNotifications.Click += (_, _) => ShowNotificationsDialog();

        _btnUserProfile = new SimpleButton
        {
            Text = "admin (Yönetici)",
            Width = 148,
            Height = 30,
            Margin = new Padding(0, 0, 0, 0)
        };
        _btnUserProfile.Click += (_, _) => ShowUserMenu();

        rightActions.Controls.Add(_txtGlobalSearch);
        rightActions.Controls.Add(_lblConnectionStatus);
        rightActions.Controls.Add(_btnThemeToggle);
        rightActions.Controls.Add(_btnNotifications);
        rightActions.Controls.Add(_btnUserProfile);

        topGrid.Controls.Add(titleStack, 0, 0);
        topGrid.Controls.Add(rightActions, 1, 0);
        _topBar.Controls.Add(topGrid);

        // Navigation Frame (Main Content Host)
        _navigationFrame = new NavigationFrame
        {
            Dock = DockStyle.Fill,
            AllowTransitionAnimation = DefaultBoolean.False
        };

        // Status Bar
        _statusBar = new PanelControl
        {
            Dock = DockStyle.Bottom,
            Height = 28,
            BorderStyle = BorderStyles.Simple,
            Padding = new Padding(12, 3, 12, 3)
        };

        _lblStatusLeft = new LabelControl
        {
            Dock = DockStyle.Left,
            AutoSizeMode = LabelAutoSizeMode.Default,
            Text = "Hazır",
            Font = new Font("Segoe UI", 8.5f)
        };
        _lblStatusClock = new LabelControl
        {
            Dock = DockStyle.Right,
            AutoSizeMode = LabelAutoSizeMode.Default,
            Text = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss"),
            Font = new Font("Consolas", 8.5f)
        };
        _lblStatusShortcuts = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = "F5: Yenile   |   Ctrl+K: Ara   |   Ctrl+N: Yeni   |   Ctrl+P: Yazdır/PDF",
            Appearance = { TextOptions = { HAlignment = HorzAlignment.Center, VAlignment = VertAlignment.Center } },
            Font = new Font("Segoe UI", 8.2f)
        };

        _statusBar.Controls.Add(_lblStatusShortcuts);
        _statusBar.Controls.Add(_lblStatusLeft);
        _statusBar.Controls.Add(_lblStatusClock);

        // Main container
        var container = new FluentDesignFormContainer { Dock = DockStyle.Fill };
        container.Controls.Add(_navigationFrame);
        container.Controls.Add(_topBar);
        container.Controls.Add(_statusBar);

        NavigationControl = _accordion;
        FluentDesignFormControl = fluentControl;

        fluentControl.Controls.Add(brandPanel);
        Controls.Add(container);
        Controls.Add(_accordion);
        Controls.Add(fluentControl);

        RegisterDefaultModuleFactories();
        BuildNavigationTree();

        _clockTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        _clockTimer.Tick += (_, _) => _lblStatusClock.Text = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss");
        _clockTimer.Start();

        _notifications.AttachOwner(this);
        _themeManager.ThemeChanged += (_, _) => ApplyThemeVisuals();
        _session.SessionChanged += (_, _) => UpdateHeaderState();

        ApplyThemeVisuals();
        UpdateHeaderState();

        Load += async (_, _) => await NavigateToModuleAsync("dashboard");
    }

    public void RegisterModuleFactory(string key, Func<IServiceProvider, BaseModuleControl> factory)
    {
        _moduleFactories[key] = factory;
    }

    private void RegisterDefaultModuleFactories()
    {
        _moduleFactories["dashboard"] = sp =>
        {
            var dv = sp.GetRequiredService<Views.Dashboard.DashboardView>();
            dv.NavigateRequested += async (_, target) => await NavigateToModuleAsync(target);
            return dv;
        };
        _moduleFactories["products"] = sp => sp.GetRequiredService<Views.Products.ProductCatalogView>();
        _moduleFactories["stock"] = sp => sp.GetRequiredService<Views.Stock.StockManagementView>();
        _moduleFactories["warehouses"] = sp => sp.GetRequiredService<Views.Warehouse.WarehouseAndTransferView>();
        _moduleFactories["inventory"] = sp => sp.GetRequiredService<Views.Warehouse.InventoryCountView>();
        _moduleFactories["sales"] = sp => sp.GetRequiredService<Views.Sales.SalesDocumentView>();
        _moduleFactories["purchases"] = sp => sp.GetRequiredService<Views.Purchases.PurchaseDocumentView>();
        _moduleFactories["finance"] = sp => sp.GetRequiredService<Views.Finance.FinancialLedgerView>();
        _moduleFactories["masterdata"] = sp => sp.GetRequiredService<Views.MasterData.MasterDataView>();
        _moduleFactories["ai"] = sp => sp.GetRequiredService<Views.Ai.AiAssistantView>();
        _moduleFactories["hardware"] = sp => sp.GetRequiredService<Views.Hardware.HardwareAndLabelView>();
        _moduleFactories["admin"] = sp => sp.GetRequiredService<Views.Admin.AdminCenterView>();
        _moduleFactories["settings"] = sp => sp.GetRequiredService<Views.Settings.SettingsView>();
    }

    private void BuildNavigationTree()
    {
        _accordion.Elements.Clear();
        _navElements.Clear();

        AccordionControlElement AddGroup(string text)
        {
            var g = new AccordionControlElement(ElementStyle.Group) { Text = text, Expanded = true };
            _accordion.Elements.Add(g);
            return g;
        }

        void AddItem(AccordionControlElement group, string key, string text, string iconKey)
        {
            var item = new AccordionControlElement(ElementStyle.Item)
            {
                Text = text,
                Tag = key
            };
            item.ImageOptions.SvgImage = BrandAssetProvider.CreateStrokeIcon(iconKey);
            item.ImageOptions.SvgImageSize = new Size(16, 16);
            group.Elements.Add(item);
            _navElements[key] = item;
        }

        var gGenel = AddGroup("GENEL");
        AddItem(gGenel, "dashboard", "Kontrol Paneli", "dashboard");

        var gStok = AddGroup("STOK VE ÜRÜN");
        AddItem(gStok, "products", "Ürün Kataloğu", "product");
        AddItem(gStok, "stock", "Stok Yönetimi", "stock");
        AddItem(gStok, "warehouses", "Depo ve Transfer", "transfer");
        AddItem(gStok, "inventory", "Fiziksel Sayım", "inventory");

        var gOps = AddGroup("OPERASYON VE FİNANS");
        AddItem(gOps, "sales", "Satış İşlemleri", "sales");
        AddItem(gOps, "purchases", "Alış İşlemleri", "purchase");
        AddItem(gOps, "finance", "Cari Hesap & Finans", "finance");
        AddItem(gOps, "masterdata", "Ana Veri (6 Modül)", "masterdata");

        var gAi = AddGroup("YAPAY ZEKÂ");
        AddItem(gAi, "ai", "Treadix AI Asistan", "ai");

        var gSistem = AddGroup("SİSTEM");
        AddItem(gSistem, "hardware", "Barkod ve Etiket", "hardware");
        AddItem(gSistem, "admin", "Kullanıcı & Güvenlik", "admin");
        AddItem(gSistem, "settings", "Ayarlar & Hakkında", "settings");
    }

    private async void OnAccordionElementClick(object? sender, ElementClickEventArgs e)
    {
        if (e.Element.Style != ElementStyle.Item || e.Element.Tag is not string key)
            return;
        await NavigateToModuleAsync(key);
    }

    public async Task NavigateToModuleAsync(string key)
    {
        if (!_moduleFactories.TryGetValue(key, out var factory))
            return;

        if (_navElements.TryGetValue(key, out var navEl))
            _accordion.SelectedElement = navEl;

        if (!_loadedModules.TryGetValue(key, out var entry))
        {
            var control = factory(_serviceProvider);
            var page = new NavigationPage { Caption = control.ModuleTitle };
            page.Controls.Add(control);
            _navigationFrame.Pages.Add(page);
            entry = (page, control);
            _loadedModules[key] = entry;
        }

        _navigationFrame.SelectedPage = entry.Page;
        _activeModule = entry.Control;
        _lblModuleTitle.Text = entry.Control.ModuleTitle;
        _lblModuleSubtitle.Text = entry.Control.ModuleSubtitle;
        _lblStatusLeft.Text = $"Modül: {entry.Control.ModuleTitle}  |  Kullanıcı: {_session.FullName} ({TurkishDisplayLocalizer.RoleDisplayName(_session.RoleName)})";

        try
        {
            await entry.Control.RefreshDataAsync();
        }
        catch (Exception ex)
        {
            _notifications.Error(entry.Control.ModuleTitle, $"Veri yenileme hatası: {ex.Message}");
        }
    }

    public void SetDarkTheme(bool dark) => _themeManager.ApplyTheme(dark, persist: false);

    private void ExecuteGlobalSearch(string text)
    {
        var q = (text ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(q))
        {
            _activeModule?.ApplyGlobalSearch(string.Empty);
            return;
        }

        // Hızlı modül geçişi kontrolü
        foreach (var (key, el) in _navElements)
        {
            if (el.Text.Contains(q, StringComparison.OrdinalIgnoreCase))
            {
                _ = NavigateToModuleAsync(key);
                return;
            }
        }

        _activeModule?.ApplyGlobalSearch(q);
    }

    private void ApplyThemeVisuals()
    {
        _btnThemeToggle.Text = _themeManager.IsDark ? "Açık Tema" : "Koyu Tema";
        _lblModuleSubtitle.Appearance.ForeColor = _themeManager.TextMuted;
        _lblStatusShortcuts.Appearance.ForeColor = _themeManager.TextMuted;

        var isDemo = _preferences.Current.DemoMode;
        _lblConnectionStatus.Text = isDemo ? "Demo Modu" : "PostgreSQL";
        _lblConnectionStatus.Appearance.BackColor = isDemo ? _themeManager.StatusInfoBg : _themeManager.StatusSuccessBg;
        _lblConnectionStatus.Appearance.ForeColor = isDemo ? _themeManager.StatusInfo : _themeManager.StatusSuccess;
        _lblConnectionStatus.Appearance.Options.UseBackColor = true;
        _lblConnectionStatus.Appearance.Options.UseForeColor = true;
    }

    public void UpdateHeaderState()
    {
        var roleTr = TurkishDisplayLocalizer.RoleDisplayName(_session.RoleName);
        _btnUserProfile.Text = $"{_session.Username} ({roleTr})";
        ApplyThemeVisuals();
        if (_activeModule is not null)
        {
            _lblStatusLeft.Text = $"Modül: {_activeModule.ModuleTitle}  |  Kullanıcı: {_session.FullName} ({roleTr})";
        }
    }

    private void ShowNotificationsDialog()
    {
        if (_notifications.History.Count == 0)
        {
            XtraMessageBox.Show(this, "Henüz kayıtlı bildirim bulunmuyor.", "Bildirimler", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var lines = _notifications.History.Take(15).Select(h => $"[{h.Time:HH:mm:ss}] ({h.Level}) {h.Title}: {h.Message}");
        XtraMessageBox.Show(this, string.Join(Environment.NewLine, lines), "Son Bildirimler", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ShowUserMenu()
    {
        var msg = $"Aktif Kullanıcı: {_session.FullName}\nKullanıcı Adı: {_session.Username}\nRol: {TurkishDisplayLocalizer.RoleDisplayName(_session.RoleName)}\n\nOturumu kapatmak istiyor musunuz?";
        if (XtraMessageBox.Show(this, msg, "Kullanıcı Profili", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            LogoutRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.F5:
                if (_activeModule is not null) _ = _activeModule.RefreshDataAsync();
                return true;
            case Keys.Control | Keys.K:
            case Keys.Control | Keys.F:
                _txtGlobalSearch.Focus();
                _txtGlobalSearch.SelectAll();
                return true;
            case Keys.Control | Keys.N:
                _activeModule?.OnNewRequested();
                return true;
            case Keys.Control | Keys.E:
                _activeModule?.OnEditRequested();
                return true;
            case Keys.Control | Keys.P:
                _activeModule?.OnPrintRequested();
                return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _clockTimer.Stop();
            _clockTimer.Dispose();
        }
        base.Dispose(disposing);
    }
}
