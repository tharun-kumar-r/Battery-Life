namespace BatteryLife.Core;

internal static class Constants
{
    public const string AppName = "Battery Life";
    public const string TrayTooltipPrefix = "Battery Life Monitor";
    public const string SingleInstanceMutexName = @"Local\BatteryLife_SingleInstance_Mutex";

    public const int DefaultMinPercent = 20;
    public const int DefaultMaxPercent = 95;
    public const bool DefaultSoundEnabled = true;
    public const bool DefaultClearTempOnStartup = false;

    public const string FullSoundFileName = "charged.wav";
    public const string LowSoundFileName = "uncharged.wav";

    public static string AppDataDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        AppName);

    public static string CustomSoundDirectory { get; } = Path.Combine(AppDataDirectory, "Sound");

    public static string SettingsFilePath { get; } = Path.Combine(AppDataDirectory, "settings.json");

    public static string LegacyDefaultSoundDirectory { get; } =
        @"C:\Program Files\Battery Life\Sound";

    public static string GetDefaultSoundPath(string fileName)
    {
        var localInstalledPath = Path.Combine(AppContext.BaseDirectory, "Sound", fileName);
        if (File.Exists(localInstalledPath))
        {
            return localInstalledPath;
        }

        return Path.Combine(LegacyDefaultSoundDirectory, fileName);
    }
}
