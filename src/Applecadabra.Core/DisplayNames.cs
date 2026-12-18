namespace Applecadabra.Core;

/// <summary>Human-readable labels for settings UI. Enum names stay stable in
/// saved settings; only what the user sees is polished here.</summary>
public static class DisplayNames
{
    public static string For(GestureTrigger t) => t switch
    {
        GestureTrigger.ZonePrimary => "Primary button zone",
        GestureTrigger.ZoneMiddle => "Middle button zone",
        GestureTrigger.ZoneSecondary => "Secondary button zone",
        GestureTrigger.BottomButton1 => "Bottom button 1",
        GestureTrigger.BottomButton2 => "Bottom button 2",
        GestureTrigger.BottomButton3 => "Bottom button 3",
        _ => Humanize(t.ToString()),
    };

    public static string For(InputAction a) => a switch
    {
        InputAction.PrimaryClick => "Primary (left) click",
        InputAction.SecondaryClick => "Secondary (right) click",
        InputAction.PrimaryAndSecondaryClick => "Primary + secondary click",
        InputAction.TaskView => "Show Task View",
        InputAction.DesktopView => "Show desktop",
        InputAction.CycleTaskDesktop => "Cycle desktops",
        InputAction.LockWorkstation => "Lock this PC",
        InputAction.LaunchApp => "Launch an app",
        InputAction.UserMode1 => "User mode 1",
        InputAction.UserMode2 => "User mode 2",
        InputAction.UserMode3 => "User mode 3",
        InputAction.ToggleFnLock => "Toggle fn-lock",
        _ => Humanize(a.ToString()),
    };

    public static string For(ModifierPreset p) => p switch
    {
        ModifierPreset.Native => "Native (as printed)",
        ModifierPreset.MacLike => "Mac-like",
        ModifierPreset.WindowsLike => "Windows-like",
        ModifierPreset.Japanese => "Japanese",
        _ => Humanize(p.ToString()),
    };

    // "FourFingerSwipeUp" -> "Four-finger swipe up"; "OpenStart" -> "Open Start".
    private static string Humanize(string name)
    {
        var words = new List<string>();
        int start = 0;
        for (int i = 1; i < name.Length; i++)
        {
            bool boundary = char.IsUpper(name[i]) && !char.IsUpper(name[i - 1]);
            if (boundary) { words.Add(name[start..i]); start = i; }
        }
        words.Add(name[start..]);
        if (words.Count >= 2 && words[1] == "Finger")
        {
            words[0] = words[0] + "-finger";
            words.RemoveAt(1);
        }
        for (int i = 1; i < words.Count; i++)
            if (words[i] is not ("Start" or "Search" or "Widgets" or "Notifications"
                    or "Bluetooth" or "Emoji" or "Caps" or "Num" or "Insert"))
                words[i] = char.ToLowerInvariant(words[i][0]) + words[i][1..];
        return string.Join(" ", words);
    }
}
