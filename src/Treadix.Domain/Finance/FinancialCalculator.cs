namespace Treadix.Domain.Finance;

public sealed record LineCalculationResult(
    decimal GrossAmount,
    decimal DiscountAmount,
    decimal NetAmount,
    decimal VatAmount,
    decimal TotalAmount);

public sealed record DocumentTotalsResult(
    decimal GrossSubtotal,
    decimal TotalDiscount,
    decimal NetSubtotal,
    decimal TotalVat,
    decimal GrandTotal);

public static class FinancialCalculator
{
    public static decimal RoundCurrency(decimal value) =>
        decimal.Round(value, 2, MidpointRounding.AwayFromZero);

    public static LineCalculationResult CalculateLine(
        int quantity,
        decimal unitPrice,
        decimal discountPercent = 0m,
        int vatRatePercent = 20)
    {
        if (quantity < 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Miktar negatif olamaz.");
        if (unitPrice < 0m) throw new ArgumentOutOfRangeException(nameof(unitPrice), "Birim fiyat negatif olamaz.");
        if (discountPercent < 0m || discountPercent > 100m)
            throw new ArgumentOutOfRangeException(nameof(discountPercent), "İskonto 0-100 aralığında olmalıdır.");
        if (vatRatePercent < 0 || vatRatePercent > 100)
            throw new ArgumentOutOfRangeException(nameof(vatRatePercent), "KDV oranı 0-100 aralığında olmalıdır.");

        var gross = RoundCurrency(quantity * unitPrice);
        var discount = RoundCurrency(gross * (discountPercent / 100m));
        var net = RoundCurrency(gross - discount);
        var vat = RoundCurrency(net * (vatRatePercent / 100m));
        var total = RoundCurrency(net + vat);

        return new LineCalculationResult(gross, discount, net, vat, total);
    }

    public static DocumentTotalsResult CalculateDocumentTotals(IEnumerable<LineCalculationResult> lines)
    {
        decimal gross = 0m, discount = 0m, net = 0m, vat = 0m, total = 0m;
        foreach (var line in lines)
        {
            gross += line.GrossAmount;
            discount += line.DiscountAmount;
            net += line.NetAmount;
            vat += line.VatAmount;
            total += line.TotalAmount;
        }

        return new DocumentTotalsResult(
            RoundCurrency(gross),
            RoundCurrency(discount),
            RoundCurrency(net),
            RoundCurrency(vat),
            RoundCurrency(total));
    }

    public static decimal CalculatePriceWithVat(decimal netPrice, int vatRatePercent) =>
        RoundCurrency(netPrice * (1m + vatRatePercent / 100m));

    /// <summary>
    /// Brüt kâr marjı (%): ((Net Satış - Maliyet) / Net Satış) * 100.
    /// Net satış sıfır veya negatifse 0 döner.
    /// </summary>
    public static decimal CalculateGrossMarginPercent(decimal cost, decimal netRevenue)
    {
        if (netRevenue <= 0m) return 0m;
        return decimal.Round(((netRevenue - cost) / netRevenue) * 100m, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Maliyet üzerinden kâr oranı / Markup (%): ((Satış Fiyatı - Alış Maliyeti) / Alış Maliyeti) * 100.
    /// Alış maliyeti sıfır veya negatifse 0 döner.
    /// </summary>
    public static decimal CalculateMarkupPercent(decimal cost, decimal salePrice)
    {
        if (cost <= 0m) return 0m;
        return decimal.Round(((salePrice - cost) / cost) * 100m, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Brüt kâr marjı (%) hesaplar; CalculateGrossMarginPercent ile eşdeğerdir.
    /// </summary>
    public static decimal CalculateProfitMarginPercent(decimal purchasePrice, decimal salePrice) =>
        CalculateGrossMarginPercent(purchasePrice, salePrice);
}
