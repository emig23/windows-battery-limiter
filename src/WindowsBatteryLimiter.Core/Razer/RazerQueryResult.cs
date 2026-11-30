namespace WindowsBatteryLimiter.Core.Razer;

public sealed record RazerQueryResult<T>(RazerStatus Status, T? Value)
{
    public bool Succeeded => Status == RazerStatus.Successful && Value is not null;
}