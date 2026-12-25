using System.Collections.Concurrent;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using DevExpress.Utils;
using DevExpress.Utils.Svg;

namespace Treadix.Desktop.DevExpress.Services;

/// <summary>
/// Treadix B (Automotive Operations) vektör marka logosu ve renk önbellekli 24x24 monokrom SVG ikon sağlayıcısı.
/// </summary>
public static class BrandAssetProvider
{
    public const string LogoSvgMarkup =
        """
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 28 24">
          <path fill="#E85A26" d="M2,4 H17 L14.5,8.5 H2 Z"/>
          <path fill="#FF8B5A" d="M6.5,11 H14 L10.5,20 H5.5 Z"/>
          <path fill="#E85A26" d="M16.5,11 H22.5 L19,20 H13.5 Z"/>
        </svg>
        """;

    private static readonly Dictionary<string, string> IconPaths = new(StringComparer.OrdinalIgnoreCase)
    {
        ["menu"] = "M3 6h18M3 12h18M3 18h18",
        ["home"] = "M3 4h7v7H3zM14 4h7v4h-7zM3 15h7v5H3zM14 12h7v8h-7z",
        ["dashboard"] = "M3 4h7v7H3zM14 4h7v4h-7zM3 15h7v5H3zM14 12h7v8h-7z",
        ["tire"] = "M22 12a10 10 0 1 1-20 0 10 10 0 1 1 20 0M17 12a5 5 0 1 1-10 0 5 5 0 1 1 10 0M12 2l-2 2m9 1-3 1m6 6-2-2m-1 9-1-3m-6 6 2-2m-9-1 3-1M2 12l2 2M5 5l1 3",
        ["product"] = "M22 12a10 10 0 1 1-20 0 10 10 0 1 1 20 0M17 12a5 5 0 1 1-10 0 5 5 0 1 1 10 0M12 2l-2 2m9 1-3 1m6 6-2-2m-1 9-1-3m-6 6 2-2m-9-1 3-1M2 12l2 2M5 5l1 3",
        ["box"] = "M3 7l9-5 9 5v10l-9 5-9-5zM3 7l9 5 9-5m-9 5v10M7.5 4.5l9 5V13",
        ["stock"] = "M3 7l9-5 9 5v10l-9 5-9-5zM3 7l9 5 9-5m-9 5v10M7.5 4.5l9 5V13",
        ["warehouse"] = "M3 21V8l9-5 9 5v13H3zm4 0V11h10v10M7 14h10M7 17h10",
        ["transfer"] = "M3 7h17l-4-4m4 4-4 4m5 6H4l4-4m-4 4 4 4",
        ["count"] = "M9 5H6a2 2 0 0 0-2 2v13a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V7a2 2 0 0 0-2-2h-3M9 2h6v5H9zM8 14l3 3 5-6",
        ["inventory"] = "M9 5H6a2 2 0 0 0-2 2v13a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V7a2 2 0 0 0-2-2h-3M9 2h6v5H9zM8 14l3 3 5-6",
        ["sale"] = "M3 3h3l2 12h11l2-8H7M11 20a1.4 1.4 0 1 1-2.8 0 1.4 1.4 0 1 1 2.8 0M20 20a1.4 1.4 0 1 1-2.8 0 1.4 1.4 0 1 1 2.8 0",
        ["sales"] = "M3 3h3l2 12h11l2-8H7M11 20a1.4 1.4 0 1 1-2.8 0 1.4 1.4 0 1 1 2.8 0M20 20a1.4 1.4 0 1 1-2.8 0 1.4 1.4 0 1 1 2.8 0",
        ["purchase"] = "M3 17V5h12v12H9m-6 0h1m11-8h4l3 4v4h-1m-6 0h1M9 18a2.5 2.5 0 1 1-5 0 2.5 2.5 0 1 1 5 0m12 0a2.5 2.5 0 1 1-5 0 2.5 2.5 0 1 1 5 0",
        ["wallet"] = "M20 8H5a2 2 0 0 1 0-4h13v4M3 6v13a2 2 0 0 0 2 2h15V8m1 5h-5a2 2 0 0 0 0 4h5z",
        ["finance"] = "M20 8H5a2 2 0 0 1 0-4h13v4M3 6v13a2 2 0 0 0 2 2h15V8m1 5h-5a2 2 0 0 0 0 4h5z",
        ["master"] = "M3 5c0-4 18-4 18 0S3 9 3 5v14c0 4 18 4 18 0V5M3 12c0 4 18 4 18 0",
        ["masterdata"] = "M3 5c0-4 18-4 18 0S3 9 3 5v14c0 4 18 4 18 0V5M3 12c0 4 18 4 18 0",
        ["barcode"] = "M3 5v12M7 5v12M10 5v12M15 5v12M18 5v12M21 5v12M4 20h2m3 0h5m4 0h2",
        ["hardware"] = "M3 5v12M7 5v12M10 5v12M15 5v12M18 5v12M21 5v12M4 20h2m3 0h5m4 0h2",
        ["admin"] = "M12 2l8 3v6c0 6-4 9-8 11-4-2-8-5-8-11V5zM8.5 12l2.5 2.5 5-6",
        ["assistant"] = "M5 4h14a3 3 0 0 1 3 3v9a3 3 0 0 1-3 3H9l-6 3 1-4a3 3 0 0 1-2-3V7a3 3 0 0 1 3-3zM8 10v3m4-5v7m4-5v3",
        ["ai"] = "M5 4h14a3 3 0 0 1 3 3v9a3 3 0 0 1-3 3H9l-6 3 1-4a3 3 0 0 1-2-3V7a3 3 0 0 1 3-3zM8 10v3m4-5v7m4-5v3",
        ["settings"] = "M10 2h4l1 3 3 1 2-.5 2 4-2 2v2l2 2-2 4-3-.5-2 1-1 3h-4l-1-3-2-1-3 .5-2-4 2-2v-2l-2-2 2-4 3 .5 2-1zM15.5 12a3.5 3.5 0 1 1-7 0 3.5 3.5 0 1 1 7 0",
        ["user"] = "M16 7a4 4 0 1 1-8 0 4 4 0 1 1 8 0M4 21v-1a8 6 0 0 1 16 0v1",
        ["search"] = "M18 10.5a7.5 7.5 0 1 1-15 0 7.5 7.5 0 1 1 15 0M16 16l5 5",
        ["bell"] = "M10 20a2.3 2.3 0 0 0 4 0M5 11a7 7 0 1 1 14 0c0 3 2 5 2 6H3c0-1 2-3 2-6M12 2v2",
        ["sun"] = "M16.5 12a4.5 4.5 0 1 1-9 0 4.5 4.5 0 1 1 9 0M12 2v2m0 16v2M2 12h2m16 0h2M5 5l1.4 1.4m11.2 11.2L19 19m0-14-1.4 1.4M6.4 17.6 5 19",
        ["moon"] = "M21.5 14A10 10 0 1 1 10 2.5 9 9 0 0 0 21.5 14z",
        ["theme"] = "M21.5 14A10 10 0 1 1 10 2.5 9 9 0 0 0 21.5 14z",
        ["calendar"] = "M4 5h16a1 1 0 0 1 1 1v14a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1V6a1 1 0 0 1 1-1M8 3v5m8-5v5M3 11h18",
        ["plus"] = "M12 4v16M4 12h16",
        ["minus"] = "M4 12h16",
        ["close"] = "M5 5l14 14M5 19 19 5",
        ["check"] = "M4 12l5 5L20 6",
        ["save"] = "M4 3h13l4 4v14H3V3zM8 3v6h8V3M7 21v-8h10v8",
        ["file"] = "M5 2h10l5 5v15H5zM14 2v6h6M9 12h7m-7 4h7",
        ["excel"] = "M3 4h18v16H3zM3 10h18M3 15h18M9 4v16m6-10v10",
        ["filter"] = "M3 4h18l-7 8v7l-4 2v-9z",
        ["edit"] = "M3 21l5-1L21 7l-4-4L4 16zM14 6l4 4",
        ["trash"] = "M3 6h18m-15 0 1 15h10l1-15M9 6V3h6v3m-5 4v7m4-7v7",
        ["upload"] = "M12 16V3L7 8m5-5 5 5M3 16v5h18v-5",
        ["download"] = "M12 3v13l-5-5m5 5 5-5M3 16v5h18v-5",
        ["print"] = "M6 8V3h12v5M6 18H3V9h18v9h-3M6 14h12v8H6zM17 11h1",
        ["send"] = "M2 3l20 9-20 9 3-9zM5 12h9",
        ["lock"] = "M5 10h14v11H5zM8 10V7a4 4 0 1 1 8 0v3M12 14v3",
        ["info"] = "M22 12a10 10 0 1 1-20 0 10 10 0 1 1 20 0M12 7v.5m-1 4h1V17h1",
        ["refresh"] = "M4 4v6h6M4 10a8.5 8.5 0 0 1 16-1m0 11v-6h-6m6 0a8.5 8.5 0 0 1-16 1",
        ["logout"] = "M10 3H4v18h6m0-9h11l-5-5m5 5-5 5",
        ["alert"] = "M10.2 4a2 2 0 0 1 3.6 0l8.1 14A2 2 0 0 1 20 21H4a2 2 0 0 1-1.9-3zM12 9v5m0 3v.3",
        ["coins"] = "M3 6a7 3 0 1 1 14 0A7 3 0 1 1 3 6v5c0 1.7 3.1 3 7 3M3 11v5c0 1.7 3 3 6 3m8-13v2m5 8a5.5 5.5 0 1 1-11 0 5.5 5.5 0 1 1 11 0",
        ["receipt"] = "M5 2l3 2 4-2 4 2 3-2v20l-3-2-4 2-4-2-3 2zM9 9h6m-6 4h6m-6 4h3",
        ["trend"] = "M3 18l6-7 4 3 8-9m-6 0h6v6",
        ["rise"] = "M6 18 18 6H8m10 0v10",
        ["fall"] = "M6 6l12 12H8m10 0V8",
        ["stop"] = "M5 5h14v14H5z",
        ["chart"] = "M4 3v18h17M8 16v-3m5 3V7m5 9v-6"
    };

