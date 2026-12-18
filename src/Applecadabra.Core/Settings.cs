using System.Text.Json;
using System.Text.Json.Serialization;

namespace Applecadabra.Core;

public enum SettingsBackend { IniFiles, Registry }
public enum ThemeMode { FollowSystem, ForceLight, ForceDark }
public enum DragLockMode { Off, Short, Permanent }
public enum ScrollMode { SmoothPixel, LineBased }

/// <summary>Suite-wide (global) preferences shared by all three tray apps.</summary>
public sealed class GlobalSettings
{
    public bool LoadAtStartup { get; set; } = true;
    public bool StartMinimizedToTray { get; set; } = true;
    public bool ShowSplash { get; set; } = true;
    public bool ShowToolTips { get; set; } = true;
    public bool ShowAdvancedSettings { get; set; }
    public ThemeMode Theme { get; set; } = ThemeMode.FollowSystem;
    public string Language { get; set; } = "en-US";
    public SettingsBackend Backend { get; set; } = SettingsBackend.Registry;
    public bool AutoRestartOnException { get; set; } = true;
    public bool AutoRestartOnWake { get; set; }
    public int ProcessPriority { get; set; } // 0 normal .. 4 realtime
    public bool CreateDesktopShortcuts { get; set; }
    public bool CheckForUpdates { get; set; } = true;
    public string UpdateChannel { get; set; } = "Stable";
}

