using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;
using static WindowsBatteryLimiter.Core.Hid.HidNativeMethods;

namespace WindowsBatteryLimiter.Core.Hid;

[SupportedOSPlatform("windows")]
public sealed class HidDevice : IDisposable
{
    private static readonly IntPtr InvalidHandle = new(-1);
    private readonly SafeFileHandle _handle;

    private HidDevice(SafeFileHandle handle) => _handle = handle;

    public static IReadOnlyList<HidDeviceInfo> Enumerate()
    {
        var devices = new List<HidDeviceInfo>();
        foreach (string path in GetHidDevicePaths())
        {
            using SafeFileHandle handle = OpenHandle(path, 0);
            if (handle.IsInvalid)
                continue;

            var attributes = new HIDD_ATTRIBUTES { Size = Marshal.SizeOf<HIDD_ATTRIBUTES>() };
            if (!HidD_GetAttributes(handle, ref attributes))
                continue;

            devices.Add(new HidDeviceInfo(path, attributes.VendorID, attributes.ProductID, GetFeatureReportLength(handle)));
        }
        return devices;
    }

    public static HidDevice Open(string path)
    {
        SafeFileHandle handle = OpenHandle(path, GENERIC_READ | GENERIC_WRITE);
        if (handle.IsInvalid)
        {
            handle.Dispose();
            // Windows keeps keyboards open exclusively; feature reports still work with no access rights.
            handle = OpenHandle(path, 0);
        }

        if (handle.IsInvalid)
        {
            int error = Marshal.GetLastWin32Error();
            handle.Dispose();
            throw new Win32Exception(error, "Could not open HID device.");
        }

        return new HidDevice(handle);
    }

    public void SetFeature(byte[] report)
    {
        if (!HidD_SetFeature(_handle, report, report.Length))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not send feature report.");
    }

    public void GetFeature(byte[] report)
    {
        if (!HidD_GetFeature(_handle, report, report.Length))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not read feature report.");
    }

    public void Dispose() => _handle.Dispose();

    private static SafeFileHandle OpenHandle(string path, uint access) =>
        CreateFileW(path, access, FILE_SHARE_READ | FILE_SHARE_WRITE, IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);

    private static int GetFeatureReportLength(SafeFileHandle handle)
    {
        if (!HidD_GetPreparsedData(handle, out IntPtr preparsed))
            return 0;

        try
        {
            var caps = new HIDP_CAPS { Reserved = new ushort[17] };
            return HidP_GetCaps(preparsed, ref caps) == HIDP_STATUS_SUCCESS ? caps.FeatureReportByteLength : 0;
        }
        finally
        {
            HidD_FreePreparsedData(preparsed);
        }
    }

    private static List<string> GetHidDevicePaths()
    {
        var paths = new List<string>();
        HidD_GetHidGuid(out Guid hidClass);

        IntPtr deviceInfoSet = SetupDiGetClassDevsW(ref hidClass, IntPtr.Zero, IntPtr.Zero, DIGCF_PRESENT | DIGCF_DEVICEINTERFACE);
        if (deviceInfoSet == InvalidHandle)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not list HID devices.");

        try
        {
            for (int index = 0; ; index++)
            {
                var interfaceData = new SP_DEVICE_INTERFACE_DATA { cbSize = Marshal.SizeOf<SP_DEVICE_INTERFACE_DATA>() };
                if (!SetupDiEnumDeviceInterfaces(deviceInfoSet, IntPtr.Zero, ref hidClass, index, ref interfaceData))
                {
                    int error = Marshal.GetLastWin32Error();
                    if (error == ERROR_NO_MORE_ITEMS) break;
                    throw new Win32Exception(error, "Could not enumerate HID devices.");
                }

                string? path = GetDevicePath(deviceInfoSet, ref interfaceData);
                if (path is not null)
                    paths.Add(path);
            }
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(deviceInfoSet);
        }

        return paths;
    }

    private static string? GetDevicePath(IntPtr deviceInfoSet, ref SP_DEVICE_INTERFACE_DATA interfaceData)
    {
        SetupDiGetDeviceInterfaceDetailW(deviceInfoSet, ref interfaceData, IntPtr.Zero, 0, out int requiredSize, IntPtr.Zero);
        if (requiredSize <= 0)
            return null;

        IntPtr buffer = Marshal.AllocHGlobal(requiredSize);
        try
        {
            // cbSize of SP_DEVICE_INTERFACE_DETAIL_DATA_W: 8 on 64-bit, 6 on 32-bit.
            Marshal.WriteInt32(buffer, IntPtr.Size == 8 ? 8 : 6);
            return SetupDiGetDeviceInterfaceDetailW(deviceInfoSet, ref interfaceData, buffer, requiredSize, out _, IntPtr.Zero)
                ? Marshal.PtrToStringUni(buffer + 4)
                : null;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }
}