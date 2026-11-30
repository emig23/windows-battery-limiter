namespace WindowsBatteryLimiter.Core.Battery;

public interface IBatteryReader
{
    IReadOnlyList<BatteryInfo> ReadAll();
}