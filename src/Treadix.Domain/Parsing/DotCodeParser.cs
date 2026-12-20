using System.Globalization;
using System.Text.RegularExpressions;

namespace Treadix.Domain.Parsing;

public sealed record DotCodeParseResult(
    bool Ok,
    int Week = 0,
    int Year = 0,
    string ErrorMessage = "");

public static partial class DotCodeParser
{
    [GeneratedRegex(@"^\d{4}$", RegexOptions.Compiled)]
    private static partial Regex FourDigitRegex();

    public static DotCodeParseResult Parse(string? input, int? maxAllowedYear = null)
    {
        var trimmed = (input ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return new DotCodeParseResult(true, 0, 0);
        }

        if (!FourDigitRegex().IsMatch(trimmed))
        {
            return new DotCodeParseResult(false, ErrorMessage: "DOT kodu 4 haneli (HHYY, örn. 2425) olmalıdır.");
        }

        var week = int.Parse(trimmed[..2], CultureInfo.InvariantCulture);
        var yearShort = int.Parse(trimmed[2..], CultureInfo.InvariantCulture);

        if (week < 1 || week > 53)
        {
            return new DotCodeParseResult(false, ErrorMessage: $"Geçersiz DOT haftası ({week}). 01-53 arası olmalıdır.");
        }

        var fullYear = 2000 + yearShort;
        var ceiling = maxAllowedYear ?? (DateTime.UtcNow.Year + 1);
        if (fullYear < 2000 || fullYear > ceiling)
        {
            return new DotCodeParseResult(false, ErrorMessage: $"Geçersiz DOT yılı ({fullYear}). 2000-{ceiling} arası olmalıdır.");
        }

        return new DotCodeParseResult(true, week, fullYear);
    }
}
