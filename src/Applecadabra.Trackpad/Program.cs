using Applecadabra.Core;
using Applecadabra.TrayCommon;

namespace Applecadabra.Trackpad;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // Single instance per user session; second launch focuses the first.
        using var mutex = new Mutex(true, "Applecadabra.Trackpad.SingleInstance", out bool isNew);
        if (!isNew) { TrayApp.FocusExisting("Magic Trackpad"); return; }
        if (args.Contains("-CreateAutoStart")) { AutoStart.Create("Trackpad"); return; }
        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApp(DeviceFamily.Trackpad, "Magic Trackpad"));
    }
}