    private static readonly ConcurrentDictionary<string, SvgImage> IconCache = new(StringComparer.OrdinalIgnoreCase);

    public static SvgImage CreateLogoSvg()
    {
        return IconCache.GetOrAdd("__logo__", _ =>
        {
            using var ms = new MemoryStream(Encoding.UTF8.GetBytes(LogoSvgMarkup));
            return SvgImage.FromStream(ms);
        });
    }

    public static SvgImage GetIcon(string key, Color color)
    {
        var hex = $"#{color.R:X2}{color.G:X2}{color.B:X2}";
        return CreateStrokeIcon(key, hex);
    }

    public static SvgImage CreateStrokeIcon(string key, string strokeHex = "#DCE4EE")
    {
        var cacheKey = $"{key}|{strokeHex}";
        return IconCache.GetOrAdd(cacheKey, _ =>
        {
            var pathData = IconPaths.TryGetValue(key, out var p) ? p : IconPaths["dashboard"];
            var svg = $"""
                <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24">
                  <path fill="none" stroke="{strokeHex}" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round" d="{pathData}"/>
                </svg>
                """;
            using var ms = new MemoryStream(Encoding.UTF8.GetBytes(svg));
            return SvgImage.FromStream(ms);
        });
    }

    public static SvgImageCollection BuildNavigationSvgCollection(string strokeHex = "#DCE4EE")
    {
        var collection = new SvgImageCollection();
        foreach (var key in IconPaths.Keys)
        {
            collection.Add(key, CreateStrokeIcon(key, strokeHex));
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
        using var bgBrush = new SolidBrush(Color.FromArgb(25, 36, 49));
        g.FillEllipse(bgBrush, pad, pad, outer, outer);

        using var outerPen = new Pen(Color.FromArgb(232, 90, 38), size * 0.14f);
        g.DrawEllipse(outerPen, pad + outerPen.Width / 2f, pad + outerPen.Width / 2f, outer - outerPen.Width, outer - outerPen.Width);

        // Tire tread notches
        using var notchPen = new Pen(Color.FromArgb(255, 139, 90), Math.Max(1.5f, size * 0.045f));
        var cx = size / 2f;
        var cy = size / 2f;
        var r1 = size * 0.30f;
        var r2 = size * 0.44f;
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

        var innerSize = size * 0.24f;
        using var innerBrush = new SolidBrush(Color.White);
        g.FillEllipse(innerBrush, cx - innerSize / 2f, cy - innerSize / 2f, innerSize, innerSize);

        return bmp;
    }

    private static Icon? _cachedAppIcon;

    public static Icon CreateAppIcon()
    {
        if (_cachedAppIcon is not null)
            return _cachedAppIcon;

        using var bmp = CreateLogoBitmap(32);
        var hIcon = bmp.GetHicon();
        _cachedAppIcon = Icon.FromHandle(hIcon);
        return _cachedAppIcon;
    }

    public static byte[] CreateLogoPngBytes(int size = 96)
    {
        using var bmp = CreateLogoBitmap(size);
        using var ms = new MemoryStream();
        bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
        return ms.ToArray();
    }
}
