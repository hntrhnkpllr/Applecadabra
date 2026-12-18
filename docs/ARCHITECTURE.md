# Applecadabra architecture

## Components

| Component | Tech | Role |
|---|---|---|
| `Applecadabra.Core` | C# net8.0 | Device catalog (all BT/USB IDs), settings model + JSON store, app/device + pairing + update state machines, gesture→action map, button zones, scroll smoothing, gesture classifier, keyboard remap tables, battery policy. Platform-neutral, unit-tested. |
| `Applecadabra.Mouse/.Trackpad/.Keyboard` | WinForms net8.0-windows | Per-family tray apps: tray icon/menu, settings window (device tabs + General), pairing wizard, battery notifications. `asInvoker` + `uiAccess`. Single instance per session. Shared shell in `Applecadabra.TrayCommon` (linked source). |
| `Applecadabra.Service` | C# net8.0-windows | Elevated service + CLI: driver install/uninstall/restart via DiInstallDriver, driver-store listing + incompatible-driver detection, Bluetooth pairing by MAC (WinRT, TODO), named-pipe IPC for the tray apps. |
| `drivers/{Mouse,Trackpad,Keyboard}` | C, KMDF | Lower-filter drivers on the inbox HID stack. Shared skeleton in `drivers/common`. Raw PDO interface (own GUID/IOCTLs) streams touch frames + battery to user mode and accepts settings. INFs cover every model, BT + USB, x64 + ARM64; auxiliary USB interfaces get a null driver. |
| `installer/Applecadabra.iss` | Inno Setup | Point-and-click installer: component picker, fixed install dir, service registration, driver install, autostart, shortcuts, clean uninstall. |

## Data flow

1. Device connects (BT/USB). INF matches hardware ID → filter driver binds
   below hidbth/hidusb; `SelectiveSuspendOn=0`.
2. Driver observes raw HID reports, decodes touch/battery (per-model
   parsing — TODO, see UNKNOWNS), completes pending `READ_TOUCH` IOCTLs.
3. Tray app classifies gestures (`GestureClassifier`), resolves bindings
   (`GestureMap`), smooths scrolling (`ScrollSmoother`), and synthesises
   Windows input (SendInput / precision-touchpad injection — TODO).
4. Settings persist per device serial (JSON under
   `%LocalAppData%\Applecadabra`, registry backend planned); global prefs
   shared across apps. Settings blob is pushed to the driver on change
   and on init.
5. Admin operations go through the service pipe; the tray apps never
   elevate.

## State machines

- **Device**: NotFound → Found → (DriverMissing/Outdated → Installing) →
  Active ⇄ Suspended (sleep/sign-out/display-off/battery) → wake by
  click/key; Active → Frozen (keep-alive expiry) → re-pair/driver restart;
  Removed / FactoryReset terminal. (`DeviceStateMachine`)
- **Pairing**: Unpaired → WaitingForPairingMode → Pairing → Paired →
  driver bind → Ready; Failed with retry. Bluetooth smooth-scrolling
  setting changes require a re-pair. (`PairingStateMachine`)
- **App**: FirstRun onboarding → RunningTray ⇄ SettingsOpen;
  ReadOnlyOtherSession when another Windows user runs it; Restarting.
- **Update**: Idle → Checking → UpToDate/Available → Downloading/Skipped/
  Failed. (No licensing states — Applecadabra is free.)

## Divergence from the reference product

No trialware, license keys, activation, or per-serial licensing.
No vendor servers: update checks (when implemented) point at the
project's own GitHub releases. Original name, UI text, IOCTLs, GUIDs,
settings schema and installer identity throughout.
