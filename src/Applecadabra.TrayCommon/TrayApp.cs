using Applecadabra.Core;
using Microsoft.Win32;

namespace Applecadabra.TrayCommon;

/// <summary>Shared tray-app shell for the three per-device apps: tray icon +
/// context menu, settings window with device tabs, battery alerts.
/// Device I/O arrives from the kernel filter driver via the raw PDO
/// interface (see drivers/); until hardware is attached the UI runs in
/// "no device" state with the full settings surface available.</summary>
public sealed class TrayApp : ApplicationContext
{
    private readonly DeviceFamily _family;
    private readonly string _label;
    private readonly NotifyIcon _tray;
    private readonly ISettingsStore _store = new JsonSettingsStore();
    private readonly GlobalSettings _global;
    private SettingsForm? _settings;

    public TrayApp(DeviceFamily family, string label)
    {
        _family = family; _label = label;
        _global = _store.LoadGlobal();
        var menu = new ContextMenuStrip();
        menu.Items.Add($"Open {_label} settings…", null, (_, _) => ShowSettings());
        menu.Items.Add("Pair a device…", null, (_, _) => ShowPairing());
        menu.Items.Add("Restart device driver", null, (_, _) => ServiceClient.RestartDriver(_family));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("About Applecadabra", null, (_, _) => ShowAbout());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());
        _tray = new NotifyIcon
        {
            Text = $"Applecadabra — {_label}",
            Icon = SystemIcons.Application,
            ContextMenuStrip = menu,
            Visible = true
        };
        _tray.DoubleClick += (_, _) => ShowSettings();
        if (!_global.StartMinimizedToTray) ShowSettings();
    }

    private void ShowSettings()
    {
        _settings ??= new SettingsForm(_family, _label, _store, _global);
        _settings.Show();
        _settings.BringToFront();
    }

    private void ShowPairing()
    {
        using var dlg = new PairingForm(_family, _label);
        dlg.ShowDialog();
    }

    private void ShowAbout() => MessageBox.Show(
        "Applecadabra — free and open source.\n" +
        "Magic Mouse, Magic Trackpad and Magic Keyboard on Windows,\n" +
        "with macOS-style gestures, smooth scrolling and key remapping.",
        "About Applecadabra", MessageBoxButtons.OK, MessageBoxIcon.Information);

    public void NotifyBattery(string deviceName, BatteryPolicy.Alert alert, int percent)
    {
        if (alert == BatteryPolicy.Alert.None) return;
        string text = alert switch
        {
            BatteryPolicy.Alert.ReplaceBatteries => $"{deviceName}: batteries are nearly empty — time to replace them.",
            BatteryPolicy.Alert.Critical => $"{deviceName}: battery critical ({percent}%). Please charge soon.",
            BatteryPolicy.Alert.Low => $"{deviceName}: battery low ({percent}%).",
            BatteryPolicy.Alert.Full => $"{deviceName}: fully charged.",
            _ => ""
        };
        _tray.ShowBalloonTip(8000, "Applecadabra", text, ToolTipIcon.Info);
    }

    public static void FocusExisting(string label) =>
        MessageBox.Show($"Applecadabra {label} is already running — look for its icon near the clock.",
            "Applecadabra", MessageBoxButtons.OK, MessageBoxIcon.Information);

    protected override void Dispose(bool disposing)
    {
        if (disposing) _tray.Dispose();
        base.Dispose(disposing);
    }
}

public static class AutoStart
{
    /// <summary>HKCU Run entry per app (design choice; see docs/UNKNOWNS.md).</summary>
    public static void Create(string appName)
    {
        using var key = Registry.CurrentUser.CreateSubKey(
            @"Software\Microsoft\Windows\CurrentVersion\Run");
        key.SetValue($"Applecadabra{appName}", $"\"{Application.ExecutablePath}\"");
    }
}

/// <summary>Talks to the elevated Applecadabra service over a named pipe for
/// operations that need admin rights (driver install/restart, pairing).</summary>
public static class ServiceClient
{
    public const string PipeName = "Applecadabra.Service";
    public static bool RestartDriver(DeviceFamily family) => Send($"restart-driver {family}");
    public static bool InstallDriver(DeviceFamily family) => Send($"install-driver {family}");
    public static bool PairDevice(string mac, DeviceFamily family) => Send($"pair {mac} {family}");

    private static bool Send(string command)
    {
        try
        {
            using var pipe = new System.IO.Pipes.NamedPipeClientStream(".", PipeName,
                System.IO.Pipes.PipeDirection.InOut);
            pipe.Connect(2000);
            using var w = new StreamWriter(pipe) { AutoFlush = true };
            using var r = new StreamReader(pipe);
            w.WriteLine(command);
            return r.ReadLine()?.StartsWith("OK") == true;
        }
        catch { return false; }
    }
}
