using System.Reflection;

namespace BatteryLife.Services;

/// <summary>
/// Loads embedded assets on demand directly from manifest streams (no .resx overhead).
/// </summary>
internal static class AssetLoader
{
    private static readonly Assembly ResourceAssembly = typeof(AssetLoader).Assembly;

    public static Icon LoadIcon(string resourceName)
    {
        using var stream = OpenStream($"Assets.{resourceName}");
        return new Icon(stream);
    }

    public static Bitmap LoadBitmap(string resourceName)
    {
        using var stream = OpenStream($"Assets.{resourceName}");
        // Copy into a standalone Bitmap so the underlying stream can be closed immediately.
        using var temp = new Bitmap(stream);
        return new Bitmap(temp);
    }

    public static Stream? OpenSoundStream(string fileName)
    {
        return ResourceAssembly.GetManifestResourceStream($"BatteryLife.Sound.{fileName}");
    }

    private static Stream OpenStream(string logicalSuffix)
    {
        return ResourceAssembly.GetManifestResourceStream($"BatteryLife.{logicalSuffix}")
            ?? throw new InvalidOperationException($"Embedded asset not found: {logicalSuffix}");
    }
}
