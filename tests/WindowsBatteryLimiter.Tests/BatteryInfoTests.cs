using WindowsBatteryLimiter.Core.Battery;

namespace WindowsBatteryLimiter.Tests;

public class BatteryInfoTests
{
    [Fact]
    public void FromRaw_MapsKnownValues()
    {
        BatteryInfo battery = BatteryInfo.FromRaw(TestData.PluggedInNotCharging);

        Assert.Equal("Blade Battery", battery.Name);
        Assert.Equal("Razer", battery.Manufacturer);
        Assert.Equal("LION", battery.Chemistry);
        Assert.False(battery.IsRelativeCapacity);
        Assert.Equal(80_000u, battery.DesignedCapacity);
        Assert.Equal(76_000u, battery.FullChargedCapacity);
        Assert.Equal(34_200u, battery.RemainingCapacity);
        Assert.Equal(15_620u, battery.VoltageMillivolts);
        Assert.Equal(0, battery.RateMilliwatts);
        Assert.Equal(12u, battery.CycleCount);
        Assert.Equal(30.05, battery.TemperatureCelsius);
    }

    [Fact]
    public void FromRaw_UnknownSentinelsBecomeNull()
    {
        RawBatteryData raw = TestData.PluggedInNotCharging with
        {
            DeviceName = "  ",
            Manufacturer = null,
            Chemistry = 0,
            DesignedCapacity = 0xFFFFFFFF,
            FullChargedCapacity = 0,
            Capacity = 0xFFFFFFFF,
            Voltage = 0xFFFFFFFF,
            Rate = unchecked((int)0x80000000),
            TemperatureDeciKelvin = null,
        };

        BatteryInfo battery = BatteryInfo.FromRaw(raw);

        Assert.Null(battery.Name);
        Assert.Null(battery.Manufacturer);
        Assert.Null(battery.Chemistry);
        Assert.Null(battery.DesignedCapacity);
        Assert.Null(battery.FullChargedCapacity);
        Assert.Null(battery.RemainingCapacity);
        Assert.Null(battery.VoltageMillivolts);
        Assert.Null(battery.RateMilliwatts);
        Assert.Null(battery.TemperatureCelsius);
        Assert.Null(battery.ChargePercent);
        Assert.Null(battery.HealthPercent);
        Assert.Null(battery.WearPercent);
    }

    [Fact]
    public void ChargePercent_IsRemainingOverFullCapacity()
    {
        BatteryInfo battery = BatteryInfo.FromRaw(TestData.PluggedInNotCharging);

        Assert.Equal(45.0, battery.ChargePercent!.Value, precision: 6);
    }

    [Fact]
    public void ChargePercent_IsCappedAt100()
    {
        BatteryInfo battery = BatteryInfo.FromRaw(TestData.PluggedInNotCharging with { Capacity = 80_000 });

        Assert.Equal(100.0, battery.ChargePercent);
    }

    [Fact]
    public void HealthAndWear_AreBasedOnDesignCapacity()
    {
        BatteryInfo battery = BatteryInfo.FromRaw(TestData.PluggedInNotCharging);

        Assert.Equal(95.0, battery.HealthPercent!.Value, precision: 6);
        Assert.Equal(5.0, battery.WearPercent!.Value, precision: 6);
    }

    [Fact]
    public void Wear_IsNeverNegative()
    {
        BatteryInfo battery = BatteryInfo.FromRaw(TestData.PluggedInNotCharging with { FullChargedCapacity = 82_000 });

        Assert.True(battery.HealthPercent > 100.0);
        Assert.Equal(0.0, battery.WearPercent);
    }

    [Fact]
    public void RelativeCapacity_HasNoHealthValue()
    {
        BatteryInfo battery = BatteryInfo.FromRaw(TestData.PluggedInNotCharging with { Capabilities = 0xC0000000 });

        Assert.True(battery.IsRelativeCapacity);
        Assert.Null(battery.HealthPercent);
    }

    [Theory]
    [InlineData(0x1u, 34_200u, ChargeState.PluggedInNotCharging)]
    [InlineData(0x1u, 76_000u, ChargeState.Full)]
    [InlineData(0x5u, 34_200u, ChargeState.Charging)]
    [InlineData(0x2u, 34_200u, ChargeState.Discharging)]
    [InlineData(0x0u, 34_200u, ChargeState.Unknown)]
    [InlineData(0xAu, 34_200u, ChargeState.Discharging)]
    public void State_IsResolvedFromPowerFlags(uint powerState, uint capacity, ChargeState expected)
    {
        BatteryInfo battery = BatteryInfo.FromRaw(TestData.PluggedInNotCharging with { PowerState = powerState, Capacity = capacity });

        Assert.Equal(expected, battery.State);
    }
}