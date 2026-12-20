using System.IO.Ports;
using Treadix.Domain.Enums;
using ZXing;
using ZXing.Common;

namespace Treadix.Hardware.Barcodes;

public sealed record HardwareDeviceInfo(
    string DeviceId,
    string Name,
    ScannerConnectionType ConnectionType,
    string Status,
    string PortOrPath);

public sealed class BarcodeHardwareService
{
    public IReadOnlyList<HardwareDeviceInfo> DiscoverDevices()
    {
        var devices = new List<HardwareDeviceInfo>
        {
            new("HID-KEYBOARD", "USB HID Klavye Öykünümlü Barkod Okuyucu", ScannerConnectionType.UsbHid, "Hazır (Otomatik Dinleme)", "HID\\KEYBOARD")
        };

        foreach (var port in SerialPort.GetPortNames().OrderBy(p => p))
        {
            devices.Add(new HardwareDeviceInfo(
                $"COM-{port}",
                $"RS-232 Seri Barkod Okuyucu ({port})",
                ScannerConnectionType.SerialCom,
                "Kullanılabilir",
                port));
        }

        return devices;
    }

    public BitMatrix GenerateMatrix(string content, BarcodeFormat format = BarcodeFormat.CODE_128, int width = 320, int height = 100)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(content);
        var writer = new BarcodeWriterGeneric
        {
            Format = format,
            Options = new EncodingOptions
            {
                Width = width,
                Height = height,
                Margin = 4,
                PureBarcode = false
            }
        };
        return writer.Encode(content.Trim());
    }
}
