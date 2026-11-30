namespace WindowsBatteryLimiter.Core.Razer;

public enum ChargeLimitSupport
{
    Unknown,
    Supported,
    LikelySupported,
    NotSupported,
}

public static class ChargeLimitSupportCheck
{
    public static ChargeLimitSupport Evaluate(RazerStatus chargeLimitStatus, byte chargeLimitValue, RazerStatus madeUpCommandStatus)
    {
        if (chargeLimitStatus == RazerStatus.NotSupported)
            return ChargeLimitSupport.NotSupported;
        if (chargeLimitStatus != RazerStatus.Successful)
            return ChargeLimitSupport.Unknown;
        if (ChargeLimitSetting.FromByte(chargeLimitValue).ThresholdPercent is > 0 and <= 100)
            return ChargeLimitSupport.Supported;

        // If the chip also "succeeds" on a command that can't exist, its success means nothing.
        return madeUpCommandStatus == RazerStatus.Successful
            ? ChargeLimitSupport.Unknown
            : ChargeLimitSupport.LikelySupported;
    }
}