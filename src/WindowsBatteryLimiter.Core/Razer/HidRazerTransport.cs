using System.Runtime.Versioning;
using WindowsBatteryLimiter.Core.Hid;

namespace WindowsBatteryLimiter.Core.Razer;

[SupportedOSPlatform("windows")]
public sealed class HidRazerTransport(HidDevice device) : IRazerTransport, IDisposable
{
    private const int MaxReadAttempts = 5;
    private static readonly TimeSpan ReplyDelay = TimeSpan.FromMilliseconds(5);

    public RazerResponse Send(RazerPacket request)
    {
        device.SetFeature(request.ToReport());

        RazerResponse response;
        int attempt = 0;
        do
        {
            Thread.Sleep(ReplyDelay);
            byte[] report = new byte[RazerPacket.ReportSize];
            device.GetFeature(report);
            response = RazerResponse.Parse(report);
            attempt++;
        }
        while (response.Status == RazerStatus.Busy && attempt < MaxReadAttempts);

        return response;
    }

    public void Dispose() => device.Dispose();
}