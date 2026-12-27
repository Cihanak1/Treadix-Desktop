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
    public void CalculateGrossMarginPercent_And_CalculateMarkupPercent_AreDistinctAndAccurate()
    {
        // Maliyet: 1500, Satış: 2000 -> Brüt Kâr: 500
        // Brüt Kâr Marjı = 500 / 2000 = %25.00
        // Maliyet Üzerinden Kâr Oranı (Markup) = 500 / 1500 = %33.33
        Assert.Equal(25.00m, FinancialCalculator.CalculateGrossMarginPercent(1500m, 2000m));
        Assert.Equal(25.00m, FinancialCalculator.CalculateProfitMarginPercent(1500m, 2000m));
        Assert.Equal(33.33m, FinancialCalculator.CalculateMarkupPercent(1500m, 2000m));

        // R13 gerçek senaryo doğrulaması: Ciro 2.016.100,81 TL, Maliyet 1.612.110,40 TL, Brüt Kâr 403.990,41 TL
        // Brüt Kâr Marjı = 403.990,41 / 2.016.100,81 = %20.04 (Markup = %25.06)
        Assert.Equal(20.04m, FinancialCalculator.CalculateGrossMarginPercent(1_612_110.40m, 2_016_100.81m));
        Assert.Equal(25.06m, FinancialCalculator.CalculateMarkupPercent(1_612_110.40m, 2_016_100.81m));

        // Sıfır / negatif sınır durumları
        Assert.Equal(0m, FinancialCalculator.CalculateGrossMarginPercent(1500m, 0m));
        Assert.Equal(100.00m, FinancialCalculator.CalculateGrossMarginPercent(0m, 2000m));
        Assert.Equal(0m, FinancialCalculator.CalculateMarkupPercent(0m, 2000m));
    }
}
