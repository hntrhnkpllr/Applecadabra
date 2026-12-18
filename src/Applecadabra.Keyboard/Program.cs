using Applecadabra.Core;
using Applecadabra.TrayCommon;

namespace Applecadabra.Keyboard;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // Single instance per user session; second launch focuses the first.
        using var mutex = new Mutex(true, "Applecadabra.Keyboard.SingleInstance", out bool isNew);
        if (!isNew) { TrayApp.FocusExisting("Magic Keyboard"); return; }
        if (args.Contains("-CreateAutoStart")) { AutoStart.Create("Keyboard"); return; }
        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApp(DeviceFamily.Keyboard, "Magic Keyboard"));
    }
}
