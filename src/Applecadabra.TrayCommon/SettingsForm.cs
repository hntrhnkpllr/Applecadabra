using Applecadabra.Core;

namespace Applecadabra.TrayCommon;

/// <summary>Settings window: one tab per known device of this family plus a
/// General tab. Controls map 1:1 onto DeviceSettings fields; every change
/// saves immediately. Original layout and wording.</summary>
public sealed class SettingsForm : Form
{
    private readonly DeviceFamily _family;
    private readonly ISettingsStore _store;
    private readonly GlobalSettings _global;

    public SettingsForm(DeviceFamily family, string label, ISettingsStore store, GlobalSettings global)
    {
        _family = family; _store = store; _global = global;
        Text = $"Applecadabra — {label}";
        Size = new Size(720, 560);
        MinimumSize = new Size(640, 480);

        var tabs = new TabControl { Dock = DockStyle.Fill };
        var serials = store.ListDeviceSerials();
        if (serials.Count == 0)
        {
            var page = new TabPage(label);
            page.Controls.Add(new Label
            {
                Text = $"No {label} found yet.\n\nTurn the device on and pair it over Bluetooth,\n" +
                       "or plug it in with a USB cable. It will appear here as its own tab.",
                Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter
            });
            // Still expose the full control surface against a template device
            // so new devices inherit these defaults.
            var template = new DeviceSettings
            {
                Serial = "default", Family = family,
                Gestures = family == DeviceFamily.Trackpad
                    ? GestureMap.TrackpadDefaults() : GestureMap.MouseDefaults()
            };
            page.Controls.Add(BuildDevicePanel(template));
            tabs.TabPages.Add(page);
        }
        foreach (var serial in serials)
        {
            var device = store.LoadDevice(serial);
            if (device is null || device.Family != family) continue;
            var page = new TabPage(string.IsNullOrEmpty(device.DisplayName) ? serial : device.DisplayName);
            page.Controls.Add(BuildDevicePanel(device));
            tabs.TabPages.Add(page);
        }
        tabs.TabPages.Add(BuildGeneralTab());
        Controls.Add(tabs);
    }

