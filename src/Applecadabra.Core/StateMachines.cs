namespace Applecadabra.Core;

// ---------- App / device lifecycle ----------

public enum DeviceState
{
    NotFound, Found, DriverMissing, DriverOutdated, InstallingDriver,
    Active, Suspended, Frozen, Removed, FactoryReset
}

public enum DeviceEvent
{
    Detected, Lost, DriverCheckMissing, DriverCheckOutdated, DriverCheckOk,
    InstallStarted, InstallSucceeded, InstallFailed,
    SuspendRequested, WakeGesture, KeepAliveExpired, RepairSucceeded,
    RemoveRequested, FactoryResetRequested
}

/// <summary>Per-device state machine shared by all three tray apps.</summary>
public sealed class DeviceStateMachine
{
    public DeviceState State { get; private set; } = DeviceState.NotFound;
    public event Action<DeviceState, DeviceState>? Transitioned;

    private static readonly Dictionary<(DeviceState, DeviceEvent), DeviceState> Table = new()
    {
        [(DeviceState.NotFound, DeviceEvent.Detected)] = DeviceState.Found,
        [(DeviceState.Found, DeviceEvent.DriverCheckMissing)] = DeviceState.DriverMissing,
        [(DeviceState.Found, DeviceEvent.DriverCheckOutdated)] = DeviceState.DriverOutdated,
        [(DeviceState.Found, DeviceEvent.DriverCheckOk)] = DeviceState.Active,
        [(DeviceState.DriverMissing, DeviceEvent.InstallStarted)] = DeviceState.InstallingDriver,
        [(DeviceState.DriverOutdated, DeviceEvent.InstallStarted)] = DeviceState.InstallingDriver,
        [(DeviceState.InstallingDriver, DeviceEvent.InstallSucceeded)] = DeviceState.Active,
        [(DeviceState.InstallingDriver, DeviceEvent.InstallFailed)] = DeviceState.DriverMissing,
        [(DeviceState.Active, DeviceEvent.SuspendRequested)] = DeviceState.Suspended,
        [(DeviceState.Suspended, DeviceEvent.WakeGesture)] = DeviceState.Active,
        [(DeviceState.Active, DeviceEvent.KeepAliveExpired)] = DeviceState.Frozen,
        [(DeviceState.Frozen, DeviceEvent.RepairSucceeded)] = DeviceState.Active,
        [(DeviceState.Frozen, DeviceEvent.WakeGesture)] = DeviceState.Active,
    };

    public bool Fire(DeviceEvent e)
    {
        DeviceState? next = null;
        if (e == DeviceEvent.Lost && State is not (DeviceState.Removed or DeviceState.FactoryReset))
            next = DeviceState.NotFound;
        else if (e == DeviceEvent.RemoveRequested) next = DeviceState.Removed;
        else if (e == DeviceEvent.FactoryResetRequested) next = DeviceState.FactoryReset;
        else if (Table.TryGetValue((State, e), out var n)) next = n;
        if (next is null || next == State) return false;
        var old = State; State = next.Value;
        Transitioned?.Invoke(old, State);
        return true;
    }
}

public enum AppState { FirstRun, RunningTray, SettingsOpen, ReadOnlyOtherSession, Restarting }

public sealed class AppStateMachine
{
    public AppState State { get; private set; }
    public AppStateMachine(bool firstRun, bool otherSessionRunning)
    {
        State = otherSessionRunning ? AppState.ReadOnlyOtherSession
              : firstRun ? AppState.FirstRun : AppState.RunningTray;
    }
    public void OnboardingFinished() { if (State == AppState.FirstRun) State = AppState.RunningTray; }
    public void OpenSettings() { if (State == AppState.RunningTray) State = AppState.SettingsOpen; }
    public void CloseSettings() { if (State == AppState.SettingsOpen) State = AppState.RunningTray; }
    public void RequestRestart() => State = AppState.Restarting;
}

// ---------- Pairing ----------

public enum PairingState
{
    Unpaired, WaitingForPairingMode, Pairing, Paired, BindingDriver, Ready, Failed
}

public enum PairingEvent
{
    StartPairing, PairingModeDetected, PairingSucceeded, PairingFailed,
    DriverBound, DriverBindFailed, Unpair, Retry
}

/// <summary>Bluetooth pairing + driver-bind flow. Smooth scrolling over
/// Bluetooth needs the driver setting applied, which requires a re-pair;
/// that is modelled as Unpair -&gt; StartPairing with the setting staged.</summary>
public sealed class PairingStateMachine
{
    public PairingState State { get; private set; } = PairingState.Unpaired;
    public string? LastError { get; private set; }

    public bool Fire(PairingEvent e, string? error = null)
    {
        var next = (State, e) switch
        {
            (PairingState.Unpaired, PairingEvent.StartPairing) => PairingState.WaitingForPairingMode,
            (PairingState.WaitingForPairingMode, PairingEvent.PairingModeDetected) => PairingState.Pairing,
            (PairingState.Pairing, PairingEvent.PairingSucceeded) => PairingState.Paired,
            (PairingState.Pairing, PairingEvent.PairingFailed) => PairingState.Failed,
            (PairingState.Paired, PairingEvent.DriverBound) => PairingState.Ready,
            (PairingState.Paired, PairingEvent.DriverBindFailed) => PairingState.Failed,
            (PairingState.Failed, PairingEvent.Retry) => PairingState.WaitingForPairingMode,
            (_, PairingEvent.Unpair) => PairingState.Unpaired,
            _ => (PairingState?)null
        };
        if (next is null) return false;
        State = next.Value;
        LastError = State == PairingState.Failed ? error : null;
        return true;
    }
}

// ---------- Update check (no licensing: Applecadabra is free) ----------

public enum UpdateState { Idle, Checking, UpToDate, Available, Downloading, Failed, Skipped }
public sealed class UpdateStateMachine
{
    public UpdateState State { get; private set; } = UpdateState.Idle;
    public string? AvailableVersion { get; private set; }
    public void BeginCheck() => State = UpdateState.Checking;
    public void NoUpdate() => State = UpdateState.UpToDate;
    public void Found(string version) { AvailableVersion = version; State = UpdateState.Available; }
    public void BeginDownload() { if (State == UpdateState.Available) State = UpdateState.Downloading; }
    public void Skip() => State = UpdateState.Skipped;
    public void Fail() => State = UpdateState.Failed;
}
