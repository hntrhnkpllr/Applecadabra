using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using Applecadabra.Core;

namespace Applecadabra.Service;

/// <summary>Elevated helper ("Applecadabra Service"). The tray apps run
/// unelevated; anything needing admin rights — driver install/restart,
/// Bluetooth pairing by MAC, incompatible-driver removal — is requested
/// over a named pipe and executed here. Also runnable as a CLI:
///   Applecadabra.Service.exe --install | --uninstall
///   Applecadabra.Service.exe --list-drivers [--incompatible]
///   Applecadabra.Service.exe --install-driver=Mouse|Trackpad|Keyboard
///   Applecadabra.Service.exe --uninstall-driver=Mouse|Trackpad|Keyboard [--all]
///   Applecadabra.Service.exe --pair &lt;MAC&gt; Mouse|Trackpad|Keyboard</summary>
internal static class Program
{
    public const string ServiceName = "Applecadabra Service";
    private const string PipeName = "Applecadabra.Service";

    private static int Main(string[] args)
    {
        if (args.Length > 0) return RunCli(args);
        return RunPipeServer();
    }

    private static int RunCli(string[] args)
    {
        switch (args[0])
        {
            case "--install": return Sc($"create \"{ServiceName}\" binPath= \"{Environment.ProcessPath}\" start= auto");
            case "--uninstall":
                Sc($"stop \"{ServiceName}\"");
                return Sc($"delete \"{ServiceName}\"");
            case "--list-drivers":
                return DriverStore.List(incompatibleOnly: args.Contains("--incompatible"));
            case "--install-driver":
                return Enum.TryParse<DeviceFamily>(args.ElementAtOrDefault(1), out var f1)
                    ? DriverStore.Install(f1) : Usage();
            case "--uninstall-driver":
                if (args.Contains("--all"))
                    return Enum.GetValues<DeviceFamily>().Select(DriverStore.Uninstall).Max();
                return Enum.TryParse<DeviceFamily>(args.ElementAtOrDefault(1), out var f2)
                    ? DriverStore.Uninstall(f2) : Usage();
            case "--pair":
                return args.Length >= 3 && Enum.TryParse<DeviceFamily>(args[2], out var f3)
                    ? BluetoothPairing.Pair(args[1], f3) : Usage();
            default: return Usage();
        }
    }

    private static int Usage()
    {
        Console.WriteLine("Applecadabra.Service — see source header for commands.");
        return 2;
    }

    private static int RunPipeServer()
    {
        Log("service starting");
        while (true)
        {
            using var pipe = new NamedPipeServerStream(PipeName, PipeDirection.InOut, 1,
                PipeTransmissionMode.Byte, PipeOptions.None);
            pipe.WaitForConnection();
            using var reader = new StreamReader(pipe);
            using var writer = new StreamWriter(pipe) { AutoFlush = true };
            var line = reader.ReadLine() ?? "";
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            int rc = parts switch
            {
                ["restart-driver", var f] when Enum.TryParse<DeviceFamily>(f, out var fam)
                    => DriverStore.Restart(fam),
                ["install-driver", var f] when Enum.TryParse<DeviceFamily>(f, out var fam)
                    => DriverStore.Install(fam),
                ["pair", var mac, var f] when Enum.TryParse<DeviceFamily>(f, out var fam)
                    => BluetoothPairing.Pair(mac, fam),
                _ => 2
            };
            writer.WriteLine(rc == 0 ? "OK" : $"ERR {rc}");
        }
    }

    internal static int Sc(string arguments)
    {
        using var p = Process.Start(new ProcessStartInfo("sc.exe", arguments)
            { UseShellExecute = false, CreateNoWindow = true });
        p!.WaitForExit();
        return p.ExitCode;
    }

