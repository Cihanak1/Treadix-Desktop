using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraBars.FluentDesignSystem;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Treadix.Desktop.DevExpress.Services;
using Treadix.Desktop.DevExpress.Views;
using Treadix.Infrastructure.Database;

namespace Treadix.Desktop.DevExpress;

public sealed class MainShellForm : FluentDesignForm
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly AppSessionContext _session;
    private readonly UiNotificationService _notifications;
    private readonly DevExpressThemeManager _themeManager;
    private readonly UserPreferencesStore _preferences;

    private readonly Panel _railHost;
    private readonly Panel _brandHeader;
    private readonly Label _lblBrandName;
    private readonly Panel _userFooter;
    private readonly Label _lblUserAvatar;
    private readonly Label _lblUserFullName;
    private readonly Label _lblUserRole;
    private readonly AccordionControl _accordion;
    private readonly NavigationFrame _navigationFrame;
    private readonly PanelControl _topBar;
    private readonly PanelControl _statusBar;
    private readonly LabelControl _lblModuleTitle;
    private readonly LabelControl _lblModuleSubtitle;
    private readonly ButtonEdit _txtGlobalSearch;
    private readonly SimpleButton _btnRailToggle;
    private readonly SimpleButton _btnThemeToggle;
    private readonly SimpleButton _btnNotifications;
    private readonly LabelControl _lblConnectionStatus;
    private readonly LabelControl _lblStatusLeft;
    private readonly LabelControl _lblStatusShortcuts;
    private readonly LabelControl _lblStatusClock;
    private readonly System.Windows.Forms.Timer _clockTimer;

    private readonly Dictionary<string, (NavigationPage Page, BaseModuleControl Control)> _loadedModules = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, AccordionControlElement> _navElements = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _navIconKeys = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Func<IServiceProvider, BaseModuleControl>> _moduleFactories = new(StringComparer.OrdinalIgnoreCase);

    private BaseModuleControl? _activeModule;
    private string _activeModuleKey = "dashboard";
    private bool _railCollapsed;
    private int _cachedProductCount;
    private int _cachedCriticalCount;
    private readonly EventHandler<bool> _themeChangedHandler;
    private readonly EventHandler<Application.Contracts.UserSessionDto?> _sessionChangedHandler;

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
            Height = 36,
            FluentDesignForm = this
        };

        // ── Kalıcı Antrasit Sol Navigasyon Rayı (Marka + Accordion + Profil) ──
        _railHost = new Panel
        {
            Dock = DockStyle.Left,
            Width = 232,
            BackColor = _themeManager.RailBackground
        };

        // Marka Alanı
        _brandHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 56,
            BackColor = _themeManager.RailBackground,
            Padding = new Padding(14, 12, 12, 10)
        };
        var picLogo = new PictureEdit
        {
            Size = new Size(28, 24),
            Location = new Point(14, 15),
            Properties =
            {
                BorderStyle = BorderStyles.NoBorder,
                ShowMenu = false,
                ReadOnly = true,
                SizeMode = PictureSizeMode.Zoom
            }
        };
        picLogo.SvgImage = BrandAssetProvider.CreateLogoSvg();
        picLogo.BackColor = Color.Transparent;

        _lblBrandName = new Label
        {
            Text = "TREADIX",
            Font = new Font("Segoe UI", 13f, FontStyle.Bold | FontStyle.Italic),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(48, 14),
            BackColor = Color.Transparent
        };
        _brandHeader.Controls.Add(picLogo);
        _brandHeader.Controls.Add(_lblBrandName);

        // Kullanıcı Profil Alt Alanı (Sol Ray Altı)
        _userFooter = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 58,
            BackColor = _themeManager.RailSurface,
            Cursor = Cursors.Hand,
            Padding = new Padding(12, 10, 12, 10)
        };
        _lblUserAvatar = new Label
        {
            Text = "SY",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.FromArgb(46, 65, 88),
            TextAlign = ContentAlignment.MiddleCenter,
            Size = new Size(34, 34),
            Location = new Point(12, 12),
            Cursor = Cursors.Hand
        };
        _lblUserFullName = new Label
        {
            Text = "Sistem Yöneticisi",
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            ForeColor = _themeManager.RailText,
            AutoSize = false,
            Size = new Size(164, 18),
            Location = new Point(54, 11),
            AutoEllipsis = true,
            BackColor = Color.Transparent,
            Cursor = Cursors.Hand
        };
        _lblUserRole = new Label
        {
            Text = "Yönetici",
            Font = new Font("Segoe UI", 8f, FontStyle.Regular),
            ForeColor = _themeManager.RailMuted,
            AutoSize = false,
            Size = new Size(164, 16),
            Location = new Point(54, 29),
            AutoEllipsis = true,
            BackColor = Color.Transparent,
            Cursor = Cursors.Hand
        };
        _userFooter.Controls.Add(_lblUserAvatar);
        _userFooter.Controls.Add(_lblUserFullName);
        _userFooter.Controls.Add(_lblUserRole);
        _userFooter.Click += (_, _) => ShowUserMenu();
        _lblUserAvatar.Click += (_, _) => ShowUserMenu();
        _lblUserFullName.Click += (_, _) => ShowUserMenu();
        _lblUserRole.Click += (_, _) => ShowUserMenu();

        // Accordion Navigasyon Ağacı
        _accordion = new AccordionControl
        {
            Dock = DockStyle.Fill,
            AllowItemSelection = true,
            ShowFilterControl = ShowFilterControl.Never,
            ScrollBarMode = ScrollBarMode.Auto,
            BorderStyle = BorderStyles.NoBorder,
            OptionsMinimizing = { AllowMinimizeMode = DefaultBoolean.True, State = AccordionControlState.Normal }
        };
        _accordion.LookAndFeel.UseDefaultLookAndFeel = false;
        _accordion.LookAndFeel.Style = global::DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        _accordion.Appearance.AccordionControl.BackColor = _themeManager.RailBackground;
        _accordion.Appearance.AccordionControl.Options.UseBackColor = true;
        _accordion.Appearance.Group.Normal.Font = new Font("Segoe UI", 7.8f, FontStyle.Bold);
        _accordion.Appearance.Item.Normal.Font = DevExpressThemeManager.UiBodyFont;
        _accordion.Appearance.Item.Hovered.Font = DevExpressThemeManager.UiBodyFont;
        _accordion.Appearance.Item.Pressed.Font = DevExpressThemeManager.UiBodyBoldFont;
        _accordion.ElementClick += OnAccordionElementClick;
        _accordion.CustomDrawElement += OnAccordionCustomDrawElement;

        _railHost.Controls.Add(_accordion);
        _railHost.Controls.Add(_brandHeader);
        _railHost.Controls.Add(_userFooter);

        // ── Üst Komut & Arama Çubuğu ──
        _topBar = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 68,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(12, 8, 14, 8)
        };

        var topGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42));
        topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _btnRailToggle = TreadixButtonStyles.CreateButton(
            string.Empty,
            ButtonVariant.Icon,
            (_, _) => ToggleRailCollapse(),
            iconKey: "menu",
            width: 34,
            tooltip: "Menüyü daralt / genişlet");
        _btnRailToggle.Margin = new Padding(0, 6, 6, 0);

        var titleStack = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(4, 0, 12, 0),
            BackColor = Color.Transparent
        };
        _lblModuleTitle = new LabelControl
        {
            Text = "Genel Bakış",
            Font = DevExpressThemeManager.UiTitleFont,
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical
        };
        _lblModuleSubtitle = new LabelControl
        {
            Text = "Treadix Otomotiv Lastik & Çoklu Depo Operasyonları",
            Font = new Font("Segoe UI", 8.4f, FontStyle.Regular),
            Dock = DockStyle.Top,
            Height = 18,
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
            Padding = new Padding(0, 6, 0, 0),
            BackColor = Color.Transparent
        };

        _txtGlobalSearch = new ButtonEdit
        {
            Width = 268,
            Height = 32,
            Margin = new Padding(0, 0, 8, 0),
            EditValue = null
        };
        _txtGlobalSearch.Properties.NullValuePrompt = "Ürün, barkod veya belge ara  (Ctrl+K)";
        _txtGlobalSearch.Properties.NullValuePromptShowForEmptyValue = true;
        _txtGlobalSearch.Properties.Buttons[0].Kind = ButtonPredefines.Search;
        _txtGlobalSearch.Properties.Buttons[0].ToolTip = "Genel arama (Enter)";
        var clearBtn = new EditorButton(ButtonPredefines.Clear)
        {
            Visible = false,
            ToolTip = "Aramayı temizle (Esc)"
        };
        _txtGlobalSearch.Properties.Buttons.Add(clearBtn);
        GridStyleHelper.StyleEditor(_txtGlobalSearch, "Ürün, ebat, barkod veya modül adı arayın (Ctrl+K)");
        _txtGlobalSearch.EditValueChanged += (_, _) =>
        {
            var hasText = !string.IsNullOrEmpty(_txtGlobalSearch.Text);
            clearBtn.Visible = hasText;
            if (!hasText)
                _activeModule?.ApplyGlobalSearch(string.Empty);
        };
        _txtGlobalSearch.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ExecuteGlobalSearch(_txtGlobalSearch.Text);
            }
            else if (e.KeyCode == Keys.Escape)
            {
                _txtGlobalSearch.EditValue = null;
                _activeModule?.ApplyGlobalSearch(string.Empty);
                _accordion.Focus();
                e.SuppressKeyPress = true;
            }
        };
        _txtGlobalSearch.ButtonClick += (_, e) =>
        {
            if (e.Button.Kind == ButtonPredefines.Clear)
            {
                _txtGlobalSearch.EditValue = null;
                _activeModule?.ApplyGlobalSearch(string.Empty);
                _txtGlobalSearch.Focus();
            }
            else
            {
                ExecuteGlobalSearch(_txtGlobalSearch.Text);
            }
        };

        _lblConnectionStatus = new LabelControl
        {
            AutoSizeMode = LabelAutoSizeMode.None,
            Size = new Size(106, 30),
            Margin = new Padding(0, 1, 8, 0),
            Appearance =
            {
                TextOptions = { HAlignment = HorzAlignment.Center, VAlignment = VertAlignment.Center },
                Font = new Font("Segoe UI", 8.3f, FontStyle.Bold)
            }
        };

        _btnNotifications = TreadixButtonStyles.CreateButton(
            "Uyarılar",
            ButtonVariant.Secondary,
            (_, _) => ShowNotificationsDialog(),
            iconKey: "bell",
            width: 102,
            tooltip: "Stok uyarıları ve son sistem bildirimleri");

        _btnThemeToggle = TreadixButtonStyles.CreateButton(
            string.Empty,
            ButtonVariant.Icon,
            (_, _) => _themeManager.ToggleTheme(),
            iconKey: "moon",
            width: 34,
            tooltip: "Açık / Koyu tema değiştir");
        _btnThemeToggle.Margin = new Padding(0, 0, 0, 0);

        rightActions.Controls.Add(_txtGlobalSearch);
        rightActions.Controls.Add(_lblConnectionStatus);
        rightActions.Controls.Add(_btnNotifications);
        rightActions.Controls.Add(_btnThemeToggle);

        topGrid.Controls.Add(_btnRailToggle, 0, 0);
        topGrid.Controls.Add(titleStack, 1, 0);
        topGrid.Controls.Add(rightActions, 2, 0);
        _topBar.Controls.Add(topGrid);

        // ── Ana İçerik Alanı (NavigationFrame) ──
        _navigationFrame = new NavigationFrame
        {
            Dock = DockStyle.Fill,
            AllowTransitionAnimation = DefaultBoolean.False
        };

        // ── Native Alt Durum Çubuğu ──
        _statusBar = new PanelControl
        {
            Dock = DockStyle.Bottom,
            Height = 28,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(14, 4, 14, 4)
        };

        _lblStatusLeft = new LabelControl
        {
            Dock = DockStyle.Left,
            AutoSizeMode = LabelAutoSizeMode.Default,
            Text = "● Hazır",
            Font = new Font("Segoe UI", 8.3f)
        };
        _lblStatusClock = new LabelControl
        {
            Dock = DockStyle.Right,
            AutoSizeMode = LabelAutoSizeMode.Default,
            Text = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss"),
            Font = new Font("Consolas", 8.4f)
        };
        _lblStatusShortcuts = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = "F1: Kısayollar  |  F2: Satış  |  F3: Alış  |  Ctrl+K: Ara  |  F5: Yenile",
            Appearance = { TextOptions = { HAlignment = HorzAlignment.Center, VAlignment = VertAlignment.Center } },
            Font = new Font("Segoe UI", 8.1f)
        };

        _statusBar.Controls.Add(_lblStatusShortcuts);
        _statusBar.Controls.Add(_lblStatusLeft);
        _statusBar.Controls.Add(_lblStatusClock);

        // ── FluentDesignForm Yerleşimi ──
        var container = new FluentDesignFormContainer { Dock = DockStyle.Fill };
        container.Controls.Add(_navigationFrame);
        container.Controls.Add(_topBar);
        container.Controls.Add(_statusBar);

        ControlContainer = container;
        FluentDesignFormControl = fluentControl;

        Controls.Add(container);
        Controls.Add(_railHost);
        Controls.Add(fluentControl);

        RegisterDefaultModuleFactories();
        BuildNavigationTree();

        _clockTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        _clockTimer.Tick += (_, _) => _lblStatusClock.Text = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss");
        _clockTimer.Start();

        _notifications.AttachOwner(this);
        _themeChangedHandler = (_, _) =>
        {
            if (!IsDisposed) ApplyThemeVisuals();
        };
        _sessionChangedHandler = (_, _) =>
        {
            if (!IsDisposed) UpdateHeaderState();
        };
        _themeManager.ThemeChanged += _themeChangedHandler;
        _session.SessionChanged += _sessionChangedHandler;

        ApplyThemeVisuals();
        UpdateHeaderState();

        Load += async (_, _) =>
        {
            ActiveControl = _accordion;
            await RefreshShellCountersAsync();
            await NavigateToModuleAsync("dashboard");
        };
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
            dv.NavigateRequested += async (_, target) => await HandleDashboardNavigationAsync(target);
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

    public bool CanAccessModule(string key) => key.ToLowerInvariant() switch
    {
        "dashboard" => _session.IsAuthenticated,
        "products" or "stock" => _session.HasPermission("Stock.*"),
        "warehouses" or "inventory" => _session.HasPermission("Warehouse.*"),
        "sales" => _session.HasPermission("Sales.*"),
        "purchases" => _session.HasPermission("Purchase.*"),
        "finance" => _session.HasPermission("Sales.*") || _session.HasPermission("Purchase.*"),
        "masterdata" => _session.HasPermission("Stock.*") || _session.HasPermission("Admin.*"),
        "hardware" => _session.HasPermission("Stock.*") || _session.HasPermission("Warehouse.*"),
        "ai" => _session.IsAuthenticated,
        "admin" => _session.HasPermission("Admin.*"),
        "settings" => _session.IsAuthenticated,
        _ => _session.HasPermission("Admin.*")
    };

    private async Task HandleDashboardNavigationAsync(string target)
    {
        if (target == "new-sale")
        {
            if (!CanAccessModule("sales"))
            {
                _notifications.Warning("Yetkisiz Erişim", "Satış belgesi oluşturmak için Sales.* yetkisi gereklidir.");
                return;
            }
            await NavigateToModuleAsync("sales");
            _activeModule?.OnNewRequested();
            return;
        }
        if (target == "new-purchase")
        {
            if (!CanAccessModule("purchases"))
            {
                _notifications.Warning("Yetkisiz Erişim", "Alış belgesi oluşturmak için Purchase.* yetkisi gereklidir.");
                return;
            }
            await NavigateToModuleAsync("purchases");
            _activeModule?.OnNewRequested();
            return;
        }
        if (target == "new-product")
        {
            if (!CanAccessModule("products"))
            {
                _notifications.Warning("Yetkisiz Erişim", "Ürün eklemek için Stock.* yetkisi gereklidir.");
                return;
            }
            await NavigateToModuleAsync("products");
            _activeModule?.OnNewRequested();
            return;
        }
        await NavigateToModuleAsync(target);
    }

    private void BuildNavigationTree()
    {
        _accordion.Elements.Clear();
        _navElements.Clear();
        _navIconKeys.Clear();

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
            item.ImageOptions.SvgImage = BrandAssetProvider.GetIcon(iconKey, _themeManager.RailText);
            item.ImageOptions.SvgImageSize = new Size(17, 17);
            group.Elements.Add(item);
            _navElements[key] = item;
            _navIconKeys[key] = iconKey;
        }

        // B Tasarımı — 3 Ana Grup
        var gOps = AddGroup("OPERASYON");
        AddItem(gOps, "dashboard", "Genel Bakış", "home");
        AddItem(gOps, "products", "Lastik Kataloğu", "tire");
        AddItem(gOps, "stock", "Stok Yönetimi", "box");
        AddItem(gOps, "warehouses", "Depo ve Transfer", "transfer");
        AddItem(gOps, "inventory", "Stok Sayımı", "count");

        var gTicari = AddGroup("TİCARİ İŞLEMLER");
        AddItem(gTicari, "sales", "Satış Belgeleri", "sale");
        AddItem(gTicari, "purchases", "Alış Belgeleri", "purchase");
        AddItem(gTicari, "finance", "Finans ve Cari", "wallet");

        var gArac = AddGroup("YÖNETİM VE ARAÇLAR");
        AddItem(gArac, "masterdata", "Tanımlar (Ana Veri)", "master");
        AddItem(gArac, "hardware", "Barkod ve Etiket", "barcode");
        AddItem(gArac, "ai", "Yapay Zekâ Asistanı", "assistant");
        AddItem(gArac, "admin", "Yönetim Merkezi", "admin");
        AddItem(gArac, "settings", "Ayarlar", "settings");
    }

    private void ToggleRailCollapse()
    {
        _railCollapsed = !_railCollapsed;
        _railHost.Width = _railCollapsed ? 62 : 232;
        _lblBrandName.Visible = !_railCollapsed;
        _lblUserFullName.Visible = !_railCollapsed;
        _lblUserRole.Visible = !_railCollapsed;
        _accordion.OptionsMinimizing.State = _railCollapsed
            ? AccordionControlState.Minimized
            : AccordionControlState.Normal;
    }

    private void OnAccordionCustomDrawElement(object? sender, CustomDrawElementEventArgs e)
    {
        if (e.Element.Style != ElementStyle.Item || e.Element.Tag is not string key)
            return;

        var isSelected = string.Equals(key, _activeModuleKey, StringComparison.OrdinalIgnoreCase);
        if (!isSelected)
            return;

        // B Tasarımı: Aktif menü satırında sıcak antrasit zemin ve sol kenarda 3px otomotiv turuncu vurgu şeridi
        using var bgBrush = new SolidBrush(_themeManager.RailSelected);
        e.Cache.FillRectangle(bgBrush, e.ObjectInfo.HeaderBounds);

        using var accentBrush = new SolidBrush(_themeManager.AccentPrimary);
        var stripRect = new Rectangle(e.ObjectInfo.HeaderBounds.Left, e.ObjectInfo.HeaderBounds.Top + 3, 3, Math.Max(4, e.ObjectInfo.HeaderBounds.Height - 6));
        e.Cache.FillRectangle(accentBrush, stripRect);

        e.DrawImage();
        e.DrawText();
        e.Handled = true;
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

        if (!CanAccessModule(key))
        {
            _notifications.Warning("Yetkisiz Erişim", $"Bu modüle ({key}) erişim yetkiniz bulunmamaktadır.");
            return;
        }

        _activeModuleKey = key;
        if (_navElements.TryGetValue(key, out var navEl))
            _accordion.SelectedElement = navEl;

        RefreshNavigationIconHighlights();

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
        UpdateStatusBarLeft();

        try
        {
            await entry.Control.RefreshDataAsync();
        }
        catch (Exception ex)
        {
            _notifications.Error(entry.Control.ModuleTitle, UserFriendlyErrorMapper.LogAndFormat(ex, entry.Control.ModuleTitle));
        }
    }

    private void RefreshNavigationIconHighlights()
    {
        foreach (var (key, el) in _navElements)
        {
            if (!_navIconKeys.TryGetValue(key, out var iconKey)) continue;
            var isSelected = string.Equals(key, _activeModuleKey, StringComparison.OrdinalIgnoreCase);
            var iconColor = isSelected ? _themeManager.AccentPrimary : _themeManager.RailText;
            el.ImageOptions.SvgImage = BrandAssetProvider.GetIcon(iconKey, iconColor);
        }
    }

    private async Task RefreshShellCountersAsync()
    {
        if (!_session.HasPermission("Stock.*") && !_session.HasPermission("Warehouse.*"))
        {
            _cachedProductCount = 0;
            _cachedCriticalCount = 0;
            if (!IsDisposed)
            {
                _btnNotifications.Text = "Uyarılar";
                UpdateStatusBarLeft();
            }
            return;
        }

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<TreadixDbContext>();
            _cachedProductCount = await db.Products.AsNoTracking().CountAsync(p => p.Active);
            var stockByProduct = await db.Stocks.AsNoTracking()
                .GroupBy(s => s.ProductId)
                .Select(g => new { g.Key, Qty = g.Sum(x => x.Quantity) })
                .ToDictionaryAsync(x => x.Key, x => x.Qty);
            var activeProducts = await db.Products.AsNoTracking()
                .Where(p => p.Active)
                .Select(p => new { p.Id, p.MinimumStock })
                .ToListAsync();
            _cachedCriticalCount = activeProducts.Count(p =>
            {
                var q = stockByProduct.GetValueOrDefault(p.Id, 0);
                return q <= p.MinimumStock || q <= 4;
            });

            if (!IsDisposed)
            {
                _btnNotifications.Text = _cachedCriticalCount > 0 ? $"Uyarı ({_cachedCriticalCount})" : "Uyarılar";
                UpdateStatusBarLeft();
            }
        }
        catch
        {
            // Kabuk sayaçları opsiyoneldir.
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

        foreach (var (key, el) in _navElements)
        {
            if (el.Enabled && el.Text.Contains(q, StringComparison.OrdinalIgnoreCase))
            {
                _ = NavigateToModuleAsync(key);
                return;
            }
        }

        _activeModule?.ApplyGlobalSearch(q);
    }

    private void ApplyThemeVisuals()
    {
        // Antrasit Sol Ray (Açık ve Koyu temada tutarlı otomotiv kimliği)
        _railHost.BackColor = _themeManager.RailBackground;
        _brandHeader.BackColor = _themeManager.RailBackground;
        _userFooter.BackColor = _themeManager.RailSurface;
        _lblUserFullName.ForeColor = _themeManager.RailText;
        _lblUserRole.ForeColor = _themeManager.RailMuted;

        _accordion.Appearance.AccordionControl.BackColor = _themeManager.RailBackground;
        _accordion.Appearance.AccordionControl.Options.UseBackColor = true;

        _accordion.Appearance.Group.Normal.BackColor = _themeManager.RailBackground;
        _accordion.Appearance.Group.Normal.ForeColor = _themeManager.RailMuted;
        _accordion.Appearance.Group.Normal.Options.UseBackColor = true;
        _accordion.Appearance.Group.Normal.Options.UseForeColor = true;
        _accordion.Appearance.Group.Hovered.BackColor = _themeManager.RailBackground;
        _accordion.Appearance.Group.Hovered.ForeColor = _themeManager.RailText;
        _accordion.Appearance.Group.Hovered.Options.UseBackColor = true;
        _accordion.Appearance.Group.Hovered.Options.UseForeColor = true;

        _accordion.Appearance.Item.Normal.BackColor = _themeManager.RailBackground;
        _accordion.Appearance.Item.Normal.ForeColor = _themeManager.RailText;
        _accordion.Appearance.Item.Normal.Options.UseBackColor = true;
        _accordion.Appearance.Item.Normal.Options.UseForeColor = true;

        _accordion.Appearance.Item.Hovered.BackColor = _themeManager.RailHover;
        _accordion.Appearance.Item.Hovered.ForeColor = Color.White;
        _accordion.Appearance.Item.Hovered.Options.UseBackColor = true;
        _accordion.Appearance.Item.Hovered.Options.UseForeColor = true;

        _accordion.Appearance.Item.Pressed.BackColor = _themeManager.RailSelected;
        _accordion.Appearance.Item.Pressed.ForeColor = Color.White;
        _accordion.Appearance.Item.Pressed.Options.UseBackColor = true;
        _accordion.Appearance.Item.Pressed.Options.UseForeColor = true;

        _accordion.Appearance.Item.Disabled.BackColor = _themeManager.RailBackground;
        _accordion.Appearance.Item.Disabled.ForeColor = Color.FromArgb(95, 112, 132);
        _accordion.Appearance.Item.Disabled.Options.UseBackColor = true;
        _accordion.Appearance.Item.Disabled.Options.UseForeColor = true;

        RefreshNavigationIconHighlights();

        // Üst Çubuk & Alt Durum Çubuğu
        _topBar.Appearance.BackColor = _themeManager.SurfacePanel;
        _topBar.Appearance.Options.UseBackColor = true;
        _statusBar.Appearance.BackColor = _themeManager.SurfacePanel;
        _statusBar.Appearance.Options.UseBackColor = true;

        _lblModuleTitle.Appearance.ForeColor = _themeManager.TextPrimary;
        _lblModuleSubtitle.Appearance.ForeColor = _themeManager.TextMuted;
        _lblStatusLeft.Appearance.ForeColor = _themeManager.TextSecondary;
        _lblStatusShortcuts.Appearance.ForeColor = _themeManager.TextMuted;
        _lblStatusClock.Appearance.ForeColor = _themeManager.TextMuted;

        TreadixButtonStyles.ApplyStyle(_btnThemeToggle, ButtonVariant.Icon, _themeManager.IsDark ? "sun" : "moon");
        _btnThemeToggle.ToolTip = _themeManager.IsDark ? "Açık temaya geç (WXI)" : "Koyu temaya geç (WXI Darkness)";

        var isDemo = _preferences.Current.DemoMode;
        _lblConnectionStatus.Text = isDemo ? "● Demo Modu" : "● PostgreSQL";
        _lblConnectionStatus.Appearance.BackColor = isDemo ? _themeManager.StatusWarningBg : _themeManager.StatusSuccessBg;
        _lblConnectionStatus.Appearance.ForeColor = isDemo ? _themeManager.StatusWarning : _themeManager.StatusSuccess;
        _lblConnectionStatus.Appearance.Options.UseBackColor = true;
        _lblConnectionStatus.Appearance.Options.UseForeColor = true;
    }

    public void UpdateHeaderState()
    {
        var roleTr = TurkishDisplayLocalizer.RoleDisplayName(_session.RoleName);
        var fullName = string.IsNullOrWhiteSpace(_session.FullName) ? _session.Username : _session.FullName;
        var initials = string.Concat(fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(w => char.ToUpperInvariant(w[0])));
        _lblUserAvatar.Text = string.IsNullOrEmpty(initials) ? "TR" : initials;
        _lblUserFullName.Text = fullName;
        _lblUserRole.Text = roleTr;

        foreach (var (key, el) in _navElements)
        {
            el.Enabled = CanAccessModule(key);
        }

        ApplyThemeVisuals();
        UpdateStatusBarLeft();
    }

    private void UpdateStatusBarLeft()
    {
        var modeText = _preferences.Current.DemoMode ? "SQLite Demo" : "PostgreSQL";
        var modTitle = _activeModule?.ModuleTitle ?? "Genel Bakış";
        var prodPart = _cachedProductCount > 0 ? $"  |  {_cachedProductCount:N0} aktif ürün" : string.Empty;
        _lblStatusLeft.Text = $"● {modeText}  |  {modTitle}{prodPart}";
    }

    private void ShowNotificationsDialog()
    {
        var sb = new System.Text.StringBuilder();
        if (_cachedCriticalCount > 0)
        {
            sb.AppendLine($"Kritik Stok Uyarısı: {_cachedCriticalCount} ürün belirlenen asgari seviyenin altında.");
            sb.AppendLine();
        }

        if (_notifications.History.Count == 0)
        {
            sb.AppendLine("Oturum süresince kayıtlı ek bildirim bulunmuyor.");
        }
        else
        {
            sb.AppendLine("Son Oturum Bildirimleri:");
            foreach (var h in _notifications.History.Take(12))
                sb.AppendLine($"[{h.Time:HH:mm:ss}] ({h.Level}) {h.Title}: {h.Message}");
        }

        XtraMessageBox.Show(this, sb.ToString().Trim(), "Bildirimler ve Stok Uyarıları", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ShowShortcutsDialog()
    {
        const string help =
            "Treadix Klavye Kısayolları\n\n" +
            "Ctrl+K / Ctrl+F : Genel arama kutusuna odaklan\n" +
            "F1              : Kısayol yardımı\n" +
            "F2              : Yeni satış belgesi\n" +
            "F3              : Yeni alış belgesi\n" +
            "F4              : Yeni lastik / ürün ekle\n" +
            "F5              : Aktif modül verilerini yenile\n" +
            "F6              : Yapay Zekâ Asistanı\n" +
            "Ctrl+N          : Aktif modülde yeni kayıt\n" +
            "Ctrl+E          : Seçili kaydı düzenle\n" +
            "Ctrl+P          : Yazdır / PDF dışa aktar\n" +
            "Esc             : Açık modal pencereyi kapat";
        XtraMessageBox.Show(this, help, "Klavye Kısayolları", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
            case Keys.F1:
                ShowShortcutsDialog();
                return true;
            case Keys.F2:
                _ = HandleDashboardNavigationAsync("new-sale");
                return true;
            case Keys.F3:
                _ = HandleDashboardNavigationAsync("new-purchase");
                return true;
            case Keys.F4:
                _ = HandleDashboardNavigationAsync("new-product");
                return true;
            case Keys.F5:
                if (_activeModule is not null) _ = _activeModule.RefreshDataAsync();
                return true;
            case Keys.F6:
                _ = NavigateToModuleAsync("ai");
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
            _themeManager.ThemeChanged -= _themeChangedHandler;
            _session.SessionChanged -= _sessionChangedHandler;
            _clockTimer.Stop();
            _clockTimer.Dispose();
        }
        base.Dispose(disposing);
    }
}
