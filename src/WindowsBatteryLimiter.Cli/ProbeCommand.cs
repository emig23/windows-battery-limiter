using System.ComponentModel;
using System.Runtime.Versioning;
using WindowsBatteryLimiter.Core.Hid;
using WindowsBatteryLimiter.Core.Razer;

namespace WindowsBatteryLimiter.Cli;

[SupportedOSPlatform("windows")]
internal static class ProbeCommand
{
    public static int Run(bool detailed)
    {
        Console.WriteLine("Razer probe (read-only, changes nothing)");
        Console.WriteLine();
        string? sku = RazerDeviceFinder.GetSystemSku();
        PrintRow("System model", sku ?? "n/a");

        IReadOnlyList<HidDeviceInfo> interfaces = RazerDeviceFinder.FindControlInterfaces();
        if (interfaces.Count == 0)
        {
            PrintRow("Control device", "not found");
            Console.WriteLine();
            Console.WriteLine("Result: no Razer control device found. Path B (software monitor).");
            return 2;
        }

        string allPids = string.Join(", ", interfaces.Select(d => $"0x{d.ProductId:X4}").Distinct());
        PrintRow("Razer PIDs", allPids);

        List<HidDeviceInfo> laptopInterfaces = interfaces
            .Where(d => RazerDeviceFinder.KnownLaptopProductIds.Contains(d.ProductId))
            .ToList();

        // Razer laptop model numbers start with RZ09-, so unlisted PIDs are still worth trying.
        if (laptopInterfaces.Count == 0 && sku?.StartsWith("RZ09-", StringComparison.OrdinalIgnoreCase) == true)
            laptopInterfaces = interfaces.ToList();

        if (laptopInterfaces.Count == 0)
        {
            PrintRow("Control device", "Razer device(s) found, but this is not a known Razer laptop");
            Console.WriteLine();
            Console.WriteLine("Result: unknown model. Share the PIDs above so support can be added.");
            return 2;
        }

        string? lastError = null;
        foreach (HidDeviceInfo info in laptopInterfaces)
        {
            try
            {
                using var transport = new HidRazerTransport(HidDevice.Open(info.Path));
                var laptop = new RazerLaptop(transport);

                RazerQueryResult<Version> firmware = laptop.GetFirmwareVersion();
                if (!firmware.Succeeded)
                {
                    lastError = $"firmware query returned status {firmware.Status}";
                    continue;
                }

                string listed = RazerDeviceFinder.KnownLaptopProductIds.Contains(info.ProductId) ? "known laptop" : "not in known list";
                PrintRow("Control device", $"found (VID 0x{info.VendorId:X4}, PID 0x{info.ProductId:X4}, {listed})");
                PrintRow("Firmware", $"v{firmware.Value}");
                return detailed ? ReportDetailed(laptop) : ReportChargeLimit(laptop.GetChargeLimit());
            }
            catch (Exception ex) when (ex is Win32Exception or InvalidDataException)
            {
                lastError = ex.Message;
            }
        }

        PrintRow("Control device", "found, but it did not answer");
        Console.WriteLine();
        Console.WriteLine($"Error: {lastError}");
        Console.WriteLine("Close Razer Synapse completely (including the tray icon) and try again.");
        return 1;
    }

    private static int ReportChargeLimit(RazerQueryResult<ChargeLimitSetting> result)
    {
        if (result.Succeeded && result.Value is { ThresholdPercent: > 0 and <= 100 } limit)
        {
            PrintRow("Charge limit", limit.Enabled ? $"supported, ON at {limit.ThresholdPercent} %" : $"supported, OFF (stored value {limit.ThresholdPercent} %)");
            Console.WriteLine();
            Console.WriteLine("Result: Path A. This laptop supports a hardware charge limit.");
            return 0;
        }

        if (result.Status == RazerStatus.NotSupported)
        {
            PrintRow("Charge limit", "not supported");
            Console.WriteLine();
            Console.WriteLine("Result: Path B. No hardware charge limit; use the software monitor.");
            return 0;
        }

        PrintRow("Charge limit", $"unclear answer (status {result.Status}, value {result.Value?.ThresholdPercent.ToString() ?? "none"})");
        Console.WriteLine();
        Console.WriteLine("Result: unclear. Paste this output so we can decide.");
        return 1;
    }

    private static int ReportDetailed(RazerLaptop laptop)
    {
        Console.WriteLine();
        Console.WriteLine("Detailed checks (raw replies, first 8 argument bytes)");
        RazerResponse? limit = PrintRaw(laptop, "Charge limit", 0x07, 0x92);
        PrintRaw(laptop, "Max fan mode", 0x07, 0x8F);
        RazerResponse? madeUp = PrintRaw(laptop, "Made-up command", 0x07, 0xFE);
        Console.WriteLine();

        if (limit is null || madeUp is null)
        {
            Console.WriteLine("Result: unclear. A reply was interrupted; stop the Razer services and run again.");
            return 1;
        }

        switch (ChargeLimitSupportCheck.Evaluate(limit.Status, limit.Args[0], madeUp.Status))
        {
            case ChargeLimitSupport.Supported:
                Console.WriteLine("Result: Path A. The chip reports a stored charge limit.");
                return 0;
            case ChargeLimitSupport.LikelySupported:
                Console.WriteLine("Result: likely Path A. The chip rejects unknown commands but accepted the charge-limit query.");
                Console.WriteLine("A value of 0 most likely means a limit was never set. Phase 2 confirms with a write test.");
                return 0;
            case ChargeLimitSupport.NotSupported:
                Console.WriteLine("Result: Path B. No hardware charge limit; use the software monitor.");
                return 0;
            default:
                Console.WriteLine("Result: still unclear. The chip says 'success' even to a made-up command,");
                Console.WriteLine("so only a write test (Phase 2) can tell.");
                return 1;
        }
    }

    private static RazerResponse? PrintRaw(RazerLaptop laptop, string label, byte commandClass, byte commandId)
    {
        string command = $"{commandClass:X2} {commandId:X2}";
        try
        {
            RazerResponse response = laptop.QueryRaw(commandClass, commandId, 0x01);
            string args = string.Join(" ", response.Args.Take(8).Select(b => b.ToString("X2")));
            PrintRow(label, $"{command} -> status {response.Status}, args {args}");
            return response;
        }
        catch (InvalidDataException)
        {
            PrintRow(label, $"{command} -> interrupted by another program");
            return null;
        }
    }

    private static void PrintRow(string label, string value) =>
        Console.WriteLine($"  {label,-15}: {value}");
}