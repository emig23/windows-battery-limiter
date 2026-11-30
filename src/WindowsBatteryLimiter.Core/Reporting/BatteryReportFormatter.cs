using System.Globalization;
using System.Text;
using WindowsBatteryLimiter.Core.Battery;

namespace WindowsBatteryLimiter.Core.Reporting;

public static class BatteryReportFormatter
{
    private const string NotAvailable = "n/a";
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    public static string Format(BatteryInfo battery, int number)
    {
        ArgumentNullException.ThrowIfNull(battery);

        string unit = battery.IsRelativeCapacity ? "units" : "mWh";
        string title = battery.Name ?? "Unknown battery";
        if (battery.Manufacturer is not null)
            title += $" ({battery.Manufacturer})";

        var text = new StringBuilder();
        text.AppendLine(Culture, $"Battery {number}: {title}");
        AppendRow(text, "State", DescribeState(battery.State));
        AppendRow(text, "Charge", FormatCharge(battery, unit));
        AppendRow(text, "Charge rate", FormatRate(battery));
        AppendRow(text, "Voltage", battery.VoltageMillivolts is { } mv ? (mv / 1000.0).ToString("0.00", Culture) + " V" : NotAvailable);
        AppendRow(text, "Design capacity", FormatCapacity(battery.DesignedCapacity, unit));
        AppendRow(text, "Full capacity", FormatCapacity(battery.FullChargedCapacity, unit));
        AppendRow(text, "Health", FormatHealth(battery));
        AppendRow(text, "Cycle count", battery.CycleCount.ToString(Culture));
        AppendRow(text, "Temperature", battery.TemperatureCelsius is { } c ? c.ToString("0.0", Culture) + " C" : NotAvailable);
        AppendRow(text, "Chemistry", battery.Chemistry ?? NotAvailable);
        AppendRow(text, "Power flags", battery.PowerState.ToString());
        return text.ToString();
    }

    public static string DescribeState(ChargeState state) => state switch
    {
        ChargeState.Charging => "Charging",
        ChargeState.Discharging => "On battery (discharging)",
        ChargeState.PluggedInNotCharging => "Plugged in, not charging",
        ChargeState.Full => "Plugged in, full",
        _ => "Unknown",
    };

    private static void AppendRow(StringBuilder text, string label, string value) =>
        text.Append("  ").Append(label.PadRight(16)).Append(": ").AppendLine(value);

    private static string FormatCapacity(uint? value, string unit) =>
        value is { } v ? v.ToString("N0", Culture) + " " + unit : NotAvailable;

    private static string FormatCharge(BatteryInfo battery, string unit)
    {
        if (battery.ChargePercent is not { } percent)
            return NotAvailable;

        return string.Create(Culture,
            $"{percent:0.0} %  ({battery.RemainingCapacity:N0} / {battery.FullChargedCapacity:N0} {unit})");
    }

    private static string FormatRate(BatteryInfo battery)
    {
        if (battery.RateMilliwatts is not { } rate)
            return NotAvailable;

        string unit = battery.IsRelativeCapacity ? "units" : "mW";
        return rate > 0
            ? string.Create(Culture, $"+{rate:N0} {unit}")
            : string.Create(Culture, $"{rate:N0} {unit}");
    }

    private static string FormatHealth(BatteryInfo battery) =>
        battery.HealthPercent is { } health && battery.WearPercent is { } wear
            ? string.Create(Culture, $"{health:0.0} %  (wear {wear:0.0} %)")
            : NotAvailable;
}