    internal static void Log(string message)
    {
        try
        {
            var dir = Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.CommonApplicationData), "Applecadabra");
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "service.log"),
                $"{DateTimeOffset.Now:u} {message}{Environment.NewLine}");
        }
        catch { /* logging must never take the service down */ }
    }
}

internal static class DriverStore
{
    // Known conflicting third-party stacks (public knowledge): another
    // precision-touchpad driver for Apple trackpads, and vendor suites
    // that grab HID devices.
    private static readonly string[] IncompatibleMarkers =
        { "mac-precision-touchpad", "AmtPtpDevice", "Logi", "Alienware", "HP Display" };

    [DllImport("newdev.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool DiInstallDriver(IntPtr hwnd, string infPath, uint flags, out bool rebootRequired);
    [DllImport("newdev.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool DiUninstallDriver(IntPtr hwnd, string infPath, uint flags, out bool rebootRequired);

    // Installer layout: {app}\Service\Applecadabra.Service.exe with driver
    // packages in {app}\drivers\<Family>\ — one level up from the service.
    private static string InfPath(DeviceFamily f) => Path.GetFullPath(Path.Combine(
        AppContext.BaseDirectory, "..", "drivers", f.ToString(), $"Applecadabra{f}.inf"));

    public static int Install(DeviceFamily f)
    {
        bool ok = DiInstallDriver(IntPtr.Zero, InfPath(f), 0, out bool reboot);
        Program.Log($"install-driver {f}: ok={ok} reboot={reboot}");
        return ok ? 0 : Marshal.GetLastWin32Error();
    }

    public static int Uninstall(DeviceFamily f)
    {
        bool ok = DiUninstallDriver(IntPtr.Zero, InfPath(f), 0, out bool reboot);
        Program.Log($"uninstall-driver {f}: ok={ok} reboot={reboot}");
        return ok ? 0 : Marshal.GetLastWin32Error();
    }

    public static int Restart(DeviceFamily f)
    {
        // TODO(hardware): disable/enable the device node via SetupAPI
        // (CM_Disable_DevNode / CM_Enable_DevNode) instead of reinstall.
        int rc = Uninstall(f);
        return rc == 0 ? Install(f) : rc;
    }

    public static int List(bool incompatibleOnly)
    {
        using var p = Process.Start(new ProcessStartInfo("pnputil.exe", "/enum-drivers")
            { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true });
        var output = p!.StandardOutput.ReadToEnd();
        p.WaitForExit();
        foreach (var block in output.Split("\n\n", StringSplitOptions.RemoveEmptyEntries))
        {
            bool incompatible = IncompatibleMarkers.Any(m =>
                block.Contains(m, StringComparison.OrdinalIgnoreCase));
            bool ours = block.Contains("Applecadabra", StringComparison.OrdinalIgnoreCase);
            if (incompatibleOnly ? incompatible : ours || incompatible)
                Console.WriteLine(block.Trim() + "\n");
        }
        return 0;
    }
}

internal static class BluetoothPairing
{
    /// <summary>Pair by MAC via WinRT custom pairing.
    /// TODO(hardware): implement with Windows.Devices.Enumeration
    /// DeviceInformationCustomPairing (ConfirmOnly / ProvidePin "0000" /
    /// ConfirmPinMatch), watcher-based discovery, already-paired handling.
    /// Requires the Windows SDK projection (net8.0-windows10.0.19041.0).</summary>
    public static int Pair(string mac, DeviceFamily family)
    {
        if (!IsValidMac(mac))
        {
            Console.Error.WriteLine("No valid MAC address provided.");
            return 2;
        }
        Program.Log($"pair requested {mac} {family} (not yet implemented)");
        Console.Error.WriteLine("Pairing is not implemented yet — pair from Windows Bluetooth settings for now.");
        return 3;
    }

    public static bool IsValidMac(string mac)
    {
        var hex = mac.Replace(":", "").Replace("-", "");
        return hex.Length == 12 && hex.All(Uri.IsHexDigit);
    }
}
