using System.Net.Http;
using CommunityToolkit.Mvvm.Messaging;
using DevExpress.UserSkins;
using DevExpress.XtraEditors;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using Treadix.AI.Contracts;
using Treadix.AI.Services;
using Treadix.Backup;
using Treadix.Desktop.DevExpress.Services;
using Treadix.Hardware.Barcodes;
using Treadix.Hardware.Printing;
using Treadix.Infrastructure.Configuration;
using Treadix.Infrastructure.Database;
using Treadix.Infrastructure.Services;
using Treadix.Reporting.Import;
using Treadix.Reporting.Pdf;
using Treadix.Reporting.Tabular;
using Treadix.Security;
using Treadix.Security.Licensing;

namespace Treadix.Desktop.DevExpress;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        DevExpressTurkishLocalizer.Install();
        ApplicationConfiguration.Initialize();
        BonusSkins.Register();
        WindowsFormsSettings.SetDPIAware();
        WindowsFormsSettings.DefaultFont = DevExpressThemeManager.UiBodyFont;

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(Path.Combine(AppPaths.LogsDirectory, "treadix-dx-.log"), rollingInterval: RollingInterval.Day)
            .CreateLogger();

        WinFormsApp.ThreadException += (_, e) =>
        {
            Log.Error(e.Exception, "Yakalanmamış UI istisnası.");
            XtraMessageBox.Show($"Beklenmeyen bir hata oluştu:\n{e.Exception.Message}", "Treadix", MessageBoxButtons.OK, MessageBoxIcon.Error);
        };

        try
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
                .Build();

            var preferences = new UserPreferencesStore();
            var services = new ServiceCollection();
            ConfigureServices(services, config, preferences);

            using var provider = services.BuildServiceProvider();

            var themeManager = provider.GetRequiredService<DevExpressThemeManager>();
            themeManager.ApplySavedTheme();

            // Zengin akademik demo veritabanı (120 ürün, 12 marka, 4 depo, 260 satış, 85 alış — idempotent)
            using (var scope = provider.CreateScope())
            {
                if (preferences.Current.DemoMode)
                {
                    var seeder = scope.ServiceProvider.GetRequiredService<AcademicDemoSeeder>();
                    seeder.SeedRichAcademicDatasetAsync().GetAwaiter().GetResult();
                }
                else
                {
                    var bootstrapper = scope.ServiceProvider.GetRequiredService<DatabaseBootstrapper>();
                    bootstrapper.InitializeAsync(seedDemoData: false).GetAwaiter().GetResult();
                }
            }

            var qaIdx = Array.FindIndex(args, a => a.Equals("--qa-capture", StringComparison.OrdinalIgnoreCase));
            if (qaIdx >= 0 && qaIdx + 1 < args.Length)
            {
                RunVisualQaCapture(provider, args[qaIdx + 1]);
                return;
            }

            var autoLogin = args.Any(a => a.Equals("--autologin", StringComparison.OrdinalIgnoreCase));

            while (true)
            {
                if (autoLogin)
                {
                    using var scope = provider.CreateScope();
                    var auth = scope.ServiceProvider.GetRequiredService<AuthAndRbacService>();
                    var login = auth.LoginAsync("admin", "admin").GetAwaiter().GetResult();
                    if (login.Success && login.Session is not null)
                        provider.GetRequiredService<AppSessionContext>().SetSession(login.Session);
                    autoLogin = false;
                }
                else
                {
                    using var loginForm = provider.GetRequiredService<Views.Auth.LoginForm>();
                    if (loginForm.ShowDialog() != DialogResult.OK || loginForm.AuthenticatedSession is null)
                        break;
                    provider.GetRequiredService<AppSessionContext>().SetSession(loginForm.AuthenticatedSession);
                }

                var logoutRequested = false;
                using var mainForm = provider.GetRequiredService<MainShellForm>();
                mainForm.LogoutRequested += (_, _) =>
                {
                    logoutRequested = true;
                    mainForm.Close();
                };
                WinFormsApp.Run(mainForm);

                if (!logoutRequested)
                    break;
            }
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }

    private static void ConfigureServices(IServiceCollection services, IConfiguration config, UserPreferencesStore preferences)
    {
        services.AddSingleton(config);
        services.AddSingleton(preferences);
        services.AddLogging(b => b.ClearProviders().AddSerilog(Log.Logger, dispose: false));
        services.AddSingleton<IMessenger>(WeakReferenceMessenger.Default);

        services.AddDbContext<TreadixDbContext>(opt =>
        {
            var demoMode = preferences.Current.DemoMode;
            var providerName = preferences.Current.DatabaseProvider;
            var pgUrl = !string.IsNullOrWhiteSpace(preferences.Current.DatabaseUrl)
                ? preferences.Current.DatabaseUrl
                : config["database:url"];

            if (!demoMode && string.Equals(providerName, "postgresql", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(pgUrl))
            {
                opt.UseNpgsql(pgUrl);
            }
            else
            {
                opt.UseSqlite($"Data Source={AppPaths.RichAcademicDemoDatabasePath}");
            }
        });

        // Core Singletons
        services.AddSingleton<DevExpressThemeManager>();
        services.AddSingleton<AppSessionContext>();
        services.AddSingleton<UiNotificationService>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<RsaTokenVerifier>();
        services.AddSingleton<IMachineFingerprintProvider, MachineFingerprintProvider>();
        services.AddSingleton<IRawPrinter, Win32RawPrinter>();
        services.AddSingleton<BarcodeHardwareService>();
        services.AddSingleton<LabelDesignerEngine>();
        services.AddSingleton<PdfDocumentGenerator>();
        services.AddSingleton<TabularExportImportService>();
        services.AddSingleton<BackupArchiveService>();
        services.AddSingleton<ChatHistoryRepository>();
        services.AddSingleton<HttpClient>();

        // Scoped Core Services
        services.AddScoped<DatabaseBootstrapper>();
        services.AddScoped<AcademicDemoSeeder>();
        services.AddScoped<StockEngine>();
        services.AddScoped<IStockEngine>(sp => sp.GetRequiredService<StockEngine>());
        services.AddScoped<DocumentWorkflowService>();
        services.AddScoped<DocumentQueryAndCrudService>();
        services.AddScoped<StockMovementReportService>();
        services.AddScoped<FinancialLedgerService>();
        services.AddScoped<DashboardService>();
        services.AddScoped<MasterDataService>();
        services.AddScoped<ProductCatalogService>();
        services.AddScoped<AuthAndRbacService>();
        services.AddScoped<ProductBulkImportService>();
        services.AddScoped<ITreadixDataContextProvider, TreadixDataContextProvider>();
        services.AddScoped<IAiAssistantService, OllamaAiAssistantService>();

        // Forms & Module Views
        services.AddTransient<MainShellForm>();
        services.AddTransient<Views.Dashboard.DashboardView>();
        services.AddTransient<Views.Products.ProductCatalogView>();
        services.AddTransient<Views.Stock.StockManagementView>();
        services.AddTransient<Views.Warehouse.WarehouseAndTransferView>();
        services.AddTransient<Views.Warehouse.InventoryCountView>();
        services.AddTransient<Views.MasterData.MasterDataView>();
        services.AddTransient<Views.Sales.SalesDocumentView>();
        services.AddTransient<Views.Purchases.PurchaseDocumentView>();
        services.AddTransient<Views.Finance.FinancialLedgerView>();
        services.AddTransient<Views.Auth.LoginForm>();
        services.AddTransient<Views.Admin.AdminCenterView>();
        services.AddTransient<Views.Hardware.HardwareAndLabelView>();
        services.AddTransient<Views.Settings.SettingsView>();
        services.AddTransient<Views.Ai.AiAssistantView>();
    }

    private static void RunVisualQaCapture(ServiceProvider provider, string outputDir)
    {
        Directory.CreateDirectory(outputDir);
        var themeManager = provider.GetRequiredService<DevExpressThemeManager>();
        provider.GetRequiredService<UiNotificationService>().SuppressModalDialogs = true;

        using (var scope = provider.CreateScope())
        {
            var auth = scope.ServiceProvider.GetRequiredService<AuthAndRbacService>();
            var login = auth.LoginAsync("admin", "admin").GetAwaiter().GetResult();
            if (login.Success && login.Session is not null)
                provider.GetRequiredService<AppSessionContext>().SetSession(login.Session);
        }

        // Capture LoginForm Light & Dark
        foreach (var (dark, suffix) in new[] { (false, "light"), (true, "dark") })
        {
            themeManager.ApplyTheme(dark, persist: false);
            using var lf = provider.GetRequiredService<Views.Auth.LoginForm>();
            lf.Show();
            WinFormsApp.DoEvents();
            CaptureControlToPng(lf, Path.Combine(outputDir, $"01_login_{suffix}.png"));
            lf.Close();
        }

        using var mainForm = provider.GetRequiredService<MainShellForm>();
        mainForm.Size = new System.Drawing.Size(1366, 768);
        mainForm.StartPosition = FormStartPosition.Manual;
        mainForm.Location = new System.Drawing.Point(20, 20);
        mainForm.Show();

        string[] modules =
        [
            "dashboard", "products", "stock", "warehouses", "inventory",
            "sales", "purchases", "finance", "masterdata", "ai",
            "hardware", "admin", "settings"
        ];

        async Task RunSequenceAsync()
        {
            var idx = 2;
            foreach (var mod in modules)
            {
                themeManager.ApplyTheme(false, persist: false);
                await mainForm.NavigateToModuleAsync(mod);
                if (mod == "ai" && mainForm.ActiveModuleControl is Views.Ai.AiAssistantView aiView)
                {
                    await aiView.AskLiveQuestionForQaAsync("Kritik stoktaki ürünleri, bugünkü satış toplamını ve 205/55R16 ebadının güncel stok durumunu kısaca özetle.");
                }
                await Task.Delay(350);
                WinFormsApp.DoEvents();
                CaptureControlToPng(mainForm, Path.Combine(outputDir, $"{idx:00}_{mod}_light.png"));

                themeManager.ApplyTheme(true, persist: false);
                await Task.Delay(250);
                WinFormsApp.DoEvents();
                CaptureControlToPng(mainForm, Path.Combine(outputDir, $"{idx:00}_{mod}_dark.png"));
                idx++;
            }

            // 1920x1080 resize verification on Dashboard Light
            themeManager.ApplyTheme(false, persist: false);
            mainForm.Size = new System.Drawing.Size(1920, 1080);
            await mainForm.NavigateToModuleAsync("dashboard");
            await Task.Delay(350);
            WinFormsApp.DoEvents();
            CaptureControlToPng(mainForm, Path.Combine(outputDir, "15_dashboard_1920x1080_light.png"));

            // Key modal dialogs (Light & Dark, including 3-item populated Sales & Purchase forms)
            var scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();
            var session = provider.GetRequiredService<AppSessionContext>();
            foreach (var (dark, suf) in new[] { (false, "light"), (true, "dark") })
            {
                themeManager.ApplyTheme(dark, persist: false);
                using (var pe = new Views.Products.ProductEditorForm(scopeFactory, session))
                {
                    pe.Show(mainForm);
                    await Task.Delay(260);
                    WinFormsApp.DoEvents();
                    CaptureControlToPng(pe, Path.Combine(outputDir, $"16_dialog_product_new_{suf}.png"));
                    pe.Close();
                }
                using (var peEdit = new Views.Products.ProductEditorForm(scopeFactory, session, productId: 1))
                {
                    peEdit.Show(mainForm);
                    await Task.Delay(260);
                    WinFormsApp.DoEvents();
                    CaptureControlToPng(peEdit, Path.Combine(outputDir, $"17_dialog_product_edit_{suf}.png"));
                    peEdit.Close();
                }
                using (var se = new Views.Sales.SalesEditorForm(scopeFactory, session))
                {
                    se.Show(mainForm);
                    await Task.Delay(280);
                    se.SeedSampleLinesForPreview(3);
                    await Task.Delay(180);
                    WinFormsApp.DoEvents();
                    CaptureControlToPng(se, Path.Combine(outputDir, $"18_dialog_sales_3items_{suf}.png"));
                    se.Close();
                }
                using (var poe = new Views.Purchases.PurchaseEditorForm(scopeFactory, session))
                {
                    poe.Show(mainForm);
                    await Task.Delay(280);
                    poe.SeedSampleLinesForPreview(3);
                    await Task.Delay(180);
                    WinFormsApp.DoEvents();
                    CaptureControlToPng(poe, Path.Combine(outputDir, $"19_dialog_purchase_3items_{suf}.png"));
                    poe.Close();
                }
            }

            mainForm.Close();
        }

        mainForm.Shown += async (_, _) => await RunSequenceAsync();
        WinFormsApp.Run(mainForm);
    }

    private static void CaptureControlToPng(Control control, string filePath)
    {
        using var bmp = new System.Drawing.Bitmap(control.Width, control.Height);
        control.DrawToBitmap(bmp, new System.Drawing.Rectangle(0, 0, control.Width, control.Height));
        bmp.Save(filePath, System.Drawing.Imaging.ImageFormat.Png);
    }
}
