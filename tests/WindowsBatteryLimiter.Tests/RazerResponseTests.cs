using WindowsBatteryLimiter.Core.Razer;

namespace WindowsBatteryLimiter.Tests;

public class RazerResponseTests
{
    [Fact]
    public void Parse_ReadsHeaderAndArgs()
    {
        byte[] report = RazerTestData.Reply(RazerStatus.Successful, 0x07, 0x92, 0xD0);

        RazerResponse response = RazerResponse.Parse(report);

        Assert.Equal(RazerStatus.Successful, response.Status);
        Assert.Equal(0x07, response.CommandClass);
        Assert.Equal(0x92, response.CommandId);
        Assert.Equal(0xD0, response.Args[0]);
        Assert.Equal(80, response.Args.Length);
    }

    [Fact]
    public void Parse_RejectsWrongLength()
    {
        Assert.Throws<ArgumentException>(() => RazerResponse.Parse(new byte[90]));
    }

    [Fact]
    public void Matches_ComparesCommandClassAndId()
    {
        RazerResponse response = RazerResponse.Parse(RazerTestData.Reply(RazerStatus.Successful, 0x07, 0x92));

        Assert.True(response.Matches(RazerPacket.Create(0x07, 0x92, 0x01)));
        Assert.False(response.Matches(RazerPacket.Create(0x00, 0x81, 0x02)));
    }

    [Theory]
    [InlineData(0xD0, true, 80)]
    [InlineData(0x50, false, 80)]
    [InlineData(0xB2, true, 50)]
    [InlineData(0x00, false, 0)]
    public void ChargeLimitSetting_DecodesByte(byte value, bool enabled, int threshold)
    {
        ChargeLimitSetting setting = ChargeLimitSetting.FromByte(value);

        Assert.Equal(enabled, setting.Enabled);
        Assert.Equal(threshold, setting.ThresholdPercent);
    }
}