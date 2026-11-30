using WindowsBatteryLimiter.Core.Battery;

namespace WindowsBatteryLimiter.Tests;

internal static class TestData
{
    // 0x4E4F494C is "LION" packed little-endian.
    public static RawBatteryData PluggedInNotCharging => new()
    {
        DeviceName = "Blade Battery\0",
        Manufacturer = "Razer",
        Capabilities = 0x80000000,
        Chemistry = 0x4E4F494C,
        DesignedCapacity = 80_000,
        FullChargedCapacity = 76_000,
        CycleCount = 12,
        PowerState = 0x1,
        Capacity = 34_200,
        Voltage = 15_620,
        Rate = 0,
        TemperatureDeciKelvin = 3_032,
    };
}