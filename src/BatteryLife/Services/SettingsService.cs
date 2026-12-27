using System.Text.Json;
using BatteryLife.Core;

namespace BatteryLife.Services;

internal sealed class SettingsService
{
    private static readonly string[] DefaultSoundExceptions =
    [
        Constants.FullSoundFileName,
        Constants.LowSoundFileName
    ];

    public AppSettings Load()
    {
        try
        {
            if (File.Exists(Constants.SettingsFilePath))
            {
                var json = File.ReadAllText(Constants.SettingsFilePath);
                var loaded = JsonSerializer.Deserialize(json, AppSettingsJsonContext.Default.AppSettings);
                if (loaded is not null)
                {
                    loaded.Normalize();
                    return loaded;
                }
            }
        }
        catch
        {
            // Fall back to defaults if the file is corrupted or unreadable.
        }

        var defaults = new AppSettings();
        defaults.Normalize();
        return defaults;
    }

    public void Save(AppSettings settings)
    {
        settings.Normalize();

        Directory.CreateDirectory(Constants.AppDataDirectory);

        var json = JsonSerializer.Serialize(settings, AppSettingsJsonContext.Default.AppSettings);
        var tempPath = Constants.SettingsFilePath + ".tmp";

        File.WriteAllText(tempPath, json);
        File.Move(tempPath, Constants.SettingsFilePath, overwrite: true);
    }

    public string ImportCustomSound(string sourceFilePath)
    {
        Directory.CreateDirectory(Constants.CustomSoundDirectory);

        var destinationPath = Path.Combine(Constants.CustomSoundDirectory, Path.GetFileName(sourceFilePath));
        if (!string.Equals(Path.GetFullPath(sourceFilePath), Path.GetFullPath(destinationPath), StringComparison.OrdinalIgnoreCase))
        {
            File.Copy(sourceFilePath, destinationPath, overwrite: true);
        }

        return destinationPath;
    }

    public void ResetCustomSounds()
    {
        if (!Directory.Exists(Constants.CustomSoundDirectory))
        {
            return;
        }

        foreach (var file in Directory.EnumerateFiles(Constants.CustomSoundDirectory))
        {
            var fileName = Path.GetFileName(file);
            if (DefaultSoundExceptions.Contains(fileName, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            try
            {
                File.Delete(file);
            }
            catch
            {
                // Ignore files locked by another process.
            }
        }
    }
}
