namespace Applecadabra.Core;

/// <summary>Everything a gesture, tap, zone click or key can be bound to.
/// Original vocabulary for Applecadabra; semantics implemented in the tray apps.</summary>
public enum InputAction
{
    None, Ignore,
    PrimaryClick, SecondaryClick, MiddleClick, PrimaryAndSecondaryClick,
    BackButton, ForwardButton,
    NavigateBack, NavigateForward,
    SwitchDesktopLeft, SwitchDesktopRight,
    TaskView, DesktopView, CycleTaskDesktop,
    OpenStart, OpenSearch, OpenWidgets, OpenNotifications,
    OpenWirelessDisplay, OpenBluetoothSettings,
    LockWorkstation, Sleep,
    LaunchApp,
    UserMode1, UserMode2, UserMode3,
    // Keyboard actions
    ForwardDelete, BackwardDelete, ToggleInsert, ToggleCapsLock,
    ToggleNumLock, ToggleFnLock, DisableKey, OpenEmojiPanel,
}

public enum GestureTrigger
{
    OneFingerTap, TwoFingerTap, ThreeFingerTap, FourFingerTap,
    OneFingerClick, TwoFingerClick, ThreeFingerClick, FourFingerClick,
    DoubleTapHold, ThreeFingerDrag,
    SwipeLeft, SwipeRight, SwipeUp, SwipeDown,
    FastSwipeLeft, FastSwipeRight, FastSwipeUp, FastSwipeDown,
    TwoFingerSwipeLeft, TwoFingerSwipeRight,
    FourFingerSwipeUp, FourFingerSwipeDown,
    ZonePrimary, ZoneMiddle, ZoneSecondary,
    BottomButton1, BottomButton2, BottomButton3,
}

/// <summary>Gesture -&gt; action binding table with per-family defaults.</summary>
public sealed class GestureMap
{
    private readonly Dictionary<GestureTrigger, InputAction> _map = new();
    public IReadOnlyDictionary<GestureTrigger, InputAction> Bindings => _map;
    public void Bind(GestureTrigger t, InputAction a) => _map[t] = a;
    public InputAction Resolve(GestureTrigger t) =>
        _map.TryGetValue(t, out var a) ? a : InputAction.None;

    public static GestureMap MouseDefaults()
    {
        var m = new GestureMap();
        m.Bind(GestureTrigger.OneFingerTap, InputAction.PrimaryClick);
        m.Bind(GestureTrigger.TwoFingerTap, InputAction.SecondaryClick);
        m.Bind(GestureTrigger.ThreeFingerTap, InputAction.MiddleClick);
        m.Bind(GestureTrigger.SwipeLeft, InputAction.NavigateBack);
        m.Bind(GestureTrigger.SwipeRight, InputAction.NavigateForward);
        m.Bind(GestureTrigger.FastSwipeLeft, InputAction.SwitchDesktopLeft);
        m.Bind(GestureTrigger.FastSwipeRight, InputAction.SwitchDesktopRight);
        m.Bind(GestureTrigger.ZonePrimary, InputAction.PrimaryClick);
        m.Bind(GestureTrigger.ZoneMiddle, InputAction.MiddleClick);
        m.Bind(GestureTrigger.ZoneSecondary, InputAction.SecondaryClick);
        return m;
    }

    public static GestureMap TrackpadDefaults()
    {
        var m = new GestureMap();
        m.Bind(GestureTrigger.OneFingerTap, InputAction.PrimaryClick);
        m.Bind(GestureTrigger.TwoFingerTap, InputAction.SecondaryClick);
        m.Bind(GestureTrigger.ThreeFingerTap, InputAction.MiddleClick);
        m.Bind(GestureTrigger.SwipeLeft, InputAction.SwitchDesktopLeft);
        m.Bind(GestureTrigger.SwipeRight, InputAction.SwitchDesktopRight);
        m.Bind(GestureTrigger.SwipeUp, InputAction.TaskView);
        m.Bind(GestureTrigger.SwipeDown, InputAction.DesktopView);
        m.Bind(GestureTrigger.FourFingerSwipeUp, InputAction.TaskView);
        m.Bind(GestureTrigger.FourFingerSwipeDown, InputAction.DesktopView);
        m.Bind(GestureTrigger.ThreeFingerDrag, InputAction.PrimaryClick);
        return m;
    }
}
