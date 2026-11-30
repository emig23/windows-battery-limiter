namespace WindowsBatteryLimiter.Core.Razer;

public sealed class RazerLaptop(IRazerTransport transport)
{
    private const byte StandardClass = 0x00;
    private const byte GetFirmwareVersionId = 0x81;
    private const byte BatteryClass = 0x07;
    private const byte GetChargeLimitId = 0x92;

    public RazerQueryResult<Version> GetFirmwareVersion()
    {
        RazerResponse response = Send(RazerPacket.Create(StandardClass, GetFirmwareVersionId, 0x02));
        return response.Status == RazerStatus.Successful
            ? new(response.Status, new Version(response.Args[0], response.Args[1]))
            : new(response.Status, null);
    }

    public RazerQueryResult<ChargeLimitSetting> GetChargeLimit()
    {
        RazerResponse response = Send(RazerPacket.Create(BatteryClass, GetChargeLimitId, 0x01));
        return response.Status == RazerStatus.Successful
            ? new(response.Status, ChargeLimitSetting.FromByte(response.Args[0]))
            : new(response.Status, null);
    }

    // Razer get commands have the top bit of the command id set; set commands don't.
    public RazerResponse QueryRaw(byte commandClass, byte commandId, byte dataSize)
    {
        if ((commandId & 0x80) == 0)
            throw new ArgumentException("Only get commands (command id 0x80 or higher) are allowed.", nameof(commandId));
        return Send(RazerPacket.Create(commandClass, commandId, dataSize));
    }

    private RazerResponse Send(RazerPacket request)
    {
        RazerResponse response = transport.Send(request);
        if (!response.Matches(request))
            throw new InvalidDataException(
                $"Reply was for command {response.CommandClass:X2}{response.CommandId:X2}, expected {request.CommandClass:X2}{request.CommandId:X2}.");
        return response;
    }
}