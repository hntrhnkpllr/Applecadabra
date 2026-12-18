# Feature matrix

Status: ✅ implemented in Core (tested) · 🟡 UI/skeleton present, needs
hardware wiring · ⏳ planned. Spec refs are to the clean-room behavioral
spec the project was designed from.

## Magic Mouse (spec §5.1)
| Feature | Status |
|---|---|
| 1/2/3 button zones, adjustable splits, lock/equal widths | ✅ zones in Core, 🟡 sliders in UI |
| Middle-click triggers (zone / wide 2-finger / any 2 / any 3) | ✅ |
| Simultaneous primary+secondary (4th/5th button) | 🟡 setting + action |
| Swap primary/secondary, left-handed mode | ✅ |
| Ignore real 1/2/3-finger clicks | 🟡 setting |
| Tap to click 1/2/3 finger, swap, ignore areas, sensitivity | ✅ classifier + settings |
| Smooth pixel scrolling, inverse axes, speed/sensitivity, axis lock, stop-while-moving | ✅ smoother + settings |
| 1/2-finger gestures, swipe back/forward, fast swipe desktops | ✅ |
| Double-tap-hold drag, drag lock off/short/permanent | 🟡 settings |
| Pointer speed scale, movement offsets | 🟡 settings |
| Lift detection, live-touch visualisation | ⏳ needs driver frames |
| Battery OK/low/critical, AA vs rechargeable wording | ✅ policy |

## Magic Trackpad (spec §5.2)
| Feature | Status |
|---|---|
| Bottom-row 0–3 buttons with splits | ✅ zones |
| Haptic strength, silent clicking | 🟡 settings (mechanism TODO) |
| 1–4 finger taps/swipes, Task/Desktop View, cycle | ✅ map + classifier |
| 3-finger drag, drag lock | 🟡 settings |
| Ignore areas L/R/bottom, ignore-all | ✅ |
| Rotation 90/180/270 | ✅ |
| Advanced touch-engine tuning | ⏳ expose after hardware tuning |
| USB issue detection | ⏳ |

## Magic Keyboard (spec §5.3)
| Feature | Status |
|---|---|
| Layout picker (ISO/JIS/US/DE), IME validation | ⏳ UI planned |
| Modifier presets + swaps (fn/option/command/control), AltGr/Menu/Copilot | ✅ tables |
| F1–F12 icon row vs fn-lock; F13–F19 (Print/Scroll/Pause/launch) | ✅ |
| Eject/clear/fn, forward delete, insert, emoji, sleep | ✅ actions |
| Japanese input keys | 🟡 key ids present |
| NumLock force-on, numpad fixes | 🟡 setting |

## Shared (spec §5.4–5.9)
| Feature | Status |
|---|---|
| Device tabs, per-device settings, defaults for new devices | 🟡 UI |
| Device info (model/serial/battery/voltage/charging) | ⏳ driver data |
| Rename, color/icon | ⏳ |
| Pairing / re-pair automation, factory reset | 🟡 state machine + wizard; WinRT TODO |
| Keep-alive, suspend on sleep/sign-out/display-off/battery | 🟡 settings + states |
| Driver management, incompatible-driver detection | 🟡 service CLI |
| Battery alerts with thresholds | ✅ policy + tray balloons |
| Windows-settings validation/repair | ⏳ |
| Action vocabulary (clicks, navigation, desktops, shell, launch, user modes) | ✅ enum + defaults |
| Tray menu, themes, language, autostart, single instance | 🟡 shell present |
| Settings storage INI/registry choice | 🟡 JSON store done; registry backend TODO |
| Licensing/trial | ❌ by design — free & open source |
