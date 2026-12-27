using System.Text.Json.Serialization;

namespace BatteryLife.Core;

public sealed class AppSettings
{
    public int MinPercent { get; set; } = Constants.DefaultMinPercent;
    public int MaxPercent { get; set; } = Constants.DefaultMaxPercent;
    public bool SoundEnabled { get; set; } = Constants.DefaultSoundEnabled;
    public string FullSoundPath { get; set; } = Constants.GetDefaultSoundPath(Constants.FullSoundFileName);
    public string LowSoundPath { get; set; } = Constants.GetDefaultSoundPath(Constants.LowSoundFileName);
    public bool ClearTempOnStartup { get; set; } = Constants.DefaultClearTempOnStartup;

    public void Normalize()
    {
        MinPercent = Math.Clamp(MinPercent, 0, 100);
        MaxPercent = Math.Clamp(MaxPercent, 0, 100);

        if (string.IsNullOrWhiteSpace(FullSoundPath))
        {
            FullSoundPath = Constants.GetDefaultSoundPath(Constants.FullSoundFileName);
        }

        if (string.IsNullOrWhiteSpace(LowSoundPath))
        {
            LowSoundPath = Constants.GetDefaultSoundPath(Constants.LowSoundFileName);
        }
    }

    public AppSettings Clone() => new()
    {
        MinPercent = MinPercent,
        MaxPercent = MaxPercent,
        SoundEnabled = SoundEnabled,
        FullSoundPath = FullSoundPath,
        LowSoundPath = LowSoundPath,
        ClearTempOnStartup = ClearTempOnStartup
    };
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(AppSettings))]
internal partial class AppSettingsJsonContext : JsonSerializerContext;
