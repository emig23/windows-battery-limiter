using WindowsBatteryLimiter.Core.Razer;

namespace WindowsBatteryLimiter.Tests;

public class RazerLaptopTests
{
    private sealed class FakeTransport(byte[] reply) : IRazerTransport
    {
        public RazerPacket? LastRequest { get; private set; }

        public RazerResponse Send(RazerPacket request)
        {
            LastRequest = request;
            return RazerResponse.Parse(reply);
        }
    }

    [Fact]
    public void GetFirmwareVersion_SendsQueryAndReadsVersion()
    {
        var transport = new FakeTransport(RazerTestData.Reply(RazerStatus.Successful, 0x00, 0x81, 0x01, 0x05));

        RazerQueryResult<Version> result = new RazerLaptop(transport).GetFirmwareVersion();

        Assert.True(result.Succeeded);
        Assert.Equal(new Version(1, 5), result.Value);
        Assert.Equal(0x00, transport.LastRequest!.CommandClass);
        Assert.Equal(0x81, transport.LastRequest.CommandId);
        Assert.Equal(0x02, transport.LastRequest.DataSize);
    }

    [Fact]
    public void GetChargeLimit_SendsGetCommand()
    {
        var transport = new FakeTransport(RazerTestData.Reply(RazerStatus.Successful, 0x07, 0x92, 0xD0));

        new RazerLaptop(transport).GetChargeLimit();

        Assert.Equal(0x07, transport.LastRequest!.CommandClass);
        Assert.Equal(0x92, transport.LastRequest.CommandId);
        Assert.Equal(0x01, transport.LastRequest.DataSize);
    }

    [Fact]
    public void GetChargeLimit_DecodesSupportedReply()
    {
        var transport = new FakeTransport(RazerTestData.Reply(RazerStatus.Successful, 0x07, 0x92, 0xB2));

        RazerQueryResult<ChargeLimitSetting> result = new RazerLaptop(transport).GetChargeLimit();

        Assert.True(result.Succeeded);
        Assert.Equal(new ChargeLimitSetting(true, 50), result.Value);
    }

    [Fact]
    public void GetChargeLimit_ReportsNotSupported()
    {
        var transport = new FakeTransport(RazerTestData.Reply(RazerStatus.NotSupported, 0x07, 0x92));

        RazerQueryResult<ChargeLimitSetting> result = new RazerLaptop(transport).GetChargeLimit();

        Assert.False(result.Succeeded);
        Assert.Equal(RazerStatus.NotSupported, result.Status);
        Assert.Null(result.Value);
    }

    [Fact]
    public void QueryRaw_SendsGetCommand()
    {
        var transport = new FakeTransport(RazerTestData.Reply(RazerStatus.NotSupported, 0x07, 0xFE));

        RazerResponse response = new RazerLaptop(transport).QueryRaw(0x07, 0xFE, 0x01);

        Assert.Equal(RazerStatus.NotSupported, response.Status);
        Assert.Equal(0xFE, transport.LastRequest!.CommandId);
    }

    [Theory]
    [InlineData(0x12)]
    [InlineData(0x0F)]
    [InlineData(0x7F)]
    public void QueryRaw_RejectsSetCommands(byte commandId)
    {
        var transport = new FakeTransport(RazerTestData.Reply(RazerStatus.Successful, 0x07, commandId));

        Assert.Throws<ArgumentException>(() => new RazerLaptop(transport).QueryRaw(0x07, commandId, 0x01));
        Assert.Null(transport.LastRequest);
    }

    [Fact]
    public void Query_ThrowsWhenReplyIsForAnotherCommand()
    {
        var transport = new FakeTransport(RazerTestData.Reply(RazerStatus.Successful, 0x00, 0x81));

        Assert.Throws<InvalidDataException>(() => new RazerLaptop(transport).GetChargeLimit());
    }
}