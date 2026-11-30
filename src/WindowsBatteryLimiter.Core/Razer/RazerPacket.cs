namespace WindowsBatteryLimiter.Core.Razer;

// Layout (90 bytes): status, transaction id, remaining packets (2), protocol type,
// data size, command class, command id, args (80), crc, reserved.
public sealed record RazerPacket
{
    public const int PacketSize = 90;
    public const int ReportSize = PacketSize + 1;
    public const int ArgsSize = 80;
    public const byte LaptopTransactionId = 0x1F;

    public byte TransactionId { get; init; } = LaptopTransactionId;
    public byte CommandClass { get; init; }
    public byte CommandId { get; init; }
    public byte DataSize { get; init; }
    public byte[] Args { get; init; } = new byte[ArgsSize];

    public static RazerPacket Create(byte commandClass, byte commandId, byte dataSize, params byte[] args)
    {
        if (args.Length > ArgsSize)
            throw new ArgumentException($"At most {ArgsSize} argument bytes are allowed.", nameof(args));

        byte[] buffer = new byte[ArgsSize];
        args.CopyTo(buffer, 0);
        return new RazerPacket { CommandClass = commandClass, CommandId = commandId, DataSize = dataSize, Args = buffer };
    }

    // Byte 0 is the HID report id (always 0 for Razer devices).
    public byte[] ToReport()
    {
        byte[] report = new byte[ReportSize];
        Span<byte> packet = report.AsSpan(1);
        packet[0] = (byte)RazerStatus.New;
        packet[1] = TransactionId;
        packet[5] = DataSize;
        packet[6] = CommandClass;
        packet[7] = CommandId;
        Args.AsSpan(0, ArgsSize).CopyTo(packet[8..]);
        packet[88] = CalculateCrc(packet);
        return report;
    }

    public static byte CalculateCrc(ReadOnlySpan<byte> packet)
    {
        if (packet.Length < PacketSize)
            throw new ArgumentException($"Packet must be {PacketSize} bytes.", nameof(packet));

        byte crc = 0;
        for (int i = 2; i < 88; i++)
            crc ^= packet[i];
        return crc;
    }
}