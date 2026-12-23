using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using DevExpress.Utils;
using DevExpress.Utils.Svg;

namespace Treadix.Desktop.DevExpress.Services;

/// <summary>
/// Treadix kurumsal vektör logosu ve 16x16 monokrom SVG navigasyon ikonlarını üretir (sıfır emoji).
/// </summary>
public static class BrandAssetProvider
{
    public const string LogoSvgMarkup =
        """
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24">
          <path fill="#0D7A5F" fill-rule="evenodd" d="M12,2 A10,10 0 1,0 22,12 A10,10 0 0,0 12,2 Z M12,5.5 A6.5,6.5 0 1,1 5.5,12 A6.5,6.5 0 0,1 12,5.5 Z"/>
          <path fill="#10B981" d="M12,8.5 A3.5,3.5 0 1,0 15.5,12 A3.5,3.5 0 0,0 12,8.5 Z"/>
        </svg>
        """;

    private static readonly Dictionary<string, string> IconPaths = new(StringComparer.OrdinalIgnoreCase)
    {
        ["dashboard"] = "M3,3 H10 V10 H3 Z M14,3 H21 V10 H14 Z M3,14 H10 V21 H3 Z M14,14 H21 V21 H14 Z",
        ["product"] = "M21,16 V8 L12,3 L3,8 V16 L12,21 L21,16 Z M12,12 L21,8 M12,12 V21 M12,12 L3,8",
        ["stock"] = "M4,20 H20 V18 H4 V20 Z M5,15 H8 V9 H5 V15 Z M10.5,15 H13.5 V5 H10.5 V15 Z M16,15 H19 V11 H16 V15 Z",
        ["warehouse"] = "M3,10 L12,4 L21,10 V20 H3 Z M8,20 V13 H16 V20",
        ["transfer"] = "M4,8 H18 L14,4 M20,16 H6 L10,20",
        ["inventory"] = "M9,3 H15 V5 H19 V21 H5 V5 H9 V3 Z M9,11 L11,13 L15,9 M9,16 H15",
        ["sales"] = "M4,4 H20 V20 L17,18 L14,20 L12,18 L10,20 L7,18 L4,20 V4 Z M8,9 H16 M8,13 H13",
        ["purchase"] = "M6,6 H21 L19,14 H8 L6,6 Z M6,6 L5,3 H2",
        ["finance"] = "M3,6 H21 V18 H3 Z M3,10 H21 M7,14 H11",
        ["masterdata"] = "M4,6 H20 M4,12 H20 M4,18 H20",
        ["hardware"] = "M4,5 V19 M7,5 V19 M11,5 V19 M14,5 V19 M18,5 V19 M20,5 V19",
        ["admin"] = "M12,3 L4,7 V12 C4,16.5 7.4,20.7 12,22 C16.6,20.7 20,16.5 20,12 V7 L12,3 Z",
        ["settings"] = "M12,8 A4,4 0 1,0 12,16 A4,4 0 1,0 12,8 Z M12,2 V5 M12,19 V22 M2,12 H5 M19,12 H22",
        ["ai"] = "M12,3 L14.2,8.8 L20,11 L14.2,13.2 L12,19 L9.8,13.2 L4,11 L9.8,8.8 Z",
        ["theme"] = "M12,3 A9,9 0 1,0 21,12 A7,7 0 0,1 12,3 Z",
        ["search"] = "M10.5,3 A7.5,7.5 0 1,0 10.5,18 A7.5,7.5 0 0,0 10.5,3 Z M16,16 L21,21",
        ["bell"] = "M12,3 A6,6 0 0,0 6,9 V15 L4,17 V18 H20 V17 L18,15 V9 A6,6 0 0,0 12,3 Z M10,19 A2,2 0 0,0 14,19",
        ["user"] = "M12,4 A4,4 0 1,0 12,12 A4,4 0 1,0 12,4 Z M4,20 C4,16 7.5,14 12,14 C16.5,14 20,16 20,20"
    };

    public static SvgImage CreateLogoSvg()
    {
        using var ms = new MemoryStream(Encoding.UTF8.GetBytes(LogoSvgMarkup));
        return SvgImage.FromStream(ms);
    }

    public static SvgImage CreateStrokeIcon(string key, string strokeHex = "#0D7A5F")
    {
        var pathData = IconPaths.TryGetValue(key, out var p) ? p : IconPaths["dashboard"];
        var svg = $"""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24">
              <path fill="none" stroke="{strokeHex}" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" d="{pathData}"/>
            </svg>
            """;
        using var ms = new MemoryStream(Encoding.UTF8.GetBytes(svg));
        return SvgImage.FromStream(ms);
    }

    public static SvgImageCollection BuildNavigationSvgCollection()
    {
        var collection = new SvgImageCollection();
        foreach (var key in IconPaths.Keys)
        {
            collection.Add(key, CreateStrokeIcon(key));
        }
        return collection;
    }

    public static Bitmap CreateLogoBitmap(int size = 64)
    {
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        var pad = size * 0.08f;
        var outer = size - pad * 2;
        using var outerPen = new Pen(Color.FromArgb(13, 122, 95), size * 0.16f);
        g.DrawEllipse(outerPen, pad + outerPen.Width / 2f, pad + outerPen.Width / 2f, outer - outerPen.Width, outer - outerPen.Width);

        // Tire tread notches
        using var notchPen = new Pen(Color.FromArgb(17, 24, 39), Math.Max(1.5f, size * 0.04f));
        var cx = size / 2f;
        var cy = size / 2f;
        var r1 = size * 0.34f;
        var r2 = size * 0.46f;
        for (var i = 0; i < 8; i++)
        {
            var angle = i * Math.PI / 4.0;
            g.DrawLine(
                notchPen,
                cx + (float)(Math.Cos(angle) * r1),
                cy + (float)(Math.Sin(angle) * r1),
                cx + (float)(Math.Cos(angle) * r2),
                cy + (float)(Math.Sin(angle) * r2));
        }

        var innerSize = size * 0.28f;
        using var innerBrush = new SolidBrush(Color.FromArgb(16, 185, 129));
        g.FillEllipse(innerBrush, cx - innerSize / 2f, cy - innerSize / 2f, innerSize, innerSize);

        return bmp;
    }

    public static Icon CreateAppIcon()
    {
        using var bmp = CreateLogoBitmap(32);
        var hIcon = bmp.GetHicon();
        return Icon.FromHandle(hIcon);
    }

    public static byte[] CreateLogoPngBytes(int size = 96)
    {
        using var bmp = CreateLogoBitmap(size);
        using var ms = new MemoryStream();
        bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
        return ms.ToArray();
    }
}
