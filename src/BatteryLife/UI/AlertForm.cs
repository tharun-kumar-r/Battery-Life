using BatteryLife.Core;
using BatteryLife.Services;

namespace BatteryLife.UI;

/// <summary>
/// Compact, draggable top-most alert popup created lazily on demand and disposed when dismissed.
/// </summary>
internal sealed class AlertForm : Form
{
    private readonly PictureBox _iconBox;
    private readonly Label _statusLabel;
    private readonly Button _settingsButton;
    private readonly Button _dismissButton;
    private readonly ToolTip _toolTip;

    private Bitmap? _statusImage;
    private Bitmap? _settingsImage;
    private Bitmap? _dismissImage;
    private bool _dragging;
    private Point _dragStart;
    private bool _canDismiss = true;

    public event Action? SettingsRequested;
    public event Action? DismissRequested;
    public event Action? CloseBlocked;

    public AlertForm()
    {
        SuspendLayout();

        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        ClientSize = new Size(229, 142);
        ControlBox = false;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = nameof(AlertForm);
        Opacity = 1.0;
        ShowIcon = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        Text = Constants.AppName;
        TopMost = true;

        _toolTip = new ToolTip();

        _iconBox = new PictureBox
        {
            Location = new Point(94, 16),
            Size = new Size(40, 40),
            SizeMode = PictureBoxSizeMode.CenterImage,
            TabStop = false
        };

        _statusLabel = new Label
        {
            Font = new Font("Segoe UI", 9.75F, FontStyle.Bold, GraphicsUnit.Point),
            Location = new Point(8, 58),
            Size = new Size(213, 42),
            TextAlign = ContentAlignment.MiddleCenter
        };

        var footerPanel = new Panel
        {
            Location = new Point(0, 106),
            Size = new Size(229, 36),
            BackColor = Color.FromArgb(248, 249, 250)
        };

        _settingsImage = AssetLoader.LoadBitmap("settings.bmp");
        _settingsButton = new Button
        {
            BackColor = Color.Transparent,
            BackgroundImage = _settingsImage,
            BackgroundImageLayout = ImageLayout.Zoom,
            Cursor = Cursors.Hand,
            FlatStyle = FlatStyle.Flat,
            Location = new Point(87, 9),
            Size = new Size(18, 18),
            UseVisualStyleBackColor = false
        };
        _settingsButton.FlatAppearance.BorderSize = 0;
        _settingsButton.Click += (_, _) => SettingsRequested?.Invoke();
        _toolTip.SetToolTip(_settingsButton, "Settings");

        _dismissImage = AssetLoader.LoadBitmap("dismiss.bmp");
        _dismissButton = new Button
        {
            BackColor = Color.Transparent,
            BackgroundImage = _dismissImage,
            BackgroundImageLayout = ImageLayout.Zoom,
            Cursor = Cursors.Hand,
            FlatStyle = FlatStyle.Flat,
            Location = new Point(123, 9),
            Size = new Size(18, 18),
            UseVisualStyleBackColor = false
        };
        _dismissButton.FlatAppearance.BorderSize = 0;
        _dismissButton.Click += (_, _) => DismissRequested?.Invoke();
        _toolTip.SetToolTip(_dismissButton, "Dismiss");

        footerPanel.Controls.Add(_settingsButton);
        footerPanel.Controls.Add(_dismissButton);

        Controls.Add(_iconBox);
        Controls.Add(_statusLabel);
        Controls.Add(footerPanel);

        AttachDragHandlers(this);
        AttachDragHandlers(_iconBox);
        AttachDragHandlers(_statusLabel);
        AttachDragHandlers(footerPanel);

        ResumeLayout(false);
    }

    public void UpdateContent(AlertKind alertKind, BatteryStatus? status, bool canDismiss)
    {
        _canDismiss = canDismiss;
        _dismissButton.Visible = canDismiss;
        _dismissButton.Enabled = canDismiss;

        // Center Settings button when Dismiss is hidden (active out-of-range alert).
        _settingsButton.Location = canDismiss
            ? new Point(87, 9)
            : new Point(105, 9);

        var (assetName, message) = alertKind switch
        {
            AlertKind.BatteryFull => ("full.bmp", "Battery is fully charged.\nUnplug the charger."),
            AlertKind.BatteryLow => ("low.bmp", "Battery is low.\nPlug in the charger."),
            _ when status is { HasBattery: true } s =>
                (s.PowerLine == PowerLineState.Online ? "full.bmp" : "low.bmp",
                 $"Battery: {s.Percent}% ({(s.PowerLine == PowerLineState.Online ? "Plugged in" : "On battery")})"),
            _ => ("full.bmp", "No battery detected.")
        };

        _statusLabel.Text = message;

        var oldImage = _statusImage;
        _statusImage = AssetLoader.LoadBitmap(assetName);
        _iconBox.Image = _statusImage;
        oldImage?.Dispose();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_canDismiss &&
            e.CloseReason is not CloseReason.ApplicationExitCall and not CloseReason.WindowsShutDown)
        {
            e.Cancel = true;
            TopMost = true;
            BringToFront();
            Activate();
            if (IsHandleCreated && !IsDisposed)
            {
                BeginInvoke(() => CloseBlocked?.Invoke());
            }
            return;
        }

        base.OnFormClosing(e);
    }

    private void AttachDragHandlers(Control control)
    {
        control.MouseDown += OnDragMouseDown;
        control.MouseMove += OnDragMouseMove;
        control.MouseUp += OnDragMouseUp;
    }

    private void OnDragMouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || sender is not Control control)
        {
            return;
        }

        _dragging = true;
        _dragStart = PointToClient(control.PointToScreen(e.Location));
    }

    private void OnDragMouseMove(object? sender, MouseEventArgs e)
    {
        if (!_dragging || sender is not Control control)
        {
            return;
        }

        var screenPoint = control.PointToScreen(e.Location);
        Location = new Point(screenPoint.X - _dragStart.X, screenPoint.Y - _dragStart.Y);
    }

    private void OnDragMouseUp(object? sender, MouseEventArgs e)
    {
        _dragging = false;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _iconBox.Image = null;
            _settingsButton.BackgroundImage = null;
            _dismissButton.BackgroundImage = null;
            _statusImage?.Dispose();
            _settingsImage?.Dispose();
            _dismissImage?.Dispose();
            _toolTip.Dispose();
        }

        base.Dispose(disposing);
    }
}
