# Applecadabra 🪄

Free, open-source Windows suite that makes **all generations** of Apple
Magic Mouse, Magic Trackpad and Magic Keyboard (plus the older Apple
Wireless Keyboard) feel at home on Windows: macOS-style multi-touch
gestures, smooth pixel scrolling, button zones, tap-to-click, three-finger
drag, and full keyboard remapping (fn/option/command, F-row, eject,
Japanese input keys, and more).

No trial, no license keys, no accounts. Apache-2.0 licensed.

> Clean-room project: Applecadabra was designed from a behavioral
> specification and public knowledge only. It contains no code, assets,
> artwork or text from any commercial product. "Magic Mouse", "Magic
> Trackpad" and "Magic Keyboard" are trademarks of Apple Inc.; this
> project is not affiliated with or endorsed by Apple.

## Screenshots

> These are UI mockups rendered from the actual app screens (real
> labels, controls and defaults) — not captures from a running Windows
> PC yet. They'll be replaced with real screenshots once the apps are
> running on hardware. The real windows use stock WinForms styling and
> the Mouse/Trackpad settings scroll.

**Magic Mouse settings** — button zones, tap-to-click, smooth
scrolling, gesture bindings, battery.

![Magic Mouse settings (UI mockup)](docs/screenshots/01-mouse-settings.png)

**Magic Trackpad settings** — three-finger drag, silent clicking,
click feel, rotation, gesture bindings.

![Magic Trackpad settings (UI mockup)](docs/screenshots/02-trackpad-settings.png)

**Magic Keyboard settings** — modifier presets and swaps, fn-lock,
Num Lock.

![Magic Keyboard settings (UI mockup)](docs/screenshots/03-keyboard-settings.png)

**General settings** — start at sign-in, updates, theme.

![General settings (UI mockup)](docs/screenshots/04-general-settings.png)

**Pairing wizard** — guided Bluetooth pairing for a Magic device.

![Pairing wizard (UI mockup)](docs/screenshots/05-pairing-wizard.png)

## How it works

```
Apple device (Bluetooth HID / USB HID)
  └─ Windows inbox HID driver (hidbth / hidusb)
      └─ Applecadabra KMDF lower-filter driver (per device family)
            │  raw PDO interface: touch frames, battery, settings
  Tray app per family (Mouse / Trackpad / Keyboard)
  │   gesture engine, smooth scrolling, settings UI, battery alerts
  └─ Applecadabra Service (elevated)
        driver install/restart, Bluetooth pairing, conflict removal
```

Why a kernel driver at all? Windows' inbox HID stack doesn't surface
Apple multi-touch reports, battery level, or fn-key semantics. The filter
observes raw reports and streams normalised touch frames to user mode,
where all gesture logic lives (`Applecadabra.Core`, fully unit-tested).

## Stack

- **C# / .NET 8** — tray apps (WinForms), elevated service, shared core.
  One language across UI, service and logic; the core is platform-neutral
  and tested on Linux CI.
- **C / WDK (KMDF)** — three lower-filter drivers sharing one skeleton,
  x64 + ARM64, matching the inbox HID stack they filter.
- **Inno Setup** — a simple point-and-click installer: choose which
  devices you own, click Install. Drivers, service, autostart and
  shortcuts are handled for you.

## Supported hardware

Every generation, Bluetooth and USB — see
`src/Applecadabra.Core/DeviceCatalog.cs` for the full ID table
(Magic Mouse 2009/2015/2024, Magic Trackpad 2011/2015/2024, Apple
Wireless Keyboard, Magic Keyboard 2015–2024 incl. numeric-keypad and
Touch ID variants). Requires Windows 10 version 1809 or newer.

## Build

On Windows (Visual Studio 2022 + Windows Driver Kit + Inno Setup 6):

```powershell
dotnet publish src/Applecadabra.Mouse    -c Release -r win-x64 -o publish/Mouse
dotnet publish src/Applecadabra.Trackpad -c Release -r win-x64 -o publish/Trackpad
dotnet publish src/Applecadabra.Keyboard -c Release -r win-x64 -o publish/Keyboard
dotnet publish src/Applecadabra.Service  -c Release -r win-x64 -o publish/Service
msbuild drivers\Mouse\ApplecadabraMouse.vcxproj /p:Configuration=Release /p:Platform=x64
# (repeat for Trackpad / Keyboard, copy .inf+.sys+.cat into publish\drivers\<Family>)
ISCC.exe installer\Applecadabra.iss
```

Or just push to GitHub — `.github/workflows/build.yml` builds everything
on a Windows runner and uploads the installer. Core logic tests run
anywhere: `dotnet run --project src/Applecadabra.Core.Tests`.

**Driver signing:** stock Windows only loads signed kernel drivers.
Release builds need attestation signing (free with a Microsoft Partner
Center account) or WHQL. Development builds are test-signed in CI.

## Install (test build, one click)

1. Run the installer.
2. Double-click **Applecadabra Setup (run this first)** on the desktop
   (or `Setup-Applecadabra.bat` in the install folder) and approve the
   administrator prompt. It trusts the bundled test certificate, turns
   on test-signing mode, and installs the drivers.
3. If it says Secure Boot is on, turn Secure Boot off in UEFI/BIOS
   settings (the script explains how; have your BitLocker recovery key
   handy first), then double-click setup again.
4. Restart when it asks. Setup part 2 runs by itself after you log in
   and finishes the driver install — nothing to run twice.

To undo: double-click `Undo-Applecadabra-Setup.bat`, uninstall in
Settings > Apps, restart, and turn Secure Boot back on.

## Status

Early scaffold (0.1.0). The core engine (device catalog, settings,
state machines, gesture/scroll/key logic) is implemented and tested.
Tray UI, service and driver skeletons are in place; the remaining work
is hardware-facing: per-model HID report parsing, WinRT pairing, and
on-device tuning. See `docs/UNKNOWNS.md` for the honest list and
`docs/FEATURES.md` for the feature matrix.

## License

Apache License 2.0 — chosen over MIT for its explicit patent grant,
which matters for a project implementing input-device techniques.
