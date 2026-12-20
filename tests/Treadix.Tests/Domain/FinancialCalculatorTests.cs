using Treadix.Domain.Finance;
using Xunit;

namespace Treadix.Tests.Domain;

public sealed class FinancialCalculatorTests
{
    [Fact]
    public void CalculateLine_WithDiscountAndVat_UsesDecimalAwayFromZeroRounding()
    {
        var line = FinancialCalculator.CalculateLine(quantity: 4, unitPrice: 2450.50m, discountPercent: 5m, vatRatePercent: 20);

        Assert.Equal(9802.00m, line.GrossAmount);
        Assert.Equal(490.10m, line.DiscountAmount);
        Assert.Equal(9311.90m, line.NetAmount);
        Assert.Equal(1862.38m, line.VatAmount);
        Assert.Equal(11174.28m, line.TotalAmount);
    }

    [Fact]
    public void CalculateDocumentTotals_AggregatesMultipleLinesAccurately()
    {
        var l1 = FinancialCalculator.CalculateLine(2, 1500m, 0m, 20);
        var l2 = FinancialCalculator.CalculateLine(4, 2000m, 10m, 20);

        var totals = FinancialCalculator.CalculateDocumentTotals([l1, l2]);

        Assert.Equal(11000.00m, totals.GrossSubtotal);
        Assert.Equal(800.00m, totals.TotalDiscount);
        Assert.Equal(10200.00m, totals.NetSubtotal);
        Assert.Equal(2040.00m, totals.TotalVat);
        Assert.Equal(12240.00m, totals.GrandTotal);
    }

    [Fact]
    public void CalculateProfitMarginPercent_HandlesZeroPurchasePriceSafely()
    {
        Assert.Equal(0m, FinancialCalculator.CalculateProfitMarginPercent(0m, 2000m));
        Assert.Equal(33.33m, FinancialCalculator.CalculateProfitMarginPercent(1500m, 2000m));
    }
}
