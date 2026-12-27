using BatteryLife.Native;

namespace BatteryLife.Services;

/// <summary>
/// Lightweight message-only Win32 window receiving OS power events directly on the UI message loop.
/// Eliminates polling timers and cross-thread Control.Invoke overhead.
/// </summary>
internal sealed class PowerNotificationWindow : NativeWindow, IDisposable
{
    private nint _acDcHandle;
    private nint _batteryPercentHandle;
    private bool _disposed;

    public event Action? PowerChanged;

    public bool IsRegistered { get; }

    public PowerNotificationWindow()
    {
        var parameters = new CreateParams
        {
            Parent = NativeMethods.HwndMessage
        };

        CreateHandle(parameters);

        _acDcHandle = NativeMethods.RegisterPowerSettingNotification(
            Handle,
            in NativeMethods.GuidAcDcPowerSource,
            NativeMethods.DeviceNotifyWindowHandle);

        _batteryPercentHandle = NativeMethods.RegisterPowerSettingNotification(
            Handle,
            in NativeMethods.GuidBatteryPercentageRemaining,
            NativeMethods.DeviceNotifyWindowHandle);

        IsRegistered = _acDcHandle != nint.Zero && _batteryPercentHandle != nint.Zero;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WmPowerBroadcast)
        {
            var eventType = (int)m.WParam;
            var shouldNotify = eventType switch
            {
                NativeMethods.PbtApmPowerStatusChange => true,
                NativeMethods.PbtApmResumeAutomatic => true,
                NativeMethods.PbtPowerSettingChange => NativeMethods.IsRelevantPowerSetting(m.LParam),
                _ => false
            };

            if (shouldNotify)
            {
                PowerChanged?.Invoke();
            }
        }

        base.WndProc(ref m);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        if (_acDcHandle != nint.Zero)
        {
            NativeMethods.UnregisterPowerSettingNotification(_acDcHandle);
            _acDcHandle = nint.Zero;
        }

        if (_batteryPercentHandle != nint.Zero)
        {
            NativeMethods.UnregisterPowerSettingNotification(_batteryPercentHandle);
            _batteryPercentHandle = nint.Zero;
        }

        if (Handle != nint.Zero)
        {
            DestroyHandle();
        }
    }
}
