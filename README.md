# windows-battery-limiter

> **Project status: stopped.** The diagnostics and the Razer probe work. The charge limiter itself was never built, because the laptop it was made for turned out to have no hardware support for it. Anyone is welcome to pick it up from here (see [Continuing this project](#continuing-this-project)).

## The goal

I have a Razer Blade 15 Advanced (Early 2021, model RZ09-0367). Its first battery swelled and after replacing it I wanted to protect the new one.

Newer Razer laptops have a feature in Razer Synapse called Battery Health Optimizer, which stops charging at a set level (for example 70 or 80 percent) while the laptop stays plugged in. My model does not have it in Synapse.

That matters because the laptop runs games much slower on battery. When gaming, it has to stay plugged in, which means the battery sits at 100 percent for hours. The plan was a Windows tool that would:

1. keep the laptop plugged in at full performance and
2. hold the battery at around 70 percent instead of 100,

running automatically in the background.

## What was built

| Command | What it does |
|---|---|
| `diag` | Reads the battery directly from the Windows battery driver: charge, charge rate, voltage, design and full capacity, health and wear, cycle count, chemistry and the raw power flags |
| `diag --watch [seconds]` | Refreshes the report, which is useful for watching what happens when you plug in or unplug the charger |
| `probe` | Finds the Razer control chip over USB and asks it, read-only, whether it supports a charge limit |
| `probe --detailed` | Adds a made-up command as a control and prints the raw replies, to check whether the chip's answers can be trusted |

Everything is read-only. The tool never sends a command that changes a setting and `QueryRaw` refuses "set" commands in code.

## Why it stopped

On Windows, a program cannot stop a battery from charging while the charger is connected. That decision is made by the laptop's embedded controller (EC), a small chip on the motherboard. A charge limit is only possible if the EC firmware supports it.

What the probe found on the Blade 15 Advanced (2021, USB PID `0x026D`, EC firmware v1.0):

- The chip replies "success" with empty data to every query, including a command that does not exist. Its "success" replies carry no information, so the probe cannot confirm a charge limit.
- Razer added Battery Health Optimizer to the 2022 Blade 15 through an EC and BIOS update. No such update exists for the 2021 Blade 15 Advanced and Razer support has confirmed there is no firmware update for it.
- The only remaining test would be sending the "set charge limit" command and reading it back. I chose not to: with no firmware support, it would most likely do nothing and on an untested chip there is a small chance it changes some other power or fan setting.

Without hardware support, software can only watch the battery and alert you or switch off a smart plug. That puts the laptop on battery, which is exactly the performance drop the project was meant to avoid. For the way I use the laptop (unplugged for work, plugged in for gaming), that was not worth finishing.

## Continuing this project

You are welcome to fork this and continue it. Some directions that could be useful:

- **Other Razer models.** On Blades that officially support Battery Health Optimizer (2022 and newer), the get command `07 92` should return a real value and the set command `07 12` should work. Adding a safe "set limit" command for those models would turn this into an actual limiter.
- **Other brands.** Many laptops expose a charge limit through their own interfaces (for example ASUS, Lenovo and Dell). A shared interface with one provider per brand would make this an all-purpose Windows limiter.
- **A background monitor.** The planned next phase was a monitor that alerts on: charge above a threshold while plugged in, charger plugged in but not recognized, charger connected or disconnected and battery wear increasing.
- **A tray app** that starts with Windows.

If you test the Razer probe on another model, please be careful with any write commands and read the risks above first.

## Getting started

### Requirements

- Windows 10 or 11 on a laptop
- [.NET 10 SDK](https://aka.ms/dotnet/download). Make sure you install the SDK, not only the runtime. You can also install it with:
  ```
  winget install Microsoft.DotNet.SDK.10
  ```
- [Git](https://git-scm.com/), or `winget install Git.Git`

After installing, open a new PowerShell window and check:

```
dotnet --list-sdks
git --version
```

### Download the code

```
git clone https://github.com/emig23/windows-battery-limiter.git
cd windows-battery-limiter
```

It is best to keep the folder outside OneDrive, since syncing build folders can cause file-lock errors.

### Build and test

```
dotnet build
dotnet test
```

### Run

```
dotnet run --project .\src\WindowsBatteryLimiter.Cli\ -- diag
dotnet run --project .\src\WindowsBatteryLimiter.Cli\ -- diag --watch 5
dotnet run --project .\src\WindowsBatteryLimiter.Cli\ -- probe
dotnet run --project .\src\WindowsBatteryLimiter.Cli\ -- probe --detailed
dotnet run --project .\src\WindowsBatteryLimiter.Cli\ -- help
```

The `--` separates options for `dotnet` from options for the app.

### Running the Razer probe

Razer background services (Synapse, Chroma, Razer Central) talk to the same chip and can interrupt the probe. If it reports "Reply was for command ..., expected ...", stop them first in an Administrator PowerShell:

```
Get-Service -DisplayName "Razer*" | Stop-Service -Force
Stop-Process -Name RazerAppEngine, RzEngineMon -Force -ErrorAction SilentlyContinue
```

Then run the probe again. To start the services again afterwards, restart the laptop or run:

```
Get-Service -DisplayName "Razer*" | Start-Service
```

## How it works

**Battery reading.** The tool finds batteries with SetupAPI and reads them with `DeviceIoControl` using the `IOCTL_BATTERY_QUERY_TAG`, `IOCTL_BATTERY_QUERY_INFORMATION` and `IOCTL_BATTERY_QUERY_STATUS` codes. The device is opened with read-only access. There are no third-party runtime dependencies.

**Razer protocol.** Razer laptops expose a USB HID control device with vendor ID `0x1532` and a 91-byte feature report. Commands are 90-byte packets: status, transaction ID, remaining packets, protocol type, data size, command class, command ID, 80 argument bytes, an XOR checksum of bytes 2 to 87 and a reserved byte. They are sent with `HidD_SetFeature` and the reply is read with `HidD_GetFeature`.

| Command | Meaning |
|---|---|
| `00 81` | Get firmware version |
| `07 92` | Get Battery Health Optimizer setting (top bit is on/off, low 7 bits are the percent) |
| `07 12` | Set Battery Health Optimizer setting (not used by this tool) |

## Project layout

| Path | Purpose |
|---|---|
| `src/WindowsBatteryLimiter.Core/Battery` | Battery reading through the Windows battery driver |
| `src/WindowsBatteryLimiter.Core/Reporting` | Text report formatting |
| `src/WindowsBatteryLimiter.Core/Hid` | Windows HID device access |
| `src/WindowsBatteryLimiter.Core/Razer` | Razer packet format, read-only queries and device detection |
| `src/WindowsBatteryLimiter.Cli` | Command-line app (`battery-limiter`) |
| `tests/WindowsBatteryLimiter.Tests` | Unit tests (xUnit) |

## Credits

Razer protocol details come from the open-source [OpenRazer](https://github.com/openrazer/openrazer), [razer-laptop-control](https://github.com/Razer-Linux/razer-laptop-control-no-dkms) and [razer-ctl](https://github.com/tdakhran/razer-ctl) projects. No code was copied from them.

## Disclaimer

Use at your own risk. The Razer probe talks to laptop hardware and is model-specific. This tool only sends query commands, but anything you add that writes to the chip is your responsibility.