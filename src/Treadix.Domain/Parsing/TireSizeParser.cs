using System.Globalization;
using System.Text.RegularExpressions;

namespace Treadix.Domain.Parsing;

public sealed record TireSizeParseResult(
    bool Ok,
    int Width = 0,
    int Height = 0,
    decimal Radius = 0m,
    int LoadIndex = 0,
    string SpeedIndex = "",
    bool IsCommercial = false,
    string RawInput = "",
    string ErrorMessage = "");

public static partial class TireSizeParser
{
    // Standard aspect ratio regex tested FIRST to prevent "205 55 16" from being misparsed as commercial no-aspect
    [GeneratedRegex(@"^(\d{2,3})[\s/\-]+(\d{2,3})(?:[\s/\-]*Z?R?[\s/\-]*)(\d{2}(?:\.\d)?)(?:\s*(C))?(?:[\s/\-]+(\d{2,3})(?:/\d{2,3})?)?(?:\s*([A-Z]{1,3}))?$", RegexOptions.Compiled)]
    private static partial Regex WithAspectRegex();

    // Commercial / no-aspect ratio (requires explicit R or C or two-number pattern with R, e.g., 195R14C, 185/14C)
    [GeneratedRegex(@"^(\d{2,3})(?:[\s/\-]*Z?R[\s/\-]*|[\s/\-]+)(\d{2}(?:\.\d)?)\s*(C)(?:[\s/\-]+(\d{2,3})(?:/\d{2,3})?)?(?:\s*([A-Z]{1,3}))?$|^(\d{2,3})[\s/\-]*Z?R[\s/\-]*(\d{2}(?:\.\d)?)(?:[\s/\-]+(\d{2,3})(?:/\d{2,3})?)?(?:\s*([A-Z]{1,3}))?$", RegexOptions.Compiled)]
    private static partial Regex NoAspectRegex();

    // Compact numeric with aspect: 2055516, 2055516C, 2055516 91V
    [GeneratedRegex(@"^(\d{3})(\d{2})(\d{2})(C)?(?:\s*(\d{2,3}))?(?:\s*([A-Z]{1,3}))?$", RegexOptions.Compiled)]
    private static partial Regex CompactAspectRegex();

    // Compact numeric commercial: 19514C
    [GeneratedRegex(@"^(\d{3})(\d{2})(C)(?:\s*(\d{2,3}))?(?:\s*([A-Z]{1,3}))?$", RegexOptions.Compiled)]
    private static partial Regex CompactNoAspectRegex();

    [GeneratedRegex(@"\s+", RegexOptions.Compiled)]
    private static partial Regex MultiSpaceRegex();

