namespace WindowsBatteryLimiter.Core.Hid;

public sealed record HidDeviceInfo(string Path, ushort VendorId, ushort ProductId, int FeatureReportLength);