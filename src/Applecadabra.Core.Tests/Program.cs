using Applecadabra.Core;

int failures = 0;
void Check(bool cond, string name)
{
    Console.WriteLine($"{(cond ? "PASS" : "FAIL")} {name}");
    if (!cond) failures++;
}

// Catalog completeness
Check(DeviceCatalog.All.Count == 15, "catalog has 15 models");
Check(DeviceCatalog.FindByBluetoothPid(0x0269)?.Family == DeviceFamily.Mouse, "mouse 2015 BT pid");
Check(DeviceCatalog.FindByUsbPid(0x0324)?.Family == DeviceFamily.Trackpad, "trackpad 2024 USB pid");
Check(DeviceCatalog.FindByBluetoothPid(0x029F)?.HasTouchId == true, "keyboard TouchID+numeric");
Check(DeviceCatalog.HardwareIds(DeviceCatalog.All[1]).Any(h => h.Contains("MI_01")), "hardware ids include MI_01");

// Button zones
var s = new DeviceSettings { ButtonCount = 3, PrimarySplit = 0.4, MiddleSplit = 0.6 };
Check(ButtonZones.Resolve(0.2, s) == 0, "zone primary");
Check(ButtonZones.Resolve(0.5, s) == 1, "zone middle");
Check(ButtonZones.Resolve(0.9, s) == 2, "zone secondary");
s.LeftHanded = true;
Check(ButtonZones.Resolve(0.2, s) == 2, "left-handed swap");

// Scroll smoother glides then stops
var scroll = new ScrollSmoother();
scroll.AddDelta(0, 0.1, new DeviceSettings());
int total = 0;
for (int i = 0; i < 600 && scroll.IsGliding; i++) total += scroll.Tick(1.0 / 60).dy;
Check(total > 0, "scroll emits pixels");
Check(!scroll.IsGliding, "scroll decays to stop");

// Gesture classification
var tap = GestureClassifier.Classify(2, 0.001, 0.001, 120, new DeviceSettings(), false);
Check(tap.Trigger == GestureTrigger.TwoFingerTap && tap.IsTap, "two-finger tap");
var swipe = GestureClassifier.Classify(2, 0.3, 0.01, 200, new DeviceSettings(), false);
Check(swipe.Trigger == GestureTrigger.SwipeRight, "swipe right");

// State machines
var dev = new DeviceStateMachine();
Check(dev.Fire(DeviceEvent.Detected) && dev.State == DeviceState.Found, "device found");
dev.Fire(DeviceEvent.DriverCheckMissing);
dev.Fire(DeviceEvent.InstallStarted);
Check(dev.Fire(DeviceEvent.InstallSucceeded) && dev.State == DeviceState.Active, "device active");
dev.Fire(DeviceEvent.SuspendRequested);
Check(dev.Fire(DeviceEvent.WakeGesture) && dev.State == DeviceState.Active, "device wake");
Check(!dev.Fire(DeviceEvent.InstallSucceeded), "invalid transition rejected");

var pair = new PairingStateMachine();
pair.Fire(PairingEvent.StartPairing);
pair.Fire(PairingEvent.PairingModeDetected);
pair.Fire(PairingEvent.PairingSucceeded);
Check(pair.Fire(PairingEvent.DriverBound) && pair.State == PairingState.Ready, "pairing ready");

// Keyboard map
var kb = new KeyboardMap { Preset = ModifierPreset.MacLike };
Check(kb.Resolve(KeyId.Command).VirtualKey == "LWIN", "command -> win (mac-like)");
Check(kb.Resolve(KeyId.F13).VirtualKey == "PRINTSCREEN", "F13 print screen");
kb.FnLock = true;
Check(kb.Resolve(KeyId.F7).VirtualKey == "F7", "fn-lock F7");
kb.FnLock = false;
Check(kb.Resolve(KeyId.F7).VirtualKey == "MEDIA_PREV", "icon row F7");

// Settings round-trip
var dir = Directory.CreateTempSubdirectory().FullName;
var store = new JsonSettingsStore(dir);
var ds = new DeviceSettings { Serial = "TEST123", Family = DeviceFamily.Mouse, Gestures = GestureMap.MouseDefaults() };
ds.Gestures.Bind(GestureTrigger.ThreeFingerTap, InputAction.TaskView);
store.SaveDevice(ds);
var loaded = store.LoadDevice("TEST123");
Check(loaded is not null && loaded.Gestures.Resolve(GestureTrigger.ThreeFingerTap) == InputAction.TaskView,
    "settings + gesture bindings round-trip");

// Battery policy
Check(BatteryPolicy.Evaluate(1, false, true, new DeviceSettings()) == BatteryPolicy.Alert.Critical, "battery critical");
Check(BatteryPolicy.Evaluate(1, false, false, new DeviceSettings()) == BatteryPolicy.Alert.ReplaceBatteries, "AA replace");

// Display names: no raw enum words reach the settings UI
Check(DisplayNames.For(GestureTrigger.OneFingerTap) == "One-finger tap", "display one-finger tap");
Check(DisplayNames.For(GestureTrigger.FourFingerSwipeUp) == "Four-finger swipe up", "display four-finger swipe");
Check(DisplayNames.For(GestureTrigger.ZonePrimary) == "Primary button zone", "display zone");
Check(DisplayNames.For(InputAction.PrimaryClick) == "Primary (left) click", "display primary click");
Check(DisplayNames.For(InputAction.SwitchDesktopLeft) == "Switch desktop left", "display switch desktop");
Check(DisplayNames.For(ModifierPreset.MacLike) == "Mac-like", "display preset");
Check(Enum.GetValues<GestureTrigger>().All(t => !DisplayNames.For(t).Any(char.IsUpper) ||
        DisplayNames.For(t).Skip(1).All(c => !char.IsUpper(c))), "display triggers have no CamelCase");
Check(Enum.GetValues<InputAction>().All(a => DisplayNames.For(a).Length > 0), "display actions non-empty");

Console.WriteLine(failures == 0 ? "ALL TESTS PASSED" : $"{failures} FAILURES");
return failures;
