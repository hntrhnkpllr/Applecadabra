# Applecadabra — start here (plain words)

Applecadabra is your free, open-source Windows program for Apple Magic
Mouse, Magic Trackpad, and Magic Keyboard. The goal: Mac-style swipe
gestures, smooth scrolling, and special-key remapping on Windows, with no
trial and no license keys.

## What is in this folder

- **Three tray apps** (mouse, trackpad, keyboard) — the little icons by
  the Windows clock where settings live.
- **Drivers** — translators so Windows can understand the Apple devices'
  touch reports.
- **A helper service** — does the permission-heavy work: installing
  drivers and pairing devices.
- **An installer script** — builds the one point-and-click installer file.

## Honest status

This is version 0.1.0, a scaffold. The brain (device list, gesture rules,
scroll smoothing, settings, state machines) is written and its 24 tests
pass. The Windows parts have not been compiled or run yet, because they
need a Windows machine, and gesture feel needs real Apple hardware in hand.

## The two ways to get the first installer

1. **GitHub (easiest):** put this folder in a GitHub repo. The included
   automatic builder compiles everything on a Windows machine in the cloud
   and gives back the installer file.
2. **Your own Windows PC:** install Visual Studio 2022, the Windows Driver
   Kit, and Inno Setup 6, then follow the Build steps in `README.md`.

## Installing it (the easy way)

1. Run the installer.
2. Double-click **Applecadabra Setup (run this first)** on your desktop
   and say yes to the administrator prompt. It does the boring parts
   itself: trusts the test certificate, turns on test-signing mode,
   installs the drivers.
3. If it tells you Secure Boot is on, that is the one step only you can
   do: turn Secure Boot off in your PC's UEFI/BIOS settings (the script
   walks you through it — know your BitLocker recovery key first), then
   double-click setup again.
4. Restart when it asks. After you log back in, setup finishes by
   itself. Nothing to run twice.

Changed your mind? Double-click `Undo-Applecadabra-Setup.bat` in the
install folder, uninstall in Settings > Apps, restart, and turn Secure
Boot back on.

## One Windows rule to know

Windows only loads signed drivers. For testing, Windows has a
test-signing mode (the setup script above handles it). For a public
release, the free Microsoft Partner Center attestation signing is the
path. Details are in `README.md`.

## Where to read more

- `README.md` — the full overview and build steps
- `docs/FEATURES.md` — what is done, partial, or still to do
- `docs/UNKNOWNS.md` — the honest list of what needs real hardware
