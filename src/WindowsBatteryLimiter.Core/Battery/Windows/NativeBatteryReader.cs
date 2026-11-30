using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using Microsoft.Win32.SafeHandles;
using static WindowsBatteryLimiter.Core.Battery.Windows.NativeMethods;

namespace WindowsBatteryLimiter.Core.Battery.Windows;

[SupportedOSPlatform("windows")]
public sealed class NativeBatteryReader : IBatteryReader
{
    private static readonly IntPtr InvalidHandle = new(-1);

    public IReadOnlyList<BatteryInfo> ReadAll()
    {
        var batteries = new List<BatteryInfo>();
        foreach (string devicePath in GetBatteryDevicePaths())
        {
            RawBatteryData? raw = ReadBattery(devicePath);
            if (raw is not null)
                batteries.Add(BatteryInfo.FromRaw(raw));
        }
        return batteries;
    }

    private static List<string> GetBatteryDevicePaths()
    {
        var paths = new List<string>();
        Guid batteryClass = GuidDevClassBattery;

        IntPtr deviceInfoSet = SetupDiGetClassDevsW(ref batteryClass, IntPtr.Zero, IntPtr.Zero, DIGCF_PRESENT | DIGCF_DEVICEINTERFACE);
        if (deviceInfoSet == InvalidHandle)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not list battery devices.");

        try
        {
            for (int index = 0; ; index++)
            {
                var interfaceData = new SP_DEVICE_INTERFACE_DATA { cbSize = Marshal.SizeOf<SP_DEVICE_INTERFACE_DATA>() };
                if (!SetupDiEnumDeviceInterfaces(deviceInfoSet, IntPtr.Zero, ref batteryClass, index, ref interfaceData))
                {
                    int error = Marshal.GetLastWin32Error();
                    if (error == ERROR_NO_MORE_ITEMS) break;
                    throw new Win32Exception(error, "Could not enumerate battery devices.");
                }

                paths.Add(GetDevicePath(deviceInfoSet, ref interfaceData));
            }
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(deviceInfoSet);
        }

        return paths;
    }

    private static string GetDevicePath(IntPtr deviceInfoSet, ref SP_DEVICE_INTERFACE_DATA interfaceData)
    {
        SetupDiGetDeviceInterfaceDetailW(deviceInfoSet, ref interfaceData, IntPtr.Zero, 0, out int requiredSize, IntPtr.Zero);

        IntPtr buffer = Marshal.AllocHGlobal(requiredSize);
        try
        {
            // cbSize of SP_DEVICE_INTERFACE_DETAIL_DATA_W: 8 on 64-bit, 6 on 32-bit.
            Marshal.WriteInt32(buffer, IntPtr.Size == 8 ? 8 : 6);
            if (!SetupDiGetDeviceInterfaceDetailW(deviceInfoSet, ref interfaceData, buffer, requiredSize, out _, IntPtr.Zero))
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not get battery device path.");

            // The path string starts right after the 4-byte cbSize field.
            return Marshal.PtrToStringUni(buffer + 4) ?? throw new InvalidOperationException("Battery device path was empty.");
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static RawBatteryData? ReadBattery(string devicePath)
    {
        using SafeFileHandle device = CreateFileW(devicePath, GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE,
            IntPtr.Zero, OPEN_EXISTING, FILE_ATTRIBUTE_NORMAL, IntPtr.Zero);
        if (device.IsInvalid)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not open battery device.");

        uint waitTimeout = 0;
        if (!DeviceIoControl(device, IOCTL_BATTERY_QUERY_TAG, ref waitTimeout, sizeof(uint),
                out uint tag, sizeof(uint), out _, IntPtr.Zero) || tag == 0)
            return null;

        var query = new BATTERY_QUERY_INFORMATION { BatteryTag = tag, InformationLevel = BatteryQueryInformationLevel.BatteryInformation };
        if (!DeviceIoControl(device, IOCTL_BATTERY_QUERY_INFORMATION, ref query, Marshal.SizeOf<BATTERY_QUERY_INFORMATION>(),
                out BATTERY_INFORMATION info, Marshal.SizeOf<BATTERY_INFORMATION>(), out _, IntPtr.Zero))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not read battery information.");

        var waitStatus = new BATTERY_WAIT_STATUS { BatteryTag = tag };
        if (!DeviceIoControl(device, IOCTL_BATTERY_QUERY_STATUS, ref waitStatus, Marshal.SizeOf<BATTERY_WAIT_STATUS>(),
                out BATTERY_STATUS status, Marshal.SizeOf<BATTERY_STATUS>(), out _, IntPtr.Zero))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not read battery status.");

        return new RawBatteryData
        {
            DeviceName = QueryString(device, tag, BatteryQueryInformationLevel.BatteryDeviceName),
            Manufacturer = QueryString(device, tag, BatteryQueryInformationLevel.BatteryManufactureName),
            Capabilities = info.Capabilities,
            Chemistry = info.Chemistry,
            DesignedCapacity = info.DesignedCapacity,
            FullChargedCapacity = info.FullChargedCapacity,
            CycleCount = info.CycleCount,
            PowerState = status.PowerState,
            Capacity = status.Capacity,
            Voltage = status.Voltage,
            Rate = status.Rate,
            TemperatureDeciKelvin = QueryTemperature(device, tag),
        };
    }

    private static string? QueryString(SafeFileHandle device, uint tag, BatteryQueryInformationLevel level)
    {
        var query = new BATTERY_QUERY_INFORMATION { BatteryTag = tag, InformationLevel = level };
        byte[] buffer = new byte[512];
        if (!DeviceIoControl(device, IOCTL_BATTERY_QUERY_INFORMATION, ref query, Marshal.SizeOf<BATTERY_QUERY_INFORMATION>(),
                buffer, buffer.Length, out int bytesReturned, IntPtr.Zero))
            return null;

        return Encoding.Unicode.GetString(buffer, 0, bytesReturned);
    }

    private static uint? QueryTemperature(SafeFileHandle device, uint tag)
    {
        var query = new BATTERY_QUERY_INFORMATION { BatteryTag = tag, InformationLevel = BatteryQueryInformationLevel.BatteryTemperature };
        return DeviceIoControl(device, IOCTL_BATTERY_QUERY_INFORMATION, ref query, Marshal.SizeOf<BATTERY_QUERY_INFORMATION>(),
                out uint temperature, sizeof(uint), out _, IntPtr.Zero)
            ? temperature
            : null;
    }
}