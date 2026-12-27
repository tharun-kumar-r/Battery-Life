using BatteryLife.Core;
using BatteryLife.Native;
using BatteryLife.UI;

namespace BatteryLife;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        using var singleInstanceMutex = new Mutex(initiallyOwned: true, Constants.SingleInstanceMutexName, out var isFirstInstance);
        if (!isFirstInstance)
        {
            return;
        }

        NativeMethods.TryEnableEfficiencyMode();

        ApplicationConfiguration.Initialize();

        var launchedAtStartup = args.Any(arg =>
            string.Equals(arg, "--startup", StringComparison.OrdinalIgnoreCase));

        using var context = new TrayApplicationContext(launchedAtStartup);
        Application.Run(context);
    }
}
