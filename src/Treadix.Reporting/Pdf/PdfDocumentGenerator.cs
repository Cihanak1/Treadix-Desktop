using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Fonts;
using Treadix.Domain.Finance;

namespace Treadix.Reporting.Pdf;

public sealed record DocumentPdfItem(
    string Code,
    string Description,
    int Quantity,
    decimal UnitPrice,
    decimal DiscountPercent,
    int VatRate);

public sealed record DocumentPdfModel(
    string Title,
    string DocumentNumber,
    DateTimeOffset DocumentDate,
    string CounterpartyLabel,
    string CounterpartyName,
    string WarehouseName,
    string StatusText,
    string? Note,
    IReadOnlyList<DocumentPdfItem> Items);

public sealed class PdfDocumentGenerator
{
    static PdfDocumentGenerator()
    {
        GlobalFontSettings.FontResolver ??= new WindowsSystemFontResolver();
    }

    private sealed class WindowsSystemFontResolver : IFontResolver
    {
        private static readonly string FontsDir = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);

        public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic)
        {
            var key = (isBold, isItalic) switch
            {
                (true, true) => "segoeui-bi",
                (true, false) => "segoeui-b",
                (false, true) => "segoeui-i",
                _ => "segoeui-r"
            };
            return new FontResolverInfo(key);
        }

        public byte[]? GetFont(string faceName)
        {
            var candidates = faceName switch
            {
                "segoeui-bi" => new[] { "segoeuiz.ttf", "arialbi.ttf", "segoeui.ttf", "arial.ttf" },
                "segoeui-b" => new[] { "segoeuib.ttf", "arialbd.ttf", "segoeui.ttf", "arial.ttf" },
                "segoeui-i" => new[] { "segoeuii.ttf", "ariali.ttf", "segoeui.ttf", "arial.ttf" },
                _ => new[] { "segoeui.ttf", "arial.ttf" }
            };

            foreach (var file in candidates)
            {
                var path = Path.Combine(FontsDir, file);
                if (File.Exists(path))
                {
                    return File.ReadAllBytes(path);
                }
            }
            return null;
        }
    }

    public byte[] GenerateCommercialDocumentPdf(DocumentPdfModel model)
    {
        var doc = new Document();
        doc.Info.Title = $"{model.Title} - {model.DocumentNumber}";
        doc.Info.Author = "Treadix ERP";

        var section = doc.AddSection();
        section.PageSetup.PageFormat = PageFormat.A4;
        section.PageSetup.LeftMargin = Unit.FromCentimeter(1.5);
        section.PageSetup.RightMargin = Unit.FromCentimeter(1.5);
        section.PageSetup.TopMargin = Unit.FromCentimeter(1.5);
        section.PageSetup.BottomMargin = Unit.FromCentimeter(1.8);

        AddBrandedHeaderAndFooter(section, model.Title);

        var meta = section.AddParagraph();
        meta.Format.Font.Name = "Segoe UI";
        meta.Format.Font.Size = 9.5;
        meta.AddFormattedText("Belge No: ", TextFormat.Bold);
        meta.AddText($"{model.DocumentNumber}    ");
        meta.AddFormattedText("Tarih: ", TextFormat.Bold);
        meta.AddText($"{model.DocumentDate.ToLocalTime():dd.MM.yyyy HH:mm}    ");
        meta.AddFormattedText("Durum: ", TextFormat.Bold);
        meta.AddText($"{LocalizeStatusText(model.StatusText)}\n");
        meta.AddFormattedText($"{model.CounterpartyLabel}: ", TextFormat.Bold);
        meta.AddText($"{model.CounterpartyName}    ");
        meta.AddFormattedText("Depo: ", TextFormat.Bold);
        meta.AddText(model.WarehouseName);
        meta.Format.SpaceAfter = Unit.FromPoint(10);

        var table = section.AddTable();
        table.Borders.Width = 0.5;
        table.Borders.Color = Colors.LightGray;
        table.Format.Font.Name = "Segoe UI";
        table.Format.Font.Size = 8.5;

        table.AddColumn(Unit.FromCentimeter(3.2)); // SKU
        table.AddColumn(Unit.FromCentimeter(6.0)); // Ürün
        table.AddColumn(Unit.FromCentimeter(1.5)); // Adet
        table.AddColumn(Unit.FromCentimeter(2.3)); // Birim
        table.AddColumn(Unit.FromCentimeter(1.5)); // İsk%
        table.AddColumn(Unit.FromCentimeter(1.3)); // KDV%
        table.AddColumn(Unit.FromCentimeter(2.2)); // Toplam

        var headRow = table.AddRow();
        headRow.HeadingFormat = true;
        headRow.Shading.Color = Colors.WhiteSmoke;
        headRow.Format.Font.Bold = true;
        var headers = new[] { "Ürün Kodu", "Açıklama / Ebat", "Adet", "Birim Fiyat", "İsk %", "KDV %", "Toplam" };
        for (var i = 0; i < headers.Length; i++)
        {
            headRow.Cells[i].AddParagraph(headers[i]);
        }

        var lineResults = new List<LineCalculationResult>();
        foreach (var item in model.Items)
        {
            var calc = FinancialCalculator.CalculateLine(item.Quantity, item.UnitPrice, item.DiscountPercent, item.VatRate);
            lineResults.Add(calc);

            var row = table.AddRow();
            row.Cells[0].AddParagraph(item.Code);
            row.Cells[1].AddParagraph(item.Description);
            row.Cells[2].AddParagraph(item.Quantity.ToString()).Format.Alignment = ParagraphAlignment.Right;
            row.Cells[3].AddParagraph($"{item.UnitPrice:N2} ₺").Format.Alignment = ParagraphAlignment.Right;
            row.Cells[4].AddParagraph($"{item.DiscountPercent:0.##}%").Format.Alignment = ParagraphAlignment.Right;
            row.Cells[5].AddParagraph($"%{item.VatRate}").Format.Alignment = ParagraphAlignment.Right;
            row.Cells[6].AddParagraph($"{calc.TotalAmount:N2} ₺").Format.Alignment = ParagraphAlignment.Right;
        }

        var totals = FinancialCalculator.CalculateDocumentTotals(lineResults);
        var summary = section.AddParagraph();
        summary.Format.SpaceBefore = Unit.FromPoint(12);
        summary.Format.Alignment = ParagraphAlignment.Right;
        summary.Format.Font.Name = "Segoe UI";
        summary.Format.Font.Size = 10;
        summary.AddText($"Ara Toplam: {totals.GrossSubtotal:N2} ₺\n");
        summary.AddText($"Toplam İskonto: -{totals.TotalDiscount:N2} ₺\n");
        summary.AddText($"Net Tutar: {totals.NetSubtotal:N2} ₺\n");
        summary.AddText($"KDV Toplamı: {totals.TotalVat:N2} ₺\n");
        summary.AddFormattedText($"GENEL TOPLAM: {totals.GrandTotal:N2} ₺", TextFormat.Bold);

        if (!string.IsNullOrWhiteSpace(model.Note))
        {
            var noteP = section.AddParagraph($"Not: {model.Note}");
            noteP.Format.SpaceBefore = Unit.FromPoint(8);
            noteP.Format.Font.Name = "Segoe UI";
            noteP.Format.Font.Size = 8.5;
            noteP.Format.Font.Italic = true;
        }

        var renderer = new PdfDocumentRenderer { Document = doc };
        renderer.RenderDocument();

        using var ms = new MemoryStream();
        renderer.PdfDocument.Save(ms, closeStream: false);
        return ms.ToArray();
    }

    public byte[] GenerateStockSummaryReportPdf(string title, IReadOnlyList<(string Warehouse, string Code, string Brand, string TireSize, int Qty, int MinStock)> rows)
    {
        var doc = new Document();
        doc.Info.Title = title;
        doc.Info.Author = "Treadix";

        var section = doc.AddSection();
        section.PageSetup.PageFormat = PageFormat.A4;
        section.PageSetup.LeftMargin = Unit.FromCentimeter(1.5);
        section.PageSetup.RightMargin = Unit.FromCentimeter(1.5);
        section.PageSetup.BottomMargin = Unit.FromCentimeter(1.8);

        AddBrandedHeaderAndFooter(section, title);

        var sub = section.AddParagraph($"Oluşturma Tarihi: {DateTime.Now:dd.MM.yyyy HH:mm}   |   Toplam Satır: {rows.Count}");
        sub.Format.Font.Name = "Segoe UI";
        sub.Format.Font.Size = 9;
        sub.Format.SpaceAfter = Unit.FromPoint(8);

        var table = section.AddTable();
        table.Borders.Width = 0.5;
        table.Borders.Color = Colors.LightGray;
        table.Format.Font.Name = "Segoe UI";
        table.Format.Font.Size = 8.5;

        table.AddColumn(Unit.FromCentimeter(3.5));
        table.AddColumn(Unit.FromCentimeter(3.5));
        table.AddColumn(Unit.FromCentimeter(2.8));
        table.AddColumn(Unit.FromCentimeter(4.4));
        table.AddColumn(Unit.FromCentimeter(1.8));
        table.AddColumn(Unit.FromCentimeter(1.8));

        var hdr = table.AddRow();
        hdr.HeadingFormat = true;
        hdr.Shading.Color = Colors.WhiteSmoke;
        hdr.Format.Font.Bold = true;
        var cols = new[] { "Depo", "Ürün Kodu", "Marka", "Ebat", "Mevcut", "Min." };
        for (var i = 0; i < cols.Length; i++) hdr.Cells[i].AddParagraph(cols[i]);

        foreach (var r in rows)
        {
            var row = table.AddRow();
            row.Cells[0].AddParagraph(r.Warehouse);
            row.Cells[1].AddParagraph(r.Code);
            row.Cells[2].AddParagraph(r.Brand);
            row.Cells[3].AddParagraph(r.TireSize);
            row.Cells[4].AddParagraph(r.Qty.ToString()).Format.Alignment = ParagraphAlignment.Right;
            row.Cells[5].AddParagraph(r.MinStock.ToString()).Format.Alignment = ParagraphAlignment.Right;
        }

        var renderer = new PdfDocumentRenderer { Document = doc };
        renderer.RenderDocument();
        using var ms = new MemoryStream();
        renderer.PdfDocument.Save(ms, closeStream: false);
        return ms.ToArray();
    }

    private static void AddBrandedHeaderAndFooter(Section section, string reportTitle)
    {
        var brandTable = section.AddTable();
        brandTable.Borders.Visible = false;
        brandTable.AddColumn(Unit.FromCentimeter(1.4));
        brandTable.AddColumn(Unit.FromCentimeter(16.6));

        var row = brandTable.AddRow();
        var emblemCell = row.Cells[0];
        emblemCell.Shading.Color = Color.FromRgb(13, 122, 95);
        emblemCell.VerticalAlignment = VerticalAlignment.Center;
        var emblemP = emblemCell.AddParagraph("TX");
        emblemP.Format.Alignment = ParagraphAlignment.Center;
        emblemP.Format.Font.Name = "Segoe UI";
        emblemP.Format.Font.Size = 12;
        emblemP.Format.Font.Bold = true;
        emblemP.Format.Font.Color = Colors.White;

        var titleCell = row.Cells[1];
        titleCell.VerticalAlignment = VerticalAlignment.Center;
        var titleP = titleCell.AddParagraph($"  TREADIX ERP — {reportTitle.ToUpper(new System.Globalization.CultureInfo("tr-TR"))}");
        titleP.Format.Font.Name = "Segoe UI";
        titleP.Format.Font.Size = 13;
        titleP.Format.Font.Bold = true;
        titleP.Format.Font.Color = Color.FromRgb(17, 24, 39);

        var spacer = section.AddParagraph();
        spacer.Format.SpaceAfter = Unit.FromPoint(6);

        var footer = section.Footers.Primary.AddParagraph();
        footer.Format.Font.Name = "Segoe UI";
        footer.Format.Font.Size = 8;
        footer.Format.Font.Color = Colors.Gray;
        footer.Format.Alignment = ParagraphAlignment.Right;
        footer.AddText($"Treadix Lastik & Depo Yönetim Sistemi  |  {DateTime.Now:dd.MM.yyyy HH:mm}  |  Sayfa ");
        footer.AddPageField();
        footer.AddText(" / ");
        footer.AddNumPagesField();
    }

    private static string LocalizeStatusText(string? status) => (status ?? string.Empty).Trim() switch
    {
        var s when s.Equals("Confirmed", StringComparison.OrdinalIgnoreCase) => "Onaylandı",
        var s when s.Equals("Pending", StringComparison.OrdinalIgnoreCase) => "Bekliyor",
        var s when s.Equals("Cancelled", StringComparison.OrdinalIgnoreCase) => "İptal Edildi",
        var s when s.Equals("Received", StringComparison.OrdinalIgnoreCase) => "Teslim Alındı",
        var other => other
    };
}
