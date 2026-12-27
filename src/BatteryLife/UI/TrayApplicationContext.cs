using BatteryLife.Core;
using BatteryLife.Native;
using BatteryLife.Services;

namespace BatteryLife.UI;

/// <summary>
/// Headless tray application host. Zero Forms are kept alive in memory while idle.
/// </summary>
internal sealed class TrayApplicationContext : ApplicationContext
{
    private readonly SettingsService _settingsService;
    private readonly SoundService _soundService;
    private readonly BatteryMonitorService _monitorService;
    private readonly CancellationTokenSource _shutdownCts = new();
    private readonly Icon _trayIcon;
    private readonly ContextMenuStrip _contextMenu;
    private readonly NotifyIcon _notifyIcon;

    private AppSettings _settings;
    private AlertForm? _alertForm;
    private bool _settingsOpen;
    private bool _closingIntentionally;
    private bool _disposed;

    public TrayApplicationContext(bool launchedAtStartup)
    {
        _settingsService = new SettingsService();
        _settings = _settingsService.Load();
        _soundService = new SoundService();
        _monitorService = new BatteryMonitorService(_settings);

        _trayIcon = AssetLoader.LoadIcon("app.ico");

        _contextMenu = new ContextMenuStrip();
        var settingsItem = new ToolStripMenuItem("Settings");
        var exitItem = new ToolStripMenuItem("Exit");
        settingsItem.Click += (_, _) => OpenSettings();
        exitItem.Click += (_, _) => ExitThread();
        _contextMenu.Items.AddRange([settingsItem, exitItem]);

        _notifyIcon = new NotifyIcon
        {
            Icon = _trayIcon,
            Text = Constants.TrayTooltipPrefix,
            ContextMenuStrip = _contextMenu,
            Visible = true
        };
        _notifyIcon.DoubleClick += (_, _) => ShowAlertPopup(_monitorService.ActiveAlert, _monitorService.LastStatus, playSound: false);

        _monitorService.AlertTriggered += OnAlertTriggered;
        _monitorService.AlertCleared += OnAlertCleared;
        _monitorService.StatusUpdated += OnStatusUpdated;

        _monitorService.Start();

        if (_settings.ClearTempOnStartup)
        {
            // Defer disk I/O during Windows login so startup impact stays Low.
            var delay = launchedAtStartup ? TimeSpan.FromMinutes(2) : TimeSpan.FromSeconds(5);
            _ = TempCleanupService.CleanAsync(delay, _shutdownCts.Token);
        }

        // Release cold startup pages once initialization completes so idle RAM stays minimal.
        NativeMethods.TrimMemory();
    }

    private void OnAlertTriggered(AlertKind alertKind, BatteryStatus status)
    {
        ShowAlertPopup(alertKind, status, playSound: true);
    }

    private void OnAlertCleared()
    {
        _soundService.Stop();
        CloseAlertPopup();
    }

    private void OnStatusUpdated(BatteryStatus status)
    {
        var text = status.HasBattery
            ? $"{Constants.TrayTooltipPrefix} - {status.Percent}% ({(status.PowerLine == PowerLineState.Online ? "Charging" : "Discharging")})"
            : Constants.TrayTooltipPrefix;

        // NotifyIcon.Text has a hard 63-character limit on Windows.
        _notifyIcon.Text = text.Length <= 63 ? text : text[..63];

        // If an out-of-range alert is active but the popup is missing/hidden, re-show it.
        if (_monitorService.ActiveAlert != AlertKind.None &&
            (_alertForm is null || _alertForm.IsDisposed || !_alertForm.Visible))
        {
            ShowAlertPopup(_monitorService.ActiveAlert, status, playSound: true);
        }
    }

