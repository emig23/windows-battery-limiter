using WindowsBatteryLimiter.Core.Razer;

namespace WindowsBatteryLimiter.Tests;

internal static class RazerTestData
{
    public static byte[] Reply(RazerStatus status, byte commandClass, byte commandId, params byte[] args)
    {
        byte[] report = new byte[RazerPacket.ReportSize];
        report[1] = (byte)status;
        report[2] = RazerPacket.LaptopTransactionId;
        report[6] = (byte)args.Length;
        report[7] = commandClass;
        report[8] = commandId;
        args.CopyTo(report, 9);
        return report;
    }
}