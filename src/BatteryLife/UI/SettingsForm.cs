using BatteryLife.Core;
using BatteryLife.Services;

namespace BatteryLife.UI;

/// <summary>
/// Settings dialog created on demand when requested from the tray or alert popup,
/// and disposed immediately after closing to keep idle memory usage minimal.
/// </summary>
internal sealed class SettingsForm : Form
{
    private readonly SettingsService _settingsService;
    private readonly TrackBar _minTrackBar;
    private readonly Label _minValueLabel;
    private readonly TrackBar _maxTrackBar;
    private readonly Label _maxValueLabel;
    private readonly TextBox _fullSoundTextBox;
    private readonly TextBox _lowSoundTextBox;
    private readonly CheckBox _soundEnabledCheckBox;
    private readonly CheckBox _clearTempCheckBox;

    private string? _pendingFullSoundSource;
    private string? _pendingLowSoundSource;

    public AppSettings ResultSettings { get; private set; }

    public SettingsForm(AppSettings currentSettings, SettingsService settingsService)
    {
        _settingsService = settingsService;
        ResultSettings = currentSettings.Clone();

        SuspendLayout();

        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(300, 260);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = nameof(SettingsForm);
        Padding = new Padding(9);
        ShowIcon = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        Text = $"{Constants.AppName} - Settings";
        TopMost = true;

        var tabControl = new TabControl
        {
            Location = new Point(9, 9),
            Size = new Size(282, 206)
        };

        // General tab
        var generalTab = new TabPage("General") { UseVisualStyleBackColor = true };

        var minLabel = new Label
        {
            AutoSize = true,
            Location = new Point(28, 22),
            Text = "Minimum Charging Point"
        };
        _minTrackBar = new TrackBar
        {
            Location = new Point(22, 42),
            Maximum = 100,
            Minimum = 0,
            Size = new Size(228, 45),
            TickFrequency = 10,
            Value = Math.Clamp(currentSettings.MinPercent, 0, 100)
        };
        _minValueLabel = new Label
        {
            Location = new Point(202, 22),
            Size = new Size(44, 16),
            TextAlign = ContentAlignment.MiddleRight,
            Text = $"{_minTrackBar.Value}%"
        };
        _minTrackBar.ValueChanged += (_, _) => _minValueLabel.Text = $"{_minTrackBar.Value}%";

        var maxLabel = new Label
        {
            AutoSize = true,
            Location = new Point(28, 94),
            Text = "Maximum Charging Point"
        };
        _maxTrackBar = new TrackBar
        {
            Location = new Point(22, 114),
            Maximum = 100,
            Minimum = 0,
            Size = new Size(228, 45),
            TickFrequency = 10,
            Value = Math.Clamp(currentSettings.MaxPercent, 0, 100)
        };
        _maxValueLabel = new Label
        {
            Location = new Point(202, 94),
            Size = new Size(44, 16),
            TextAlign = ContentAlignment.MiddleRight,
            Text = $"{_maxTrackBar.Value}%"
        };
        _maxTrackBar.ValueChanged += (_, _) => _maxValueLabel.Text = $"{_maxTrackBar.Value}%";

        generalTab.Controls.AddRange([minLabel, _minValueLabel, _minTrackBar, maxLabel, _maxValueLabel, _maxTrackBar]);

        // Sound tab
        var soundTab = new TabPage("Sound File") { UseVisualStyleBackColor = true };

        var fullSoundLabel = new Label
        {
            AutoSize = true,
            Location = new Point(14, 20),
            Text = "Battery Full Sound File"
        };
        _fullSoundTextBox = new TextBox
        {
            Location = new Point(14, 40),
            ReadOnly = true,
            Size = new Size(174, 23),
            Text = currentSettings.FullSoundPath
        };
        var browseFullButton = new Button
        {
            Location = new Point(194, 39),
            Size = new Size(66, 25),
            Text = "Browse",
            UseVisualStyleBackColor = true
        };
        browseFullButton.Click += (_, _) => BrowseSoundFile(isFull: true);

        var lowSoundLabel = new Label
        {
            AutoSize = true,
            Location = new Point(14, 76),
            Text = "Battery Low Sound File"
        };
        _lowSoundTextBox = new TextBox
        {
            Location = new Point(14, 96),
            ReadOnly = true,
            Size = new Size(174, 23),
            Text = currentSettings.LowSoundPath
        };
        var browseLowButton = new Button
        {
            Location = new Point(194, 95),
            Size = new Size(66, 25),
            Text = "Browse",
            UseVisualStyleBackColor = true
        };
        browseLowButton.Click += (_, _) => BrowseSoundFile(isFull: false);

        _soundEnabledCheckBox = new CheckBox
        {
            AutoSize = true,
            Checked = currentSettings.SoundEnabled,
            Location = new Point(14, 136),
            Text = "On/Off Sound",
            UseVisualStyleBackColor = true
        };

        var resetDefaultButton = new Button
        {
            Cursor = Cursors.Hand,
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.Teal,
            Location = new Point(168, 133),
            Size = new Size(92, 25),
            Text = "Reset Default",
            UseVisualStyleBackColor = true
        };
        resetDefaultButton.FlatAppearance.BorderSize = 0;
        resetDefaultButton.Click += (_, _) => ResetSoundsToDefault();

        soundTab.Controls.AddRange(
        [
            fullSoundLabel, _fullSoundTextBox, browseFullButton,
            lowSoundLabel, _lowSoundTextBox, browseLowButton,
            _soundEnabledCheckBox, resetDefaultButton
        ]);

        // Performance tab
        var performanceTab = new TabPage("Performance") { UseVisualStyleBackColor = true };

        _clearTempCheckBox = new CheckBox
        {
            AutoSize = true,
            Checked = currentSettings.ClearTempOnStartup,
            Location = new Point(18, 22),
            Text = "Clear All Temp Files On App Startup",
            UseVisualStyleBackColor = true
        };

        performanceTab.Controls.Add(_clearTempCheckBox);

        tabControl.TabPages.AddRange([generalTab, soundTab, performanceTab]);

        var cancelButton = new Button
        {
            DialogResult = DialogResult.Cancel,
            Location = new Point(132, 224),
            Size = new Size(76, 26),
            Text = "Cancel",
            UseVisualStyleBackColor = true
        };

        var saveButton = new Button
        {
            Location = new Point(215, 224),
            Size = new Size(76, 26),
            Text = "Save",
            UseVisualStyleBackColor = true
        };
        saveButton.Click += OnSaveClick;

        AcceptButton = saveButton;
        CancelButton = cancelButton;

        Controls.AddRange([tabControl, cancelButton, saveButton]);

        ResumeLayout(false);
    }

