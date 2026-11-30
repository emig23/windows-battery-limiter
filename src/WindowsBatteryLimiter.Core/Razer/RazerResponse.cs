namespace WindowsBatteryLimiter.Core.Razer;

public sealed record RazerResponse(
    RazerStatus Status, byte TransactionId, byte CommandClass, byte CommandId, byte DataSize, byte[] Args)
{
    public static RazerResponse Parse(ReadOnlySpan<byte> report)
    {
        if (report.Length != RazerPacket.ReportSize)
            throw new ArgumentException($"Report must be {RazerPacket.ReportSize} bytes.", nameof(report));

        ReadOnlySpan<byte> packet = report[1..];
        return new RazerResponse(
            (RazerStatus)packet[0], packet[1], packet[6], packet[7], packet[5],
            packet.Slice(8, RazerPacket.ArgsSize).ToArray());
    }

    public bool Matches(RazerPacket request) =>
        CommandClass == request.CommandClass && CommandId == request.CommandId;
}