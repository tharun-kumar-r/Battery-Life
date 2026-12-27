# Battery Life Application

A lightweight, event-driven Windows system tray application that alerts you with a popup and voice notification when your battery drops below a minimum threshold or reaches your target full charge level.

## Features

- **Zero-Polling Background Monitoring**: Uses native Win32 power notifications (`WM_POWERBROADCAST` with `GUID_ACDC_POWER_SOURCE` & `GUID_BATTERY_PERCENTAGE_REMAINING`) instead of background polling timers.
- **Minimal CPU & RAM Footprint**: Runs headless via `ApplicationContext` with zero forms resident in memory while idle, enables Windows Efficiency Mode (EcoQoS), and lazily creates/disposes UI dialogs on demand.
- **Voice & Visual Notifications**: Alerts when battery is low (unplugged) or nearly full (plugged in), automatically clearing when the charger state changes.
- **Custom Sound Files**: Choose custom `.wav` alert sounds per event or reset to defaults anytime.
- **Optional Temp Cleanup**: Asynchronously removes unlocked files and empty directories in `%TEMP%` on startup when enabled.
- **Single-Instance Guard**: Prevents duplicate background instances from running.

## Architecture

```text
Battery-Life/
├── BatteryLife.sln
├── installer/
│   └── Setup Script.iss              # Inno Setup installer script (Release publish)
├── Output/
│   └── Battery Life Setup.exe        # Installer binary
└── src/
    └── BatteryLife/
        ├── BatteryLife.csproj        # SDK-style .NET 10 WinForms project (zero NuGet deps)
        ├── Program.cs                # Entry point, single-instance Mutex, EcoQoS
        ├── Assets/                   # Embedded icons and bitmaps
        ├── Core/                     # Settings model, BatteryStatus, AlertKind, Constants
        ├── Native/                   # Win32 P/Invoke (power status, notifications, EcoQoS)
        ├── Services/                 # Event-driven monitor, settings JSON, sound, temp cleanup
        └── UI/                       # Headless tray host, lazy AlertForm & SettingsForm
```

## Installation

### Windows (PowerShell one-liner — no admin needed)

```powershell
irm https://github.com/tharun-kumar-r/Battery-Life/releases/latest/download/install.ps1 | iex
```

Or download **`Battery-Life-Setup-vX.Y.Z.exe`** (GUI installer) or **`Battery-Life-vX.Y.Z-win-x64.zip`** (portable bundle with `Sound/` files and installer scripts) from the [Releases](https://github.com/tharun-kumar-r/Battery-Life/releases) page.

### Linux / macOS / Git Bash / WSL (shell script)

```bash
curl -fsSL https://github.com/tharun-kumar-r/Battery-Life/releases/latest/download/install.sh | bash
```

- On **Git Bash / MSYS / Cygwin**, the script delegates to `install.ps1` and installs natively on Windows.
- On **Linux / macOS**, it downloads and verifies the full release bundle (`Battery Life.exe` + `Sound/charged.wav` + `Sound/uncharged.wav`) to your local apps folder (`~/.local/share/battery-life` or `~/Applications/Battery Life`). Note that Battery Life is a Windows desktop app (`.NET 10 WinForms` + Win32 power APIs) and requires Windows (or Wine) to run.

### Uninstall

```powershell
# Windows
.\install.ps1 -Uninstall
```

```bash
# Linux / macOS
./install.sh --uninstall
```

## Build & Run

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/) (or .NET 10 Desktop Runtime to run the built executable) on Windows:

```powershell
# Build Release
dotnet build BatteryLife.sln -c Release

# Run
dotnet run --project src\BatteryLife\BatteryLife.csproj -c Release

# Publish for installer
dotnet publish src\BatteryLife\BatteryLife.csproj -c Release
```

Settings are stored in `%LocalAppData%\Battery Life\settings.json`, and custom sounds are stored in `%LocalAppData%\Battery Life\Sound\`.

## Contributing

1. Fork the repository.
2. Make your changes in a new branch.
3. Submit a pull request for review.

## License

This project is licensed under the [MIT License](License.md).