    private void BrowseSoundFile(bool isFull)
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "WAV files (*.wav)|*.wav",
            FilterIndex = 1,
            RestoreDirectory = true
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        if (isFull)
        {
            _pendingFullSoundSource = dialog.FileName;
            _fullSoundTextBox.Text = dialog.FileName;
        }
        else
        {
            _pendingLowSoundSource = dialog.FileName;
            _lowSoundTextBox.Text = dialog.FileName;
        }
    }

    private void ResetSoundsToDefault()
    {
        _settingsService.ResetCustomSounds();
        _pendingFullSoundSource = null;
        _pendingLowSoundSource = null;
        _fullSoundTextBox.Text = Constants.GetDefaultSoundPath(Constants.FullSoundFileName);
        _lowSoundTextBox.Text = Constants.GetDefaultSoundPath(Constants.LowSoundFileName);
    }

    private void OnSaveClick(object? sender, EventArgs e)
    {
        var fullPath = _fullSoundTextBox.Text;
        var lowPath = _lowSoundTextBox.Text;

        try
        {
            if (_pendingFullSoundSource is not null)
            {
                fullPath = _settingsService.ImportCustomSound(_pendingFullSoundSource);
            }

            if (_pendingLowSoundSource is not null)
            {
                lowPath = _settingsService.ImportCustomSound(_pendingLowSoundSource);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Failed to Copy Sound File", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        if (!File.Exists(fullPath))
        {
            fullPath = Constants.GetDefaultSoundPath(Constants.FullSoundFileName);
        }

        if (!File.Exists(lowPath))
        {
            lowPath = Constants.GetDefaultSoundPath(Constants.LowSoundFileName);
        }

        ResultSettings = new AppSettings
        {
            MinPercent = _minTrackBar.Value,
            MaxPercent = _maxTrackBar.Value,
            SoundEnabled = _soundEnabledCheckBox.Checked,
            FullSoundPath = fullPath,
            LowSoundPath = lowPath,
            ClearTempOnStartup = _clearTempCheckBox.Checked
        };

        _settingsService.Save(ResultSettings);
        DialogResult = DialogResult.OK;
        Close();
    }
}
