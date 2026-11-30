namespace WindowsBatteryLimiter.Core.Razer;

public sealed record ChargeLimitSetting(bool Enabled, int ThresholdPercent)
{
    // Top bit is on/off, the low 7 bits are the threshold percent.
    public static ChargeLimitSetting FromByte(byte value) => new((value & 0x80) != 0, value & 0x7F);
}