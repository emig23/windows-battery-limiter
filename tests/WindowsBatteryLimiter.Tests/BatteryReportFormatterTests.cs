using WindowsBatteryLimiter.Core.Battery;
using WindowsBatteryLimiter.Core.Reporting;

namespace WindowsBatteryLimiter.Tests;

public class BatteryReportFormatterTests
{
    [Fact]
    public void Format_ShowsKeyValues()
    {
        string report = BatteryReportFormatter.Format(BatteryInfo.FromRaw(TestData.PluggedInNotCharging), 1);

        Assert.Contains("Battery 1: Blade Battery (Razer)", report);
        Assert.Contains("Plugged in, not charging", report);
        Assert.Contains("45.0 %  (34,200 / 76,000 mWh)", report);
        Assert.Contains("15.62 V", report);
        Assert.Contains("95.0 %  (wear 5.0 %)", report);
        Assert.Contains("30.1 C", report);
        Assert.Contains("LION", report);
    }

    [Fact]
    public void Format_ShowsPlusSignWhenCharging()
    {
        RawBatteryData raw = TestData.PluggedInNotCharging with { PowerState = 0x5, Rate = 45_000 };

        string report = BatteryReportFormatter.Format(BatteryInfo.FromRaw(raw), 1);

        Assert.Contains("+45,000 mW", report);
        Assert.Contains(": Charging", report);
    }

    [Fact]
    public void Format_UsesNotAvailableForMissingValues()
    {
        RawBatteryData raw = TestData.PluggedInNotCharging with
        {
            DeviceName = null,
            Manufacturer = null,
            Voltage = 0xFFFFFFFF,
            TemperatureDeciKelvin = null,
        };

        string report = BatteryReportFormatter.Format(BatteryInfo.FromRaw(raw), 2);

        Assert.Contains("Battery 2: Unknown battery", report);
        Assert.Contains("Voltage         : n/a", report);
        Assert.Contains("Temperature     : n/a", report);
    }

    [Fact]
    public void Format_UsesUnitsForRelativeCapacity()
    {
        RawBatteryData raw = TestData.PluggedInNotCharging with { Capabilities = 0xC0000000 };

        string report = BatteryReportFormatter.Format(BatteryInfo.FromRaw(raw), 1);

        Assert.Contains("units", report);
        Assert.DoesNotContain("mWh", report);
    }

    [Theory]
    [InlineData(ChargeState.Charging, "Charging")]
    [InlineData(ChargeState.Discharging, "On battery (discharging)")]
    [InlineData(ChargeState.PluggedInNotCharging, "Plugged in, not charging")]
    [InlineData(ChargeState.Full, "Plugged in, full")]
    [InlineData(ChargeState.Unknown, "Unknown")]
    public void DescribeState_ReturnsReadableText(ChargeState state, string expected)
    {
        Assert.Equal(expected, BatteryReportFormatter.DescribeState(state));
    }
}