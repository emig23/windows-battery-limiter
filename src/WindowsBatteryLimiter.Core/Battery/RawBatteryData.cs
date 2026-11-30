namespace WindowsBatteryLimiter.Core.Battery;

public sealed record RawBatteryData
{
    public string? DeviceName { get; init; }
    public string? Manufacturer { get; init; }
    public uint Capabilities { get; init; }
    public uint Chemistry { get; init; }
    public uint DesignedCapacity { get; init; }
    public uint FullChargedCapacity { get; init; }
    public uint CycleCount { get; init; }
    public uint PowerState { get; init; }
    public uint Capacity { get; init; }
    public uint Voltage { get; init; }
    public int Rate { get; init; }
    public uint? TemperatureDeciKelvin { get; init; }
}