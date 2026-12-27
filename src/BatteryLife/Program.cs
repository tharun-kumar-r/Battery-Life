using BatteryLife.Core;
using BatteryLife.Native;
using BatteryLife.UI;

namespace BatteryLife;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var singleInstanceMutex = new Mutex(initiallyOwned: true, Constants.SingleInstanceMutexName, out var isFirstInstance);
        if (!isFirstInstance)
        {
            return;
        }

        NativeMethods.TryEnableEfficiencyMode();

        ApplicationConfiguration.Initialize();

        using var context = new TrayApplicationContext();
        Application.Run(context);
    }
}
