using System.Globalization;
using WindowsBatteryLimiter.Core.Battery;
using WindowsBatteryLimiter.Core.Battery.Windows;
using WindowsBatteryLimiter.Core.Reporting;

const int DefaultWatchSeconds = 5;

string command = args.Length > 0 ? args[0].ToLowerInvariant() : "diag";

if (command is "help" or "-h" or "--help")
{
    PrintHelp();
    return 0;
}

if (command == "probe")
{
    if (!OperatingSystem.IsWindows())
    {
        Console.Error.WriteLine("This tool only works on Windows.");
        return 1;
    }
    bool detailed = args.Length > 1 && args[1] == "--detailed";
    if (args.Length > 2 || (args.Length == 2 && !detailed))
    {
        Console.Error.WriteLine("Usage: battery-limiter probe [--detailed]");
        return 1;
    }
    return WindowsBatteryLimiter.Cli.ProbeCommand.Run(detailed);
}

if (command != "diag")
{
    Console.Error.WriteLine($"Unknown command: {args[0]}");
    PrintHelp();
    return 1;
}

int? watchSeconds = null;
if (args.Length > 1)
{
    if (args[1] != "--watch")
    {
        Console.Error.WriteLine($"Unknown option: {args[1]}");
        return 1;
    }

    watchSeconds = DefaultWatchSeconds;
    if (args.Length > 2)
    {
        if (!int.TryParse(args[2], NumberStyles.None, CultureInfo.InvariantCulture, out int seconds) || seconds is < 1 or > 3600)
        {
            Console.Error.WriteLine("Watch interval must be a whole number of seconds between 1 and 3600.");
            return 1;
        }
        watchSeconds = seconds;
    }
}

if (!OperatingSystem.IsWindows())
{
    Console.Error.WriteLine("This tool only works on Windows.");
    return 1;
}

IBatteryReader reader = new NativeBatteryReader();

if (watchSeconds is null)
    return PrintReport(reader);

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cancellation.Cancel();
};

while (!cancellation.IsCancellationRequested)
{
    if (!Console.IsOutputRedirected)
        Console.Clear();

    PrintReport(reader);
    Console.WriteLine($"Refreshing every {watchSeconds} s. Press Ctrl+C to stop.");

    try
    {
        await Task.Delay(TimeSpan.FromSeconds(watchSeconds.Value), cancellation.Token);
    }
    catch (OperationCanceledException)
    {
        break;
    }
}

return 0;

static int PrintReport(IBatteryReader reader)
{
    IReadOnlyList<BatteryInfo> batteries;
    try
    {
        batteries = reader.ReadAll();
    }
    catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
    {
        Console.Error.WriteLine($"Could not read the battery: {ex.Message}");
        return 1;
    }

    Console.WriteLine($"Battery report - {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
    Console.WriteLine();

    if (batteries.Count == 0)
    {
        Console.WriteLine("No battery found.");
        return 2;
    }

    for (int i = 0; i < batteries.Count; i++)
        Console.WriteLine(BatteryReportFormatter.Format(batteries[i], i + 1));

    return 0;
}

static void PrintHelp()
{
    Console.WriteLine("""
        Usage:
          battery-limiter diag                    Show a one-time battery report
          battery-limiter diag --watch [seconds]  Refresh the report (default 5 s)
          battery-limiter probe [--detailed]      Check if a Razer laptop supports a charge limit
          battery-limiter help                    Show this help
        """);
}