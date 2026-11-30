using WindowsBatteryLimiter.Core.Razer;

namespace WindowsBatteryLimiter.Tests;

public class ChargeLimitSupportTests
{
    [Theory]
    [InlineData(RazerStatus.Successful, 0x50, RazerStatus.Successful, ChargeLimitSupport.Supported)]
    [InlineData(RazerStatus.Successful, 0xD0, RazerStatus.NotSupported, ChargeLimitSupport.Supported)]
    [InlineData(RazerStatus.Successful, 0x00, RazerStatus.NotSupported, ChargeLimitSupport.LikelySupported)]
    [InlineData(RazerStatus.Successful, 0x00, RazerStatus.Failure, ChargeLimitSupport.LikelySupported)]
    [InlineData(RazerStatus.Successful, 0x00, RazerStatus.Successful, ChargeLimitSupport.Unknown)]
    [InlineData(RazerStatus.NotSupported, 0x00, RazerStatus.NotSupported, ChargeLimitSupport.NotSupported)]
    [InlineData(RazerStatus.Failure, 0x00, RazerStatus.NotSupported, ChargeLimitSupport.Unknown)]
    [InlineData(RazerStatus.Successful, 0x7F, RazerStatus.NotSupported, ChargeLimitSupport.LikelySupported)]
    public void Evaluate_UsesMadeUpCommandAsControl(RazerStatus limitStatus, byte limitValue, RazerStatus madeUpStatus, ChargeLimitSupport expected)
    {
        Assert.Equal(expected, ChargeLimitSupportCheck.Evaluate(limitStatus, limitValue, madeUpStatus));
    }
}