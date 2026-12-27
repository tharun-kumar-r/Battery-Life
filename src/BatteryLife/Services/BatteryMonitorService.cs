using BatteryLife.Core;
using BatteryLife.Native;

namespace BatteryLife.Services;

/// <summary>
/// Event-driven battery monitor that stays completely idle (0% CPU) until Windows raises
/// an AC power or battery percentage change notification. Falls back to a single 60-second
/// timer only if Win32 power notifications cannot be registered.
/// </summary>
internal sealed class BatteryMonitorService : IDisposable
{
    private const int FallbackPollIntervalMs = 60_000;

    private readonly PowerNotificationWindow _notificationWindow;
    private readonly System.Windows.Forms.Timer? _fallbackTimer;
    private AppSettings _settings;
    private BatteryStatus? _lastStatus;
    private bool _disposed;

    public AlertKind ActiveAlert { get; private set; } = AlertKind.None;
    public BatteryStatus? LastStatus => _lastStatus;

    public event Action<AlertKind, BatteryStatus>? AlertTriggered;
    public event Action? AlertCleared;
    public event Action<BatteryStatus>? StatusUpdated;

    public BatteryMonitorService(AppSettings initialSettings)
    {
        _settings = initialSettings.Clone();
        _notificationWindow = new PowerNotificationWindow();
        _notificationWindow.PowerChanged += Evaluate;

        if (!_notificationWindow.IsRegistered)
        {
            _fallbackTimer = new System.Windows.Forms.Timer
            {
                Interval = FallbackPollIntervalMs
            };
            _fallbackTimer.Tick += (_, _) => Evaluate();
        }
    }

    public void Start()
    {
        if (_disposed)
        {
            return;
        }

        _fallbackTimer?.Start();
        Evaluate();
    }

    public void UpdateSettings(AppSettings updatedSettings)
    {
        _settings = updatedSettings.Clone();
        Evaluate();
    }

    public void Evaluate()
    {
        if (_disposed)
        {
            return;
        }

        if (!NativeMethods.TryGetBatteryStatus(out var status))
        {
            return;
        }

        if (_lastStatus != status)
        {
            _lastStatus = status;
            StatusUpdated?.Invoke(status);
        }

        if (!status.HasBattery)
        {
            ClearAlertIfActive();
            return;
        }

        switch (ActiveAlert)
        {
            case AlertKind.BatteryFull:
                if (status.PowerLine == PowerLineState.Offline || status.Percent < _settings.MaxPercent)
                {
                    ClearAlertIfActive();
                }
                return;

            case AlertKind.BatteryLow:
                if (status.PowerLine == PowerLineState.Online || status.Percent > _settings.MinPercent)
                {
                    ClearAlertIfActive();
                }
                return;
        }

        if (status.PowerLine == PowerLineState.Online && status.Percent >= _settings.MaxPercent)
        {
            ActiveAlert = AlertKind.BatteryFull;
            AlertTriggered?.Invoke(ActiveAlert, status);
        }
        else if (status.PowerLine == PowerLineState.Offline && status.Percent <= _settings.MinPercent)
        {
            ActiveAlert = AlertKind.BatteryLow;
            AlertTriggered?.Invoke(ActiveAlert, status);
        }
    }

    private void ClearAlertIfActive()
    {
        if (ActiveAlert == AlertKind.None)
        {
            return;
        }

        ActiveAlert = AlertKind.None;
        AlertCleared?.Invoke();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        if (_fallbackTimer is not null)
        {
            _fallbackTimer.Stop();
            _fallbackTimer.Dispose();
        }

        _notificationWindow.PowerChanged -= Evaluate;
        _notificationWindow.Dispose();
    }
}
