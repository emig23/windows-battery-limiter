namespace WindowsBatteryLimiter.Core.Battery;

[Flags]
public enum BatteryPowerState : uint
{
    None = 0,
    PowerOnline = 0x1,
    Discharging = 0x2,
    Charging = 0x4,
    Critical = 0x8,
}