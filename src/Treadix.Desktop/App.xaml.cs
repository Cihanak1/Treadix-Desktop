using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using Treadix.Backup;
using Treadix.Desktop.Services;
using Treadix.Desktop.ViewModels;
using Treadix.Domain.Enums;
using Treadix.Hardware.Barcodes;
using Treadix.Hardware.Printing;
using Treadix.Infrastructure.Configuration;
using Treadix.Infrastructure.Database;
using Treadix.Infrastructure.Services;
using Treadix.Reporting.Pdf;
using Treadix.Reporting.Tabular;
using Treadix.Security;
using Treadix.Security.Licensing;

namespace Treadix.Desktop;

public partial class App : System.Windows.Application
{
    private ServiceProvider? _serviceProvider;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(Path.Combine(AppPaths.LogsDirectory, "treadix-.log"), rollingInterval: RollingInterval.Day)
            .CreateLogger();

        DispatcherUnhandledException += (_, args) =>
        {
            Log.Error(args.Exception, "Unhandled WPF dispatcher exception.");
            MessageBox.Show(
                $"Beklenmeyen bir hata oluştu:\n{args.Exception.Message}",
                "Treadix Enterprise ERP",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            args.Handled = true;
        };

        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(config);
        services.AddLogging(b => b.ClearProviders().AddSerilog(Log.Logger, dispose: false));
        services.AddSingleton<IMessenger>(WeakReferenceMessenger.Default);

        // Use isolated local SQLite DB by default when PostgreSQL is not running locally; PostgreSQL ready when configured
        var providerName = config["database:provider"] ?? "sqlite";
        var demoMode = config.GetValue("application:demoMode", true);
        var pgUrl = config["database:url"];

        services.AddDbContext<TreadixDbContext>(opt =>
        {
            if (!demoMode && string.Equals(providerName, "postgresql", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(pgUrl))
            {
                opt.UseNpgsql(pgUrl);
            }
            else
            {
                opt.UseSqlite($"Data Source={AppPaths.DemoDatabasePath}");
            }
        });

        services.AddSingleton<ThemeService>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<RsaTokenVerifier>();
        services.AddSingleton<IMachineFingerprintProvider, MachineFingerprintProvider>();
        services.AddSingleton<IRawPrinter, Win32RawPrinter>();
        services.AddSingleton<BarcodeHardwareService>();
        services.AddSingleton<LabelDesignerEngine>();
        services.AddSingleton<PdfDocumentGenerator>();
        services.AddSingleton<TabularExportImportService>();
        services.AddSingleton<BackupArchiveService>();

        services.AddScoped<DatabaseBootstrapper>();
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
        services.AddScoped<Treadix.Reporting.Import.ProductBulkImportService>();
        services.AddTransient<MainWindowViewModel>();
        services.AddTransient<MainWindow>();

        _serviceProvider = services.BuildServiceProvider();

        var themeService = _serviceProvider.GetRequiredService<ThemeService>();
        var themeName = config["application:theme"] ?? "System";
        var pref = Enum.TryParse<ThemePreference>(themeName, true, out var parsed) ? parsed : ThemePreference.System;
        themeService.ApplyTheme(pref);

        using (var scope = _serviceProvider.CreateScope())
        {
            var bootstrapper = scope.ServiceProvider.GetRequiredService<DatabaseBootstrapper>();
            await bootstrapper.InitializeAsync(seedDemoData: true);
        }

        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        MainWindow = mainWindow;
        mainWindow.Show();

        if (mainWindow.DataContext is MainWindowViewModel vm)
        {
            await vm.InitializeAsync();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _serviceProvider?.Dispose();
        Log.CloseAndFlush();
        base.OnExit(e);
    }
}