/// <summary>Per-device settings. Defaults are Applecadabra design choices —
/// the reference product's defaults were not observable (see docs/UNKNOWNS.md).</summary>
public sealed class DeviceSettings
{
    public string Serial { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public DeviceFamily Family { get; set; }
    public string Color { get; set; } = "Silver";

    // Buttons / zones (mouse + trackpad)
    public int ButtonCount { get; set; } = 2;               // 0..3 (trackpad bottom row), 1..3 mouse
    public double PrimarySplit { get; set; } = 0.5;         // fraction of width
    public double MiddleSplit { get; set; } = 0.5;
    public bool LockButtonWidths { get; set; }
    public bool EqualButtonWidths { get; set; }
    public bool SwapPrimarySecondary { get; set; }
    public bool LeftHanded { get; set; }
    public bool AllowSimultaneousPrimarySecondary { get; set; }
    public string MiddleClickTrigger { get; set; } = "MiddleZone"; // MiddleZone|WideTwoFinger|AnyTwoFinger|AnyThreeFinger
    public double MinTwoFingerSpread { get; set; } = 0.25;
    public bool[] IgnoreRealClicks { get; set; } = new bool[3];

    // Tap to click
    public bool TapToClick { get; set; } = true;
    public bool SwapOneTwoFingerTap { get; set; }
    public double TapSensitivity { get; set; } = 1.0;
    public double TapBottomIgnoreFraction { get; set; }
    public bool TapIgnoreAboveLogo { get; set; }

    // Scrolling
    public ScrollMode ScrollMode { get; set; } = ScrollMode.SmoothPixel;
    public bool InverseVerticalScroll { get; set; }
    public bool InverseHorizontalScroll { get; set; }
    public double ScrollSpeed { get; set; } = 1.0;
    public double ScrollSensitivity { get; set; } = 1.0;
    public int ScrollFingers { get; set; } = 1;             // 1, 2, or 0 = either
    public bool OrthogonalScrollOnly { get; set; }
    public bool DisableHorizontalScroll { get; set; }
    public double ScrollStartOffset { get; set; }
    public bool StopScrollWhileMoving { get; set; }
    public double MaxScrollDistance { get; set; } = 1.0;

    // Gestures / dragging
    public double SwipeSensitivity { get; set; } = 1.0;
    public bool SwapSwipeDirection { get; set; }
    public DragLockMode DragLock { get; set; } = DragLockMode.Off;
    public bool ThreeFingerDrag { get; set; }               // trackpad
    public bool DoubleTapHoldDrag { get; set; } = true;     // mouse

    // Pointer
    public double PointerSpeedScale { get; set; } = 1.0;
    public double MovementStartOffset { get; set; }
    public bool LiftDetection { get; set; } = true;

    // Trackpad extras
    public int HapticStrength { get; set; } = 1;            // 0 light 1 medium 2 heavy
    public bool SilentClicking { get; set; }
    public double IgnoreLeftFraction { get; set; }
    public double IgnoreRightFraction { get; set; }
    public double IgnoreBottomFraction { get; set; }
    public bool IgnoreAllTouches { get; set; }
    public int RotationDegrees { get; set; }                // 0, 90, 180, 270

    // Battery / power
    public int LowBatteryAlertPercent { get; set; } = 10;
    public int CriticalBatteryAlertPercent { get; set; } = 2;
    public bool FullBatteryAlert { get; set; }
    public bool SuspendOnSleep { get; set; } = true;
    public bool SuspendOnSignOut { get; set; }
    public bool SuspendOnDisplayOff { get; set; }
    public bool SuspendOnBatteryPower { get; set; }
    public int KeepAliveIntervalMs { get; set; }            // 0 = off

    // Driver behaviour
    public bool BluetoothFastReconnect { get; set; } = true;
    public bool BluetoothSmoothScrolling { get; set; } = true;
    public bool AlwaysSendSettingsOnInit { get; set; } = true;
    public bool AutoRestartDriverOnWake { get; set; }

    [JsonIgnore] public GestureMap Gestures { get; set; } = new();
    public Dictionary<string, string> GestureBindings { get; set; } = new();

    public void SyncGestureBindings()
    {
        GestureBindings = Gestures.Bindings.ToDictionary(kv => kv.Key.ToString(), kv => kv.Value.ToString());
    }
    public void RestoreGestureBindings()
    {
        Gestures = Family == DeviceFamily.Trackpad ? GestureMap.TrackpadDefaults() : GestureMap.MouseDefaults();
        foreach (var (k, v) in GestureBindings)
            if (Enum.TryParse<GestureTrigger>(k, out var t) && Enum.TryParse<InputAction>(v, out var a))
                Gestures.Bind(t, a);
    }
}

/// <summary>Settings persistence. Two backends by design: JSON files under
/// %LocalAppData%\Applecadabra (portable, diffable) or the Windows registry
/// (HKCU\Software\Applecadabra). Switching backends does not migrate data.</summary>
public interface ISettingsStore
{
    GlobalSettings LoadGlobal();
    void SaveGlobal(GlobalSettings s);
    DeviceSettings? LoadDevice(string serial);
    void SaveDevice(DeviceSettings s);
    IReadOnlyList<string> ListDeviceSerials();
}

public sealed class JsonSettingsStore : ISettingsStore
{
    private readonly string _root;
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    public JsonSettingsStore(string? root = null) =>
        _root = root ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Applecadabra");

    private string GlobalPath => Path.Combine(_root, "global.json");
    private string DevicePath(string serial) =>
        Path.Combine(_root, "devices", string.Concat(serial.Select(c =>
            char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '_')) + ".json");

    public GlobalSettings LoadGlobal() => Read<GlobalSettings>(GlobalPath) ?? new();
    public void SaveGlobal(GlobalSettings s) => Write(GlobalPath, s);
    public DeviceSettings? LoadDevice(string serial)
    {
        var d = Read<DeviceSettings>(DevicePath(serial));
        d?.RestoreGestureBindings();
        return d;
    }
    public void SaveDevice(DeviceSettings s) { s.SyncGestureBindings(); Write(DevicePath(s.Serial), s); }
    public IReadOnlyList<string> ListDeviceSerials()
    {
        var dir = Path.Combine(_root, "devices");
        return Directory.Exists(dir)
            ? Directory.GetFiles(dir, "*.json").Select(Path.GetFileNameWithoutExtension).Cast<string>().ToList()
            : Array.Empty<string>();
    }
    private static T? Read<T>(string path) where T : class =>
        File.Exists(path) ? JsonSerializer.Deserialize<T>(File.ReadAllText(path), Json) : null;
    private static void Write<T>(string path, T value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(value, Json));
    }
}
