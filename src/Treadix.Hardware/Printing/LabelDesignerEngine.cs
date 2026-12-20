using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Treadix.Domain.Enums;

namespace Treadix.Hardware.Printing;

public sealed record LabelRenderData(
    string ProductCode,
    string BrandName,
    string TireSize,
    string Barcode,
    string PriceText,
    string DotCode);

public sealed partial class LabelDesignerEngine
{
    [GeneratedRegex(@"^[a-zA-Z0-9_\-\s]{1,64}$", RegexOptions.Compiled)]
    private static partial Regex SafeTemplateNameRegex();

    public string Render(PrinterProtocol protocol, LabelRenderData data) => protocol switch
    {
        PrinterProtocol.Zpl2 => BuildZpl2(data),
        PrinterProtocol.Epl => BuildEpl(data),
        PrinterProtocol.EscPos => BuildEscPos(data),
        _ => BuildZpl2(data)
    };

    public string ResolveSafeTemplatePath(string templatesRoot, string templateName)
    {
        var trimmed = (templateName ?? string.Empty).Trim();
        if (!SafeTemplateNameRegex().IsMatch(trimmed))
        {
            throw new ArgumentException("Geçersiz şablon adı. Yalnızca harf, rakam, tire ve alt çizgi kullanılabilir.", nameof(templateName));
        }

        var fullRoot = Path.GetFullPath(templatesRoot);
        var targetPath = Path.GetFullPath(Path.Combine(fullRoot, $"{trimmed}.json"));

        if (!targetPath.StartsWith(fullRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Şablon yolu izin verilen dizin dışına çıkamaz.");
        }

        return targetPath;
    }

    public async Task SaveTemplateAsync(string templatesRoot, string templateName, string jsonContent, CancellationToken ct = default)
    {
        // Validate JSON syntax before saving
        using var _ = JsonDocument.Parse(jsonContent);
        Directory.CreateDirectory(templatesRoot);
        var path = ResolveSafeTemplatePath(templatesRoot, templateName);
        await File.WriteAllTextAsync(path, jsonContent, Encoding.UTF8, ct);
    }

    private static string BuildZpl2(LabelRenderData d) =>
        $"^XA\n^CF0,32\n^FO30,25^FD{Sanitize(d.BrandName)}^FS\n^CF0,42\n^FO30,65^FD{Sanitize(d.TireSize)}^FS\n^CF0,24\n^FO30,115^FDSKU: {Sanitize(d.ProductCode)}  DOT: {Sanitize(d.DotCode)}^FS\n^BY2,3,70\n^FO30,150^BCN,,Y,N^FD{Sanitize(d.Barcode)}^FS\n^CF0,30\n^FO30,255^FD{Sanitize(d.PriceText)}^FS\n^XZ\n";

    private static string BuildEpl(LabelRenderData d) =>
        $"N\nq480\nQ320,24\nA30,20,0,4,1,1,N,\"{Sanitize(d.BrandName)}\"\nA30,65,0,4,1,2,N,\"{Sanitize(d.TireSize)}\"\nA30,120,0,2,1,1,N,\"SKU:{Sanitize(d.ProductCode)} DOT:{Sanitize(d.DotCode)}\"\nB30,155,0,1,2,4,65,B,\"{Sanitize(d.Barcode)}\"\nA30,250,0,3,1,1,N,\"{Sanitize(d.PriceText)}\"\nP1\n";

    private static string BuildEscPos(LabelRenderData d) =>
        $"\x1B@\x1Ba\x01\x1B!\x30{Sanitize(d.BrandName)}\n{Sanitize(d.TireSize)}\n\x1B!\x00SKU: {Sanitize(d.ProductCode)} | DOT: {Sanitize(d.DotCode)}\nBARKOD: {Sanitize(d.Barcode)}\nFIYAT: {Sanitize(d.PriceText)}\n\n\n\x1DV\x41\x03";

    private static string Sanitize(string value) =>
        (value ?? string.Empty).Replace("^", "").Replace("~", "").Replace("\"", "'").Trim();
}
