using Xunit;

namespace Treadix.Tests.Security;

/// <summary>
/// R12 görsel hata giderme ve kullanılabilirlik regresyon testleri:
/// - Üst arama kutusunda çift placeholder (Paint + NullValuePrompt) çakışmasının tekrar oluşmaması
/// - Tüm LookUpEdit bileşenlerinin LookUpHelper üzerinden Türkçe sütunlarla yapılandırılması
/// - Satış, transfer ve etiket ekranlarında alış maliyetinin (PurchasePrice) sızmaması
/// - Kritik stok hücresinde GDI Font tahsisi yapılmaması
/// </summary>
public sealed class R12UiUsabilityRegressionTests
{
    private static string RepoRoot =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

    private static string ViewsRoot =>
        Path.Combine(RepoRoot, "src", "Treadix.Desktop.DevExpress", "Views");

    [Fact]
    public void MainShell_GlobalSearch_HasNoConflictingCustomPaintOverlay()
    {
        var shellPath = Path.Combine(RepoRoot, "src", "Treadix.Desktop.DevExpress", "MainShellForm.cs");
        var code = File.ReadAllText(shellPath);

        Assert.Contains("_txtGlobalSearch.Properties.NullValuePrompt", code);
        Assert.Contains("ButtonPredefines.Clear", code);
        Assert.DoesNotContain("_txtGlobalSearch.Paint +=", code);
    }

    [Fact]
    public void AllLookUpEdits_UseCentralLookUpHelper_WithoutRawUnconfiguredBindings()
    {
        var viewFiles = Directory.GetFiles(ViewsRoot, "*.cs", SearchOption.AllDirectories)
            .Where(p => !Path.GetFileName(p).Equals("LookUpHelper.cs", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.NotEmpty(viewFiles);

        var violations = new List<string>();
        foreach (var file in viewFiles)
        {
            var code = File.ReadAllText(file);
            if (code.Contains("LookUpEdit", StringComparison.Ordinal) &&
                (code.Contains(".Properties.DisplayMember =", StringComparison.Ordinal) ||
                 code.Contains("DisplayMember = \"", StringComparison.Ordinal)))
            {
                violations.Add(Path.GetRelativePath(RepoRoot, file));
            }
        }

        Assert.Empty(violations);
    }

    [Fact]
    public void ProductLookUps_RespectRbacForPurchasePriceVisibility()
    {
        var salesCode = File.ReadAllText(Path.Combine(ViewsRoot, "Sales", "SalesEditorForm.cs"));
        var purchaseCode = File.ReadAllText(Path.Combine(ViewsRoot, "Purchases", "PurchaseEditorForm.cs"));
        var transferCode = File.ReadAllText(Path.Combine(ViewsRoot, "Warehouse", "WarehouseAndTransferView.cs"));
        var labelCode = File.ReadAllText(Path.Combine(ViewsRoot, "Hardware", "HardwareAndLabelView.cs"));

        Assert.Contains("LookUpHelper.ConfigureProductLookUp(_cmbProduct, showPurchasePrice: false", salesCode);
        Assert.Contains("LookUpHelper.ConfigureProductLookUp(_cmbProduct, showPurchasePrice: _session.HasPermission(\"Purchase.*\")", purchaseCode);
        Assert.Contains("LookUpHelper.ConfigureProductLookUp(cmbProd, showPurchasePrice: false", transferCode);
        Assert.Contains("LookUpHelper.ConfigureProductLookUp(_cmbProduct, showPurchasePrice: false", labelCode);
    }

    [Fact]
    public void LookUpHelper_DefinesExplicitTurkishColumns_AndExcludesTechnicalColumns()
    {
        var helperCode = File.ReadAllText(Path.Combine(ViewsRoot, "LookUpHelper.cs"));

        Assert.Contains("Müşteri Adı", helperCode);
        Assert.Contains("Tedarikçi Adı", helperCode);
        Assert.Contains("Depo Adı", helperCode);
        Assert.Contains("PopupFilterMode.Contains", helperCode);
        Assert.Contains("SearchMode.AutoFilter", helperCode);
        Assert.Contains("BestFitMode.BestFitResizePopup", helperCode);
        Assert.DoesNotContain("new LookUpColumnInfo(\"Id\"", helperCode);
        Assert.DoesNotContain("new LookUpColumnInfo(\"CreatedAt\"", helperCode);
    }

    [Fact]
    public void StockManagementView_UsesSharedCriticalAppearance_WithoutPerCellFontAllocation()
    {
        var stockCode = File.ReadAllText(Path.Combine(ViewsRoot, "Stock", "StockManagementView.cs"));

        Assert.Contains("GridStyleHelper.ApplyCriticalCellAppearance", stockCode);
        Assert.DoesNotContain("new Font(\"Consolas\"", stockCode);
    }
}
