using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Treadix.AI.Contracts;
using Treadix.AI.Services;
using Treadix.Application.Contracts;
using Treadix.Infrastructure.Database;
using Treadix.Infrastructure.Services;
using Treadix.Security;
using Xunit;

namespace Treadix.Tests.Security;

public sealed class R11DiAndRbacRegressionTests
{
    [Fact]
    public void ServiceContainer_ResolvesMessengerProductCatalogAndAiServices_WithoutMissingDependencies()
    {
        using var conn = new SqliteConnection("Data Source=:memory:");
        conn.Open();

        var services = new ServiceCollection();
        services.AddSingleton<IMessenger>(WeakReferenceMessenger.Default);
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<HttpClient>();
        services.AddDbContext<TreadixDbContext>(o => o.UseSqlite(conn));
        services.AddScoped<DatabaseBootstrapper>();
        services.AddScoped<StockEngine>();
        services.AddScoped<IStockEngine>(sp => sp.GetRequiredService<StockEngine>());
        services.AddScoped<ProductCatalogService>();
        services.AddScoped<DashboardService>();
        services.AddScoped<StockMovementReportService>();
        services.AddScoped<FinancialLedgerService>();
        services.AddScoped<DocumentWorkflowService>();
        services.AddScoped<DocumentQueryAndCrudService>();
        services.AddScoped<MasterDataService>();
        services.AddScoped<AuthAndRbacService>();
        services.AddScoped<ITreadixDataContextProvider, TreadixDataContextProvider>();
        services.AddScoped<IAiAssistantService, OllamaAiAssistantService>();

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IMessenger>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ProductCatalogService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<DashboardService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<DocumentWorkflowService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<DocumentQueryAndCrudService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<FinancialLedgerService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ITreadixDataContextProvider>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IAiAssistantService>());
    }

    [Fact]
    public async Task RbacContextProvider_IsolatesStockOnly_SalesOnly_And_PurchaseOnly_Data()
    {
        await using var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var opts = new DbContextOptionsBuilder<TreadixDbContext>().UseSqlite(conn).Options;
        await using var db = new TreadixDbContext(opts);
        await new DatabaseBootstrapper(db).InitializeAsync(seedDemoData: true);

        var stockEngine = new StockEngine(db, WeakReferenceMessenger.Default);
        var provider = new TreadixDataContextProvider(
            new DashboardService(db),
            new ProductCatalogService(db, stockEngine, WeakReferenceMessenger.Default),
            new StockMovementReportService(db),
            new FinancialLedgerService(db));

        var stockOnly = new UserSessionDto(10, "depo", "Depo Görevlisi", "User", new HashSet<string>(["Stock.*"]));
        var salesOnly = new UserSessionDto(11, "satis", "Satış Temsilcisi", "User", new HashSet<string>(["Sales.*"]));
        var purchaseOnly = new UserSessionDto(12, "alis", "Satın Alma Uzmanı", "User", new HashSet<string>(["Purchase.*"]));
        var admin = new UserSessionDto(1, "admin", "Yönetici", "Admin", new HashSet<string>(["Admin.*"]));

        // Stock-only: stok görebilir; satış, alış ve kâr engellenir
        var (sStockBlk, _, sStockData) = await provider.BuildAuthorizedReadOnlyContextAsync("Kritik stok durumu nedir?", stockOnly);
        var (sSalesBlk, _, _) = await provider.BuildAuthorizedReadOnlyContextAsync("Bugünkü satış cirosu nedir?", stockOnly);
        var (sProfitBlk, _, _) = await provider.BuildAuthorizedReadOnlyContextAsync("Bu ayki brüt kâr nedir?", stockOnly);
        Assert.False(sStockBlk);
        Assert.DoesNotContain("Brüt Kâr", sStockData);
        Assert.DoesNotContain("Satış Toplamı", sStockData);
        Assert.DoesNotContain("Alış Toplamı", sStockData);
        Assert.True(sSalesBlk);
        Assert.True(sProfitBlk);

        // Sales-only: satış görebilir; alış, kâr ve stok engellenir
        var (saSalesBlk, _, saSalesData) = await provider.BuildAuthorizedReadOnlyContextAsync("Bugünkü satış toplamı nedir?", salesOnly);
        var (saProfitBlk, _, _) = await provider.BuildAuthorizedReadOnlyContextAsync("Bu ayki brüt kâr nedir?", salesOnly);
        var (saPurchBlk, _, _) = await provider.BuildAuthorizedReadOnlyContextAsync("Son 30 gün alış maliyeti nedir?", salesOnly);
        var (saStockBlk, _, _) = await provider.BuildAuthorizedReadOnlyContextAsync("Kritik stoktaki lastikler?", salesOnly);
        Assert.False(saSalesBlk);
        Assert.Contains("Bugünkü Onaylı Satış Toplamı", saSalesData);
        Assert.DoesNotContain("Brüt Kâr", saSalesData);
        Assert.DoesNotContain("Alış Toplamı", saSalesData);
        Assert.True(saProfitBlk);
        Assert.True(saPurchBlk);
        Assert.True(saStockBlk);

        // Purchase-only: alış görebilir; satış, kâr ve stok engellenir
        var (pPurchBlk, _, pPurchData) = await provider.BuildAuthorizedReadOnlyContextAsync("Son 30 gün alış toplamı nedir?", purchaseOnly);
        var (pSalesBlk, _, _) = await provider.BuildAuthorizedReadOnlyContextAsync("Müşteri alacakları ne kadar?", purchaseOnly);
        var (pProfitBlk, _, _) = await provider.BuildAuthorizedReadOnlyContextAsync("Brüt kâr marjı nedir?", purchaseOnly);
        var (pStockBlk, _, _) = await provider.BuildAuthorizedReadOnlyContextAsync("Depo stok adetleri neler?", purchaseOnly);
        Assert.False(pPurchBlk);
        Assert.Contains("Son 30 Gün Alış Toplamı", pPurchData);
        Assert.DoesNotContain("Brüt Kâr", pPurchData);
        Assert.DoesNotContain("Satış Toplamı", pPurchData);
        Assert.True(pSalesBlk);
        Assert.True(pProfitBlk);
        Assert.True(pStockBlk);

        // Admin: tüm verilere erişebilir
        var (aBlk, _, aData) = await provider.BuildAuthorizedReadOnlyContextAsync("Bu ayki brüt kâr ve stok durumu nedir?", admin);
        Assert.False(aBlk);
        Assert.Contains("Brüt Kâr", aData);
        Assert.Contains("Alış Toplamı", aData);
        Assert.Contains("Satış Toplamı", aData);
    }
}