    private TabPage BuildGeneralTab()
    {
        var page = new TabPage("General");
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, AutoScroll = true };
        flow.Controls.Add(Check("Start Applecadabra when I sign in", _global.LoadAtStartup,
            v => { _global.LoadAtStartup = v; SaveGlobal(); }));
        flow.Controls.Add(Check("Start hidden in the tray", _global.StartMinimizedToTray,
            v => { _global.StartMinimizedToTray = v; SaveGlobal(); }));
        flow.Controls.Add(Check("Show the welcome splash", _global.ShowSplash,
            v => { _global.ShowSplash = v; SaveGlobal(); }));
        flow.Controls.Add(Check("Show advanced settings", _global.ShowAdvancedSettings,
            v => { _global.ShowAdvancedSettings = v; SaveGlobal(); }));
        flow.Controls.Add(Check("Check for updates", _global.CheckForUpdates,
            v => { _global.CheckForUpdates = v; SaveGlobal(); }));
        var theme = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        theme.Items.AddRange(new object[] { "Match Windows", "Always light", "Always dark" });
        theme.SelectedIndex = (int)_global.Theme;
        theme.SelectedIndexChanged += (_, _) => { _global.Theme = (ThemeMode)theme.SelectedIndex; SaveGlobal(); };
        flow.Controls.Add(new Label { Text = "Theme (applies to all Applecadabra apps):", AutoSize = true });
        flow.Controls.Add(theme);
        page.Controls.Add(flow);
        return page;
    }

    private Panel BuildDevicePanel(DeviceSettings d)
    {
        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
            AutoScroll = true, WrapContents = false
        };
        void Save() => _store.SaveDevice(d);

        if (_family != DeviceFamily.Keyboard)
        {
            flow.Controls.Add(Header("Buttons"));
            flow.Controls.Add(Slider("Buttons on the surface", d.ButtonCount, 1, 3,
                v => { d.ButtonCount = v; Save(); }));
            flow.Controls.Add(Slider("Primary/middle split %", (int)(d.PrimarySplit * 100), 10, 90,
                v => { d.PrimarySplit = v / 100.0; Save(); }));
            flow.Controls.Add(Check("Left-handed (swap primary and secondary)", d.LeftHanded,
                v => { d.LeftHanded = v; Save(); }));
            flow.Controls.Add(Check("Allow primary + secondary click together", d.AllowSimultaneousPrimarySecondary,
                v => { d.AllowSimultaneousPrimarySecondary = v; Save(); }));

            flow.Controls.Add(Header("Tap to click"));
            flow.Controls.Add(Check("Tap instead of clicking", d.TapToClick, v => { d.TapToClick = v; Save(); }));
            flow.Controls.Add(Check("Swap one- and two-finger taps", d.SwapOneTwoFingerTap,
                v => { d.SwapOneTwoFingerTap = v; Save(); }));

            flow.Controls.Add(Header("Scrolling"));
            flow.Controls.Add(Check("Smooth pixel scrolling", d.ScrollMode == ScrollMode.SmoothPixel,
                v => { d.ScrollMode = v ? ScrollMode.SmoothPixel : ScrollMode.LineBased; Save(); }));
            flow.Controls.Add(Check("Natural direction (content follows fingers)", d.InverseVerticalScroll,
                v => { d.InverseVerticalScroll = v; Save(); }));
            flow.Controls.Add(Slider("Scroll speed %", (int)(d.ScrollSpeed * 100), 10, 300,
                v => { d.ScrollSpeed = v / 100.0; Save(); }));
            flow.Controls.Add(Check("Lock scrolling to one axis at a time", d.OrthogonalScrollOnly,
                v => { d.OrthogonalScrollOnly = v; Save(); }));

            flow.Controls.Add(Header("Gestures"));
            foreach (var (trigger, action) in d.Gestures.Bindings.ToList())
            {
                var actions = Enum.GetValues<InputAction>();
                var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
                combo.Items.AddRange(actions.Select(DisplayNames.For).ToArray<object>());
                combo.SelectedIndex = Array.IndexOf(actions, action);
                var t = trigger;
                combo.SelectedIndexChanged += (_, _) =>
                {
                    d.Gestures.Bind(t, actions[combo.SelectedIndex]);
                    Save();
                };
                flow.Controls.Add(new Label { Text = DisplayNames.For(trigger), AutoSize = true });
                flow.Controls.Add(combo);
            }

            flow.Controls.Add(Header("Dragging"));
            flow.Controls.Add(Check("Double-tap and hold to drag", d.DoubleTapHoldDrag,
                v => { d.DoubleTapHoldDrag = v; Save(); }));
            if (_family == DeviceFamily.Trackpad)
            {
                flow.Controls.Add(Check("Three-finger drag", d.ThreeFingerDrag,
                    v => { d.ThreeFingerDrag = v; Save(); }));
                flow.Controls.Add(Check("Silent clicking", d.SilentClicking,
                    v => { d.SilentClicking = v; Save(); }));
                flow.Controls.Add(Slider("Click feel (0 light, 2 firm)", d.HapticStrength, 0, 2,
                    v => { d.HapticStrength = v; Save(); }));
                flow.Controls.Add(Slider("Rotation (degrees)", d.RotationDegrees, 0, 270,
                    v => { d.RotationDegrees = v / 90 * 90; Save(); }));
            }
        }
        else
        {
            flow.Controls.Add(Header("Keyboard"));
            flow.Controls.Add(new Label
            {
                Text = "Modifier preset and key remapping live in the keyboard map;\n" +
                       "pick a preset, then fine-tune swaps below.",
                AutoSize = true
            });
            var preset = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
            preset.Items.AddRange(Enum.GetValues<ModifierPreset>()
                .Select(DisplayNames.For).ToArray<object>());
            preset.SelectedIndex = (int)ModifierPreset.MacLike;
            flow.Controls.Add(preset);
            flow.Controls.Add(Check("Swap fn and control", false, _ => Save()));
            flow.Controls.Add(Check("Swap option and command", false, _ => Save()));
            flow.Controls.Add(Check("F1–F12 act as function keys (fn-lock)", false, _ => Save()));
            flow.Controls.Add(Check("Turn Num Lock on at startup", true, _ => Save()));
        }

        flow.Controls.Add(Header("Battery & power"));
        flow.Controls.Add(Slider("Warn me at battery %", d.LowBatteryAlertPercent, 1, 50,
            v => { d.LowBatteryAlertPercent = v; Save(); }));
        flow.Controls.Add(Check("Disconnect while the PC sleeps (saves battery)", d.SuspendOnSleep,
            v => { d.SuspendOnSleep = v; Save(); }));
        flow.Controls.Add(Check("Fast Bluetooth reconnect", d.BluetoothFastReconnect,
            v => { d.BluetoothFastReconnect = v; Save(); }));
        flow.Controls.Add(Check("Smooth scrolling over Bluetooth", d.BluetoothSmoothScrolling,
            v => { d.BluetoothSmoothScrolling = v; Save(); }));
        return flow;
    }

    private void SaveGlobal() => _store.SaveGlobal(_global);
    private static Label Header(string text) => new()
    {
        Text = text, AutoSize = true,
        Font = new Font(SystemFonts.DefaultFont, FontStyle.Bold),
        Margin = new Padding(3, 14, 3, 4)
    };
    private static CheckBox Check(string text, bool value, Action<bool> onChange)
    {
        var c = new CheckBox { Text = text, Checked = value, AutoSize = true };
        c.CheckedChanged += (_, _) => onChange(c.Checked);
        return c;
    }
    private static Panel Slider(string label, int value, int min, int max, Action<int> onChange)
    {
        var panel = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
        var track = new TrackBar { Minimum = min, Maximum = max, Value = Math.Clamp(value, min, max), Width = 220 };
        var readout = new Label { Text = track.Value.ToString(), AutoSize = true };
        track.ValueChanged += (_, _) => { readout.Text = track.Value.ToString(); onChange(track.Value); };
        panel.Controls.Add(new Label { Text = label, AutoSize = true });
        panel.Controls.Add(track);
        panel.Controls.Add(readout);
        return panel;
    }
}

/// <summary>Pairing wizard: walks the PairingStateMachine.</summary>
public sealed class PairingForm : Form
{
    private readonly PairingStateMachine _machine = new();
    private readonly Label _status = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };

    public PairingForm(DeviceFamily family, string label)
    {
        Text = $"Pair a {label}";
        Size = new Size(460, 300);
        _status.Text =
            $"1. Switch your {label} off, wait a few seconds, switch it on.\n" +
            "2. A click (mouse/trackpad) or any key (keyboard) wakes it.\n" +
            "3. Press Start pairing below.";
        var start = new Button { Text = "Start pairing", Dock = DockStyle.Bottom, Height = 40 };
        start.Click += (_, _) =>
        {
            _machine.Fire(PairingEvent.StartPairing);
            _status.Text = "Looking for your device in pairing mode…\n" +
                           "(Discovery runs through the Applecadabra service.)";
            // TODO(hardware): WinRT DeviceInformationCustomPairing via service,
            // then Fire(PairingModeDetected/Succeeded/Failed) from its result.
        };
        Controls.Add(_status);
        Controls.Add(start);
    }
}
