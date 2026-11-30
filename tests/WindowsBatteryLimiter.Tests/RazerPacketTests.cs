using WindowsBatteryLimiter.Core.Razer;

namespace WindowsBatteryLimiter.Tests;

public class RazerPacketTests
{
    [Fact]
    public void ToReport_PlacesFieldsAtProtocolOffsets()
    {
        byte[] report = RazerPacket.Create(0x07, 0x92, 0x01).ToReport();

        Assert.Equal(91, report.Length);
        Assert.Equal(0x00, report[0]);
        Assert.Equal(0x00, report[1]);
        Assert.Equal(0x1F, report[2]);
        Assert.Equal(0x01, report[6]);
        Assert.Equal(0x07, report[7]);
        Assert.Equal(0x92, report[8]);
        Assert.Equal(0x00, report[90]);
    }

    [Fact]
    public void ToReport_CopiesArgs()
    {
        byte[] report = RazerPacket.Create(0x00, 0x81, 0x02, 0xAA, 0xBB).ToReport();

        Assert.Equal(0xAA, report[9]);
        Assert.Equal(0xBB, report[10]);
    }

    [Fact]
    public void Crc_IsXorOfBytes2To87()
    {
        // 0x01 ^ 0x07 ^ 0x92 = 0x94. The transaction id at byte 1 is not included.
        byte[] report = RazerPacket.Create(0x07, 0x92, 0x01).ToReport();

        Assert.Equal(0x94, report[89]);
    }

    [Fact]
    public void Crc_IncludesArgs()
    {
        byte[] report = RazerPacket.Create(0x00, 0x81, 0x02, 0x0F).ToReport();

        Assert.Equal((byte)(0x02 ^ 0x81 ^ 0x0F), report[89]);
    }

    [Fact]
    public void Create_RejectsTooManyArgs()
    {
        Assert.Throws<ArgumentException>(() => RazerPacket.Create(0x00, 0x00, 0x00, new byte[81]));
    }
}