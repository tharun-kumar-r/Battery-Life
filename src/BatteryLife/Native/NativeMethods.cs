using System.Runtime.InteropServices;
using BatteryLife.Core;

namespace BatteryLife.Native;

internal static class NativeMethods
{
    public const int WmPowerBroadcast = 0x0218;
    public const int PbtApmPowerStatusChange = 0x000A;
    public const int PbtApmResumeAutomatic = 0x0012;
    public const int PbtPowerSettingChange = 0x8013;
    public const uint DeviceNotifyWindowHandle = 0x00000000;
    public static readonly nint HwndMessage = new(-3);

    public static readonly Guid GuidAcDcPowerSource = new("5d3e9a59-e9d5-4b00-a6bd-ff34ff516548");
    public static readonly Guid GuidBatteryPercentageRemaining = new("a7ad8041-b45a-4cae-87a3-eecbb468a9e1");

    private const int ProcessPowerThrottling = 4;
    private const uint ProcessPowerThrottlingCurrentVersion = 1;
    private const uint ProcessPowerThrottlingExecutionSpeed = 0x1;
    private const uint ProcessPowerThrottlingIgnoreTimerResolution = 0x4;

    private const byte BatteryFlagNoSystemBattery = 128;
    private const byte BatteryValueUnknown = 255;

    [StructLayout(LayoutKind.Sequential)]
    private struct SystemPowerStatus
    {
        public byte ACLineStatus;
        public byte BatteryFlag;
        public byte BatteryLifePercent;
        public byte SystemStatusFlag;
        public uint BatteryLifeTime;
        public uint BatteryFullLifeTime;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessPowerThrottlingState
    {
        public uint Version;
        public uint ControlMask;
        public uint StateMask;
    }

    [DllImport("kernel32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemPowerStatus(out SystemPowerStatus lpSystemPowerStatus);

    [DllImport("kernel32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint GetCurrentProcess();

    [DllImport("kernel32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetProcessInformation(
        nint hProcess,
        int processInformationClass,
        in ProcessPowerThrottlingState processInformation,
        uint processInformationSize);

    [DllImport("kernel32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetProcessWorkingSetSize(
        nint hProcess,
        nint dwMinimumWorkingSetSize,
        nint dwMaximumWorkingSetSize);

    [DllImport("user32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    public static extern nint RegisterPowerSettingNotification(
        nint hRecipient,
        in Guid powerSettingGuid,
        uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool UnregisterPowerSettingNotification(nint handle);

    /// <summary>
    /// Reads the current battery status directly via Win32 with zero managed allocations.
    /// </summary>
    public static bool TryGetBatteryStatus(out BatteryStatus status)
    {
        if (!GetSystemPowerStatus(out var raw))
        {
            status = default;
            return false;
        }

        var powerLine = raw.ACLineStatus switch
        {
            0 => PowerLineState.Offline,
            1 => PowerLineState.Online,
            _ => PowerLineState.Unknown
        };

        var hasBattery = raw.BatteryFlag != BatteryValueUnknown
            && (raw.BatteryFlag & BatteryFlagNoSystemBattery) == 0
            && raw.BatteryLifePercent <= 100;

        var percent = hasBattery ? raw.BatteryLifePercent : (byte)0;
        status = new BatteryStatus(percent, powerLine, hasBattery);
        return true;
    }

    /// <summary>
    /// Enables Windows 11 Efficiency mode (green leaf badge in Task Manager) by combining
    /// IDLE_PRIORITY_CLASS with EcoQoS execution-speed throttling and ignoring timer resolution.
    /// </summary>
    public static void TryEnableEfficiencyMode()
    {
        try
        {
            using var currentProcess = System.Diagnostics.Process.GetCurrentProcess();
            currentProcess.PriorityClass = System.Diagnostics.ProcessPriorityClass.Idle;
        }
        catch
        {
            // Safe to ignore if restricted.
        }

        try
        {
            const uint flags = ProcessPowerThrottlingExecutionSpeed | ProcessPowerThrottlingIgnoreTimerResolution;
            var state = new ProcessPowerThrottlingState
            {
                Version = ProcessPowerThrottlingCurrentVersion,
                ControlMask = flags,
                StateMask = flags
            };

            if (!SetProcessInformation(
                    GetCurrentProcess(),
                    ProcessPowerThrottling,
                    in state,
                    (uint)Marshal.SizeOf<ProcessPowerThrottlingState>()))
            {
                // Fallback for older Windows 10 builds that do not support IGNORE_TIMER_RESOLUTION.
                var fallback = new ProcessPowerThrottlingState
                {
                    Version = ProcessPowerThrottlingCurrentVersion,
                    ControlMask = ProcessPowerThrottlingExecutionSpeed,
                    StateMask = ProcessPowerThrottlingExecutionSpeed
                };

                _ = SetProcessInformation(
                    GetCurrentProcess(),
                    ProcessPowerThrottling,
                    in fallback,
                    (uint)Marshal.SizeOf<ProcessPowerThrottlingState>());
            }
        }
        catch
        {
            // Unsupported on older Windows builds; safe to ignore.
        }
    }

    /// <summary>
    /// Compacts the managed heap and asks Windows to trim unused cold startup/UI pages
    /// from the working set. Call only at idle boundaries (after startup or closing dialogs).
    /// </summary>
    public static void TrimMemory()
    {
        try
        {
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
            _ = SetProcessWorkingSetSize(GetCurrentProcess(), new nint(-1), new nint(-1));
        }
        catch
        {
            // Safe to ignore if restricted.
        }
    }

    /// <summary>
    /// Parses the POWERBROADCAST_SETTING structure pointed to by WM_POWERBROADCAST LPARAM
    /// and returns true when the notification relates to AC power or battery percentage.
    /// </summary>
    public static bool IsRelevantPowerSetting(nint lParam)
    {
        if (lParam == nint.Zero)
        {
            return false;
        }

        // POWERBROADCAST_SETTING layout: Guid (16 bytes) + uint DataLength (4 bytes) + byte Data[...]
        var settingGuid = Marshal.PtrToStructure<Guid>(lParam);
        return settingGuid == GuidAcDcPowerSource
            || settingGuid == GuidBatteryPercentageRemaining;
    }
}
