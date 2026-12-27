namespace BatteryLife.Services;

/// <summary>
/// Asynchronously clears unlocked temporary files and empty folders using lazy enumeration
/// to avoid blocking startup or allocating large path arrays.
/// </summary>
internal static class TempCleanupService
{
    public static Task CleanAsync(CancellationToken cancellationToken)
    {
        return Task.Run(() => CleanDirectory(Path.GetTempPath(), cancellationToken), cancellationToken);
    }

    private static void CleanDirectory(string rootPath, CancellationToken cancellationToken)
    {
        try
        {
            foreach (var file in Directory.EnumerateFiles(rootPath))
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    return;
                }

                try
                {
                    File.Delete(file);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // Skip locked or protected files silently.
                }
            }

            foreach (var directory in Directory.EnumerateDirectories(rootPath))
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    return;
                }

                try
                {
                    if (!Directory.EnumerateFileSystemEntries(directory).Any())
                    {
                        Directory.Delete(directory, recursive: false);
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // Skip locked or protected folders silently.
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Ignore top-level directory access issues.
        }
    }
}
