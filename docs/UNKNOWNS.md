# Unknowns, design decisions, TODOs

The reference spec could not observe these statically; each is either an
Applecadabra design decision (made) or hardware work still to do.

## Must be derived from hardware (blocking for a working release)
1. **HID report formats per model generation** — multi-touch, battery,
   fn-key reports. Seam: `ParseReport()` in `drivers/common/Driver.c`.
   Derive from captures on real devices or public documentation.
2. **Input synthesis path** — SendInput vs precision-touchpad HID
   injection for smooth scrolling/gestures; validate feel on hardware.
3. **Haptic/silent-click mechanism** on trackpads (output report?).
4. **WinRT pairing** implementation + PIN behaviour per model
   (`BluetoothPairing.Pair` in the service).
5. **Driver restart** via SetupAPI disable/enable instead of reinstall.

## Design decisions already made
- Defaults/ranges/sensitivities: chosen sane values in
  `DeviceSettings`, to tune on hardware (scroll friction, tap windows,
  swipe thresholds in `InputEngine.cs`).
- Own IOCTL codes, interface GUID, settings schema (JSON files;
  registry backend planned), named-pipe IPC, HKCU Run autostart.
- "User mode 1/2/3" actions: reserved bindings users can map to
  launch/custom behaviour later.
- Update channel: GitHub releases (not yet wired); no telemetry,
  no accounts, no licensing.
- Apache-2.0 license (patent grant).

## Verification limits of the initial scaffold
Built on Linux: Core compiles and its 24 tests pass there. Tray apps,
service and drivers target Windows and were **not** compiled or run in
the scaffold environment — CI (`.github/workflows/build.yml`) builds
them on a Windows runner. Driver loading additionally needs signing
(attestation for release, test-signing for development) and real
Apple hardware for every behaviour above.
