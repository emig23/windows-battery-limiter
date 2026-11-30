namespace WindowsBatteryLimiter.Core.Razer;

public interface IRazerTransport
{
    RazerResponse Send(RazerPacket request);
}