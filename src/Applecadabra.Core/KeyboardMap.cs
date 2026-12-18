namespace Applecadabra.Core;

public enum ModifierPreset { Native, MacLike, WindowsLike, Japanese }
public enum KeyId
{
    Fn, Control, Option, Command, RightOption, RightCommand, CapsLock,
    Eject, Clear, ForwardDelete, Insert, PrintScreen, ScrollLock, Pause,
    PageUp, PageDown, Home, End, Emoji, Sleep,
    F1,F2,F3,F4,F5,F6,F7,F8,F9,F10,F11,F12,F13,F14,F15,F16,F17,F18,F19,
    JapaneseKana, JapaneseEisu, AltGr, Menu, Copilot
}

/// <summary>What a physical key produces on Windows: a virtual-key name,
/// a modifier role, or a bound action.</summary>
public sealed record KeyOutput(string VirtualKey, InputAction Action = InputAction.None);

/// <summary>Magic Keyboard remapping tables: modifier presets, swaps,
/// F-key behaviour and special keys. Original mapping design.</summary>
public sealed class KeyboardMap
{
    public ModifierPreset Preset { get; set; } = ModifierPreset.MacLike;
    public bool SwapFnControl { get; set; }
    public bool SwapOptionCommand { get; set; }
    public bool SwapControlCommand { get; set; }
    public bool FnLock { get; set; }                 // F-keys act as F1..F12
    public bool ForceNumLockOnStart { get; set; } = true;
    public Dictionary<KeyId, InputAction> SpecialKeyActions { get; } = new()
    {
        [KeyId.Eject] = InputAction.None,
        [KeyId.ForwardDelete] = InputAction.ForwardDelete,
        [KeyId.Insert] = InputAction.ToggleInsert,
        [KeyId.Emoji] = InputAction.OpenEmojiPanel,
        [KeyId.Sleep] = InputAction.Sleep,
    };
    public Dictionary<KeyId, string> LaunchBindings { get; } = new(); // F16..F19 -> app path

    public KeyOutput Resolve(KeyId key)
    {
        // Modifier roles by preset, then user swaps.
        string role = key switch
        {
            KeyId.Fn => "FN",
            KeyId.Control => "CONTROL",
            KeyId.Option => Preset == ModifierPreset.WindowsLike ? "LWIN" : "ALT",
            KeyId.Command => Preset == ModifierPreset.WindowsLike ? "ALT" : "LWIN",
            KeyId.RightOption => Preset == ModifierPreset.Japanese ? "ALTGR" : "RALT",
            KeyId.RightCommand => "RWIN",
            KeyId.AltGr => "ALTGR",
            KeyId.Menu => "APPS",
            KeyId.Copilot => "COPILOT",
            _ => ""
        };
        if (SwapFnControl) role = role switch { "FN" => "CONTROL", "CONTROL" => "FN", _ => role };
        if (SwapOptionCommand) role = role switch { "ALT" => "LWIN", "LWIN" => "ALT", _ => role };
        if (SwapControlCommand) role = role switch { "CONTROL" => "LWIN", "LWIN" => "CONTROL", _ => role };
        if (role.Length > 0) return new KeyOutput(role);

        if (key is >= KeyId.F1 and <= KeyId.F19)
        {
            // Numeric-keypad models: F13/F14/F15 are PrintScreen/ScrollLock/Pause.
            return key switch
            {
                KeyId.F13 => new KeyOutput("PRINTSCREEN"),
                KeyId.F14 => new KeyOutput("SCROLLLOCK"),
                KeyId.F15 => new KeyOutput("PAUSE"),
                >= KeyId.F16 => LaunchBindings.ContainsKey(key)
                    ? new KeyOutput("", InputAction.LaunchApp)
                    : new KeyOutput(key.ToString()),
                _ => new KeyOutput(FnLock ? key.ToString() : MediaKeyFor(key))
            };
        }
        if (SpecialKeyActions.TryGetValue(key, out var action))
            return new KeyOutput("", action);
        return new KeyOutput(key.ToString().ToUpperInvariant());
    }

    /// <summary>Icon-row behaviour when fn-lock is off (brightness/media).</summary>
    private static string MediaKeyFor(KeyId f) => f switch
    {
        KeyId.F1 => "BRIGHTNESS_DOWN", KeyId.F2 => "BRIGHTNESS_UP",
        KeyId.F3 => "TASK_VIEW",       KeyId.F4 => "SEARCH",
        KeyId.F5 => "DICTATION",       KeyId.F6 => "DO_NOT_DISTURB",
        KeyId.F7 => "MEDIA_PREV",      KeyId.F8 => "MEDIA_PLAY_PAUSE",
        KeyId.F9 => "MEDIA_NEXT",      KeyId.F10 => "VOLUME_MUTE",
        KeyId.F11 => "VOLUME_DOWN",    KeyId.F12 => "VOLUME_UP",
        _ => f.ToString()
    };

    /// <summary>fn+key combos with fixed meaning.</summary>
    public static KeyOutput? ResolveFnCombo(KeyId key) => key switch
    {
        KeyId.Fn => null,
        KeyId.Emoji => new KeyOutput("", InputAction.OpenEmojiPanel),
        KeyId.Sleep => new KeyOutput("", InputAction.Sleep),
        _ => null
    };
}

/// <summary>Battery alert policy shared by all families.</summary>
public static class BatteryPolicy
{
    public enum Alert { None, Low, Critical, Full, ReplaceBatteries }
    public static Alert Evaluate(int percent, bool charging, bool rechargeable, DeviceSettings s)
    {
        if (charging && percent >= 100 && s.FullBatteryAlert) return Alert.Full;
        if (charging) return Alert.None;
        if (percent <= s.CriticalBatteryAlertPercent)
            return rechargeable ? Alert.Critical : Alert.ReplaceBatteries;
        if (percent <= s.LowBatteryAlertPercent) return Alert.Low;
        return Alert.None;
    }
}
