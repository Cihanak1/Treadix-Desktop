using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace Treadix.Hardware.Printing;

public interface IRawPrinter
{
    IReadOnlyList<string> GetInstalledPrinters();
    bool SendRawBytes(string printerName, ReadOnlySpan<byte> payload, string documentName = "Treadix Label");
    bool SendRawString(string printerName, string content, string documentName = "Treadix Label");
}

/// <summary>
/// Sends raw thermal printer commands (ZPL II, EPL, ESC/POS) directly to Windows Print Spooler
/// via source-generated LibraryImport calls to winspool.drv without unsafe code.
/// </summary>
public sealed partial class Win32RawPrinter : IRawPrinter
{
    private readonly ILogger<Win32RawPrinter> _logger;

    public Win32RawPrinter(ILogger<Win32RawPrinter> logger)
    {
        _logger = logger;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DOCINFO1
    {
        [MarshalAs(UnmanagedType.LPWStr)] public string pDocName;
        [MarshalAs(UnmanagedType.LPWStr)] public string? pOutputFile;
        [MarshalAs(UnmanagedType.LPWStr)] public string pDataType;
    }

    [DllImport("winspool.drv", EntryPoint = "OpenPrinterW", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool OpenPrinter(string szPrinter, out nint hPrinter, nint pd);

    [LibraryImport("winspool.drv", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ClosePrinter(nint hPrinter);

    [DllImport("winspool.drv", EntryPoint = "StartDocPrinterW", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern int StartDocPrinter(nint hPrinter, int level, ref DOCINFO1 di);

    [LibraryImport("winspool.drv", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool EndDocPrinter(nint hPrinter);

    [LibraryImport("winspool.drv", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool StartPagePrinter(nint hPrinter);

    [LibraryImport("winspool.drv", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool EndPagePrinter(nint hPrinter);

    [LibraryImport("winspool.drv", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool WritePrinter(nint hPrinter, byte[] pBytes, int dwCount, out int dwWritten);

    public IReadOnlyList<string> GetInstalledPrinters()
    {
        var list = new List<string>();
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows NT\CurrentVersion\Devices");
            if (key is not null)
            {
                list.AddRange(key.GetValueNames().OrderBy(n => n, StringComparer.OrdinalIgnoreCase));
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Installed printers could not be enumerated.");
        }
        return list;
    }

    public bool SendRawString(string printerName, string content, string documentName = "Treadix Label") =>
        SendRawBytes(printerName, Encoding.UTF8.GetBytes(content), documentName);

    public bool SendRawBytes(string printerName, ReadOnlySpan<byte> payload, string documentName = "Treadix Label")
    {
        if (string.IsNullOrWhiteSpace(printerName) || payload.IsEmpty)
        {
            return false;
        }

        if (!OpenPrinter(printerName, out var hPrinter, nint.Zero))
        {
            _logger.LogError("OpenPrinter failed for '{Printer}' (Win32 error {Err}).", printerName, Marshal.GetLastWin32Error());
            return false;
        }

        try
        {
            var docInfo = new DOCINFO1
            {
                pDocName = documentName,
                pOutputFile = null,
                pDataType = "RAW"
            };

            if (StartDocPrinter(hPrinter, 1, ref docInfo) <= 0) return false;
            try
            {
                if (!StartPagePrinter(hPrinter)) return false;
                try
                {
                    var buffer = payload.ToArray();
                    return WritePrinter(hPrinter, buffer, buffer.Length, out var written) && written == buffer.Length;
                }
                finally
                {
                    EndPagePrinter(hPrinter);
                }
            }
            finally
            {
                EndDocPrinter(hPrinter);
            }
        }
        finally
        {
            ClosePrinter(hPrinter);
        }
    }
}