    public static TireSizeParseResult Parse(string? input)
    {
        var raw = (input ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(raw))
        {
            return new TireSizeParseResult(false, RawInput: raw, ErrorMessage: "Lastik ebadı boş olamaz.");
        }

        var normalized = MultiSpaceRegex().Replace(raw.ToUpperInvariant().Replace(',', '.'), " ");

        // 1. Standard width/height R radius (e.g., 205/55R16 91V, 205 55 16, 215/75R17.5 126M)
        var m = WithAspectRegex().Match(normalized);
        if (m.Success)
        {
            return BuildResult(
                raw,
                int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture),
                int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture),
                decimal.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture),
                m.Groups[5].Success ? int.Parse(m.Groups[5].Value, CultureInfo.InvariantCulture) : 0,
                m.Groups[6].Success ? m.Groups[6].Value : string.Empty,
                m.Groups[4].Success);
        }

        // 2. Commercial / no-aspect ratio (e.g., 195R14C, 185/14C, 195R15)
        m = NoAspectRegex().Match(normalized);
        if (m.Success)
        {
            if (m.Groups[1].Success)
            {
                return BuildResult(
                    raw,
                    int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture),
                    0,
                    decimal.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture),
                    m.Groups[4].Success ? int.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture) : 0,
                    m.Groups[5].Success ? m.Groups[5].Value : string.Empty,
                    true);
            }

            return BuildResult(
                raw,
                int.Parse(m.Groups[6].Value, CultureInfo.InvariantCulture),
                0,
                decimal.Parse(m.Groups[7].Value, CultureInfo.InvariantCulture),
                m.Groups[8].Success ? int.Parse(m.Groups[8].Value, CultureInfo.InvariantCulture) : 0,
                m.Groups[9].Success ? m.Groups[9].Value : string.Empty,
                false);
        }

        // 3. Compact numeric with aspect (e.g., 2055516)
        m = CompactAspectRegex().Match(normalized);
        if (m.Success)
        {
            return BuildResult(
                raw,
                int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture),
                int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture),
                decimal.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture),
                m.Groups[5].Success ? int.Parse(m.Groups[5].Value, CultureInfo.InvariantCulture) : 0,
                m.Groups[6].Success ? m.Groups[6].Value : string.Empty,
                m.Groups[4].Success);
        }

        // 4. Compact commercial (e.g., 19514C)
        m = CompactNoAspectRegex().Match(normalized);
        if (m.Success)
        {
            return BuildResult(
                raw,
                int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture),
                0,
                decimal.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture),
                m.Groups[4].Success ? int.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture) : 0,
                m.Groups[5].Success ? m.Groups[5].Value : string.Empty,
                true);
        }

        return new TireSizeParseResult(false, RawInput: raw, ErrorMessage: $"Geçersiz lastik ebadı formatı: '{raw}'");
    }

    public static string Format(int width, int height, decimal radius, int loadIndex = 0, string? speedIndex = null, bool isCommercial = false)
    {
        if (width <= 0 || radius <= 0m)
        {
            return string.Empty;
        }

        var radiusStr = radius == decimal.Truncate(radius)
            ? ((int)radius).ToString(CultureInfo.InvariantCulture)
            : radius.ToString("0.#", CultureInfo.InvariantCulture);

        var core = height > 0
            ? $"{width}/{height}R{radiusStr}"
            : $"{width}R{radiusStr}";

        if (isCommercial)
        {
            core += "C";
        }

        var tail = string.Empty;
        if (loadIndex > 0)
        {
            tail += $" {loadIndex}";
        }

        if (!string.IsNullOrWhiteSpace(speedIndex))
        {
            tail += loadIndex > 0 ? speedIndex.Trim().ToUpperInvariant() : $" {speedIndex.Trim().ToUpperInvariant()}";
        }

        return core + tail;
    }

    public static string NormalizeForSearch(string? input)
    {
        var parsed = Parse(input);
        if (!parsed.Ok)
        {
            return (input ?? string.Empty).Trim().ToUpperInvariant();
        }

        var radiusStr = parsed.Radius == decimal.Truncate(parsed.Radius)
            ? ((int)parsed.Radius).ToString(CultureInfo.InvariantCulture)
            : parsed.Radius.ToString("0.#", CultureInfo.InvariantCulture);

        return parsed.Height > 0
            ? $"{parsed.Width}{parsed.Height}{radiusStr}"
            : $"{parsed.Width}{radiusStr}";
    }

    private static TireSizeParseResult BuildResult(
        string raw, int width, int height, decimal radius, int loadIndex, string speedIndex, bool isCommercial)
    {
        if (width < 80 || width > 500)
        {
            return new TireSizeParseResult(false, RawInput: raw, ErrorMessage: $"Taban genişliği aralık dışı ({width}).");
        }

        if (height != 0 && (height < 20 || height > 100))
        {
            return new TireSizeParseResult(false, RawInput: raw, ErrorMessage: $"Yanak oranı aralık dışı ({height}).");
        }

        if (radius < 8m || radius > 30m)
        {
            return new TireSizeParseResult(false, RawInput: raw, ErrorMessage: $"Jant çapı aralık dışı ({radius}).");
        }

        return new TireSizeParseResult(true, width, height, radius, loadIndex, speedIndex, isCommercial, raw);
    }
}
