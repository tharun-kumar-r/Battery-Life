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
            _alertForm.DismissRequested += () =>
            {
                if (_monitorService.ActiveAlert != AlertKind.None)
                {
                    return;
                }

                _soundService.Stop();
                CloseAlertPopup();
            };
        }

        var canDismiss = alertKind == AlertKind.None;
        _alertForm.UpdateContent(alertKind, status, canDismiss);
        _alertForm.Show();
        _alertForm.BringToFront();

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

    private void CloseAlertPopup()
    {
        if (_alertForm is null)
        {
            return;
        }

        var form = _alertForm;
        _alertForm = null;
        if (!form.IsDisposed)
        {
            form.Hide();
            form.Dispose();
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
