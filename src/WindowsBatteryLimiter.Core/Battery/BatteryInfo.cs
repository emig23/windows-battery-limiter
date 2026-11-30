using System.Buffers.Binary;
using System.Text;

namespace WindowsBatteryLimiter.Core.Battery;

public sealed record BatteryInfo
{
    internal const uint UnknownCapacity = 0xFFFFFFFF;
    internal const uint UnknownVoltage = 0xFFFFFFFF;
    internal const int UnknownRate = unchecked((int)0x80000000);
    internal const uint CapacityRelativeFlag = 0x40000000;

    public string? Name { get; init; }
    public string? Manufacturer { get; init; }
    public string? Chemistry { get; init; }
    public bool IsRelativeCapacity { get; init; }
    public BatteryPowerState PowerState { get; init; }
    public uint? DesignedCapacity { get; init; }
    public uint? FullChargedCapacity { get; init; }
    public uint? RemainingCapacity { get; init; }
    public uint? VoltageMillivolts { get; init; }
    public int? RateMilliwatts { get; init; }
    public uint CycleCount { get; init; }
    public double? TemperatureCelsius { get; init; }

    public double? ChargePercent =>
        RemainingCapacity is { } remaining && FullChargedCapacity is { } full && full > 0
            ? Math.Min(100.0, remaining * 100.0 / full)
            : null;

    public double? HealthPercent =>
        !IsRelativeCapacity && FullChargedCapacity is { } full && DesignedCapacity is { } design && design > 0
            ? full * 100.0 / design
            : null;

    public double? WearPercent => HealthPercent is { } health ? Math.Max(0.0, 100.0 - health) : null;

    public ChargeState State => ResolveState(PowerState, ChargePercent);

    public static BatteryInfo FromRaw(RawBatteryData raw)
    {
        ArgumentNullException.ThrowIfNull(raw);

        return new BatteryInfo
        {
            Name = CleanText(raw.DeviceName),
            Manufacturer = CleanText(raw.Manufacturer),
            Chemistry = DecodeChemistry(raw.Chemistry),
            IsRelativeCapacity = (raw.Capabilities & CapacityRelativeFlag) != 0,
            PowerState = (BatteryPowerState)raw.PowerState,
            DesignedCapacity = KnownCapacity(raw.DesignedCapacity),
            FullChargedCapacity = KnownCapacity(raw.FullChargedCapacity),
            RemainingCapacity = KnownCapacity(raw.Capacity),
            VoltageMillivolts = raw.Voltage is UnknownVoltage or 0 ? null : raw.Voltage,
            RateMilliwatts = raw.Rate == UnknownRate ? null : raw.Rate,
            CycleCount = raw.CycleCount,
            TemperatureCelsius = raw.TemperatureDeciKelvin is { } t and > 0 ? Math.Round(t / 10.0 - 273.15, 2) : null,
        };
    }

    internal static ChargeState ResolveState(BatteryPowerState flags, double? chargePercent)
    {
        if (flags.HasFlag(BatteryPowerState.Charging)) return ChargeState.Charging;
        if (flags.HasFlag(BatteryPowerState.Discharging)) return ChargeState.Discharging;
        if (flags.HasFlag(BatteryPowerState.PowerOnline))
            return chargePercent >= 99.0 ? ChargeState.Full : ChargeState.PluggedInNotCharging;
        return ChargeState.Unknown;
    }

    private static uint? KnownCapacity(uint value) => value is UnknownCapacity or 0 ? null : value;

    private static string? CleanText(string? value)
    {
        string? trimmed = value?.Trim('\0', ' ');
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    // Chemistry is 4 ASCII characters packed into a number, e.g. "LION".
    private static string? DecodeChemistry(uint value)
    {
        Span<byte> bytes = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, value);
        return CleanText(Encoding.ASCII.GetString(bytes));
    }
}