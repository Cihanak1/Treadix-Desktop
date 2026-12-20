namespace Treadix.Domain.Enums;

public enum DocumentStatus
{
    Pending,
    Confirmed,
    Received,
    Cancelled
}

public enum StockMovementType
{
    Purchase,
    Sale,
    Adjustment,
    TransferIn,
    TransferOut,
    Return
}

public enum LicenseType
{
    Trial,
    Standard,
    Enterprise
}

public enum LicenseStatus
{
    Active,
    Trial,
    Expired,
    GracePeriod,
    Revoked,
    Invalid,
    NotFound
}

public enum PrinterProtocol
{
    Zpl2,
    Epl,
    EscPos
}

public enum ScannerConnectionType
{
    UsbHid,
    SerialCom,
    BluetoothSpp,
    Camera
}

public enum ThemePreference
{
    System,
    Light,
    Dark
}
