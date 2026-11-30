using System.Runtime.Versioning;
using Microsoft.Win32;
using WindowsBatteryLimiter.Core.Hid;

namespace WindowsBatteryLimiter.Core.Razer;

[SupportedOSPlatform("windows")]
public static class RazerDeviceFinder
{
    public const ushort RazerVendorId = 0x1532;

    // Razer laptop product IDs, from the razer-laptop-control project's device list.
    public static readonly IReadOnlySet<ushort> KnownLaptopProductIds = new HashSet<ushort>
    {
        0x020F, 0x0210, 0x0224, 0x0225, 0x022D, 0x022F, 0x0232, 0x0233, 0x0234, 0x0239,
        0x023A, 0x023B, 0x0240, 0x0245, 0x0246, 0x024A, 0x0252, 0x0253, 0x0255, 0x0256,
        0x0259, 0x0268, 0x026A, 0x026D, 0x026E, 0x026F, 0x0270, 0x0276, 0x0279, 0x027A,
        0x028A, 0x028B, 0x028C, 0x029D, 0x029F, 0x02A0, 0x02B6,
    };

    public static IReadOnlyList<HidDeviceInfo> FindControlInterfaces() =>
        HidDevice.Enumerate()
            .Where(d => d.VendorId == RazerVendorId && d.FeatureReportLength == RazerPacket.ReportSize)
            .ToList();

    public static string? GetSystemSku() =>
        Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\BIOS", "SystemSKU", null) as string;
}