    private void ShowAlertPopup(AlertKind alertKind, BatteryStatus? status, bool playSound)
    {
        if (_disposed)
        {
            return;
        }

        if (_alertForm is null || _alertForm.IsDisposed)
        {
            _alertForm = new AlertForm();
            _alertForm.SettingsRequested += OpenSettings;
            _alertForm.DismissRequested += OnDismissOrRetrigger;
            _alertForm.CloseBlocked += OnDismissOrRetrigger;
            _alertForm.FormClosed += OnAlertFormClosed;
        }

        var canDismiss = alertKind == AlertKind.None;
        _alertForm.UpdateContent(alertKind, status, canDismiss);
        _alertForm.Show();
        _alertForm.TopMost = true;
        _alertForm.BringToFront();
        _alertForm.Activate();

        if (playSound && _settings.SoundEnabled)
        {
            var soundPath = alertKind == AlertKind.BatteryFull
                ? _settings.FullSoundPath
                : _settings.LowSoundPath;

            if (!_soundService.TryPlay(soundPath, alertKind, out var errorMessage) && errorMessage is not null)
            {
                MessageBox.Show(errorMessage, "No Sound Files Found", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private void OnDismissOrRetrigger()
    {
        // Re-check current hardware state first in case the cable was just plugged/unplugged.
        _monitorService.Evaluate();

        if (_monitorService.ActiveAlert != AlertKind.None)
        {
            // Still out of range: keep window open and re-trigger the plug/unplug alert.
            ShowAlertPopup(_monitorService.ActiveAlert, _monitorService.LastStatus, playSound: true);
            return;
        }

        _soundService.Stop();
        CloseAlertPopup();
    }

    private void OnAlertFormClosed(object? sender, FormClosedEventArgs e)
    {
        if (_disposed ||
            _closingIntentionally ||
            _monitorService.ActiveAlert == AlertKind.None ||
            e.CloseReason is CloseReason.ApplicationExitCall or CloseReason.WindowsShutDown)
        {
            return;
        }

        // Fallback safety: if Windows/external tool closed the popup while still out of range,
        // immediately re-open and re-trigger the alert on the next message-loop tick.
        var syncContext = SynchronizationContext.Current;
        if (syncContext is not null)
        {
            syncContext.Post(_ =>
            {
                if (_disposed || _closingIntentionally)
                {
                    return;
                }

                _monitorService.Evaluate();
                if (_monitorService.ActiveAlert != AlertKind.None)
                {
                    ShowAlertPopup(_monitorService.ActiveAlert, _monitorService.LastStatus, playSound: true);
                }
            }, null);
        }
    }

    private void CloseAlertPopup()
    {
        if (_alertForm is null)
        {
            return;
        }

        var form = _alertForm;
        _alertForm = null;
        _closingIntentionally = true;
        try
        {
            form.FormClosed -= OnAlertFormClosed;
            if (!form.IsDisposed)
            {
                form.Hide();
                form.Dispose();
            }
        }
        finally
        {
            _closingIntentionally = false;
        }

        NativeMethods.TrimMemory();
    }

    private void OpenSettings()
    {
        if (_disposed || _settingsOpen)
        {
            return;
        }

        _settingsOpen = true;
        try
        {
            using var settingsForm = new SettingsForm(_settings, _settingsService);
            var dialogResult = _alertForm is { IsDisposed: false, Visible: true }
                ? settingsForm.ShowDialog(_alertForm)
                : settingsForm.ShowDialog();

            if (dialogResult == DialogResult.OK)
            {
                _settings = settingsForm.ResultSettings;
                _monitorService.UpdateSettings(_settings);
            }
        }
        finally
        {
            _settingsOpen = false;
            NativeMethods.TrimMemory();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !_disposed)
        {
            _disposed = true;
            _shutdownCts.Cancel();
            _shutdownCts.Dispose();

            _monitorService.AlertTriggered -= OnAlertTriggered;
            _monitorService.AlertCleared -= OnAlertCleared;
            _monitorService.StatusUpdated -= OnStatusUpdated;
            _monitorService.Dispose();

            _soundService.Dispose();
            CloseAlertPopup();

            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _contextMenu.Dispose();
            _trayIcon.Dispose();
        }

        base.Dispose(disposing);
    }
}
