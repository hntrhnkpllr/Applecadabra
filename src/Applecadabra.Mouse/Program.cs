using Applecadabra.Core;
using Applecadabra.TrayCommon;

namespace Applecadabra.Mouse;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // Single instance per user session; second launch focuses the first.
        using var mutex = new Mutex(true, "Applecadabra.Mouse.SingleInstance", out bool isNew);
        if (!isNew) { TrayApp.FocusExisting("Magic Mouse"); return; }
        if (args.Contains("-CreateAutoStart")) { AutoStart.Create("Mouse"); return; }
        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApp(DeviceFamily.Mouse, "Magic Mouse"));
    }
}
