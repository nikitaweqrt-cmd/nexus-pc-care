# Task: Work Setup feature + UI "alive" pass

## Who is handling what
- **Cursor / Grok**: Work Setup feature + UI polish (this file)
- **nexus pc bot**: upcoming features (Settings page, graphs, duplicate finder, cleanup history)

---

## 1. Work Setup feature

### What it is
A one-click mode that tunes Windows for focused work: kills distractions,
boosts the PC's performance settings, and reverses everything when you turn it off.
No admin rights required for any of it.

### What it does when you turn Work Setup ON
All of these use standard Win32 APIs or `powercfg`/`cmd` — no elevation needed:

#### Power
- Switch the active power plan to "High performance"
  (`powercfg /setactive 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c`)
- Save the previous plan GUID so you can restore it on OFF.

#### Display
- Turn off the screensaver (write `ScreenSaveActive=0` to `Control Panel\Desktop`
  via `SystemParametersInfo(SPI_SETSCREENSAVEACTIVE, 0, ...)`)
- Prevent sleep/display-off:
  `SetThreadExecutionState(ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED)`
  — call this on a timer every 30 s to keep it alive.
  On OFF: `SetThreadExecutionState(ES_CONTINUOUS)`.

#### Notifications
- Enable Windows Focus Assist (quiet hours) via registry:
  `HKCU\Software\Microsoft\Windows\CurrentVersion\CloudStore\Store\DefaultAccount\Current\default$windows.data.notifications.quiethourssettings`
  Set `Data` to the binary blob that enables it. This is the same path
  Windows itself writes.
  Simpler alternative: just call `SHQueryUserNotificationState` and show
  a note telling the user to enable Focus Assist manually — that avoids
  the undocumented registry path entirely.

#### Background apps
- For every process the user has open (except the current one and system
  processes), lower its priority to `BELOW_NORMAL_PRIORITY_CLASS` using
  `SetPriorityClass`. Save the original priority per-PID so you can restore.
  Skip processes where `OpenProcess` fails (system/protected) — that is fine.

#### Optional (nice to have)
- Mute notification sounds:
  `SystemParametersInfo(SPI_SETBEEP, 0, null, SPIF_SENDCHANGE)`
- Hide the taskbar:
  Find the taskbar `HWND` with `FindWindow("Shell_TrayWnd", null)`
  and call `ShowWindow(hwnd, SW_HIDE)`. Restore on OFF.

### What it does when you turn Work Setup OFF
Restore everything in reverse:
- Restore power plan (`powercfg /setactive <saved GUID>`)
- Re-enable screensaver (`SPI_SETSCREENSAVEACTIVE, 1`)
- Clear execution state (`ES_CONTINUOUS`)
- Restore all process priorities
- Show taskbar again
- Restore notification sounds

### UI
Add a new sidebar nav item: **Work setup**
Page layout (same card style as the rest of the app):
```
[WORK SETUP]                          Status: OFF  (green dot when ON)

One click puts your PC in focus mode. Turn it off when you're done
and everything goes back to how it was.

[Turn on work mode]      <- primary button, cyan
  or
[Turn off work mode]     <- shown instead when active

What it changes:
  ✓ Power: High performance
  ✓ Display: Screen won't sleep
  ✓ Background apps: lower priority
  ✓ Notification sounds: off

Nothing is changed until you press the button.
Turned on at: 14:23  (shown when active)
```

The state (on/off, turned-on time, saved power plan, saved process priorities)
lives in a `WorkSetupState` class in a new file `WorkSetupService.cs`.

---

## 2. UI "alive" pass

The goal: make the existing UI feel more like a live tool, less like a static form.
No third-party libraries. All GDI+ or WinForms built-ins.

### Specific things to add

#### Animated stat cards on Overview / Monitor
The four metric cards (CPU %, Memory %, Storage %, Disk activity) currently
just show a label. Add a mini sparkline bar underneath each one:
- Keep the last 20 readings in a circular buffer per metric.
- Draw them as a simple bar chart (20 narrow bars, latest on the right)
  in the GlowPanel's OnPaint, using the Cyan color at 40% opacity.
- The bars update every 2 s with the existing monitorTimer tick.

#### Soft value transitions
When a metric value changes (CPU jumps from 12% to 47%), instead of snapping,
animate the label through intermediate values over ~400 ms using a `Timer`
that fires every 16 ms (60 fps-ish) and lerps toward the target.

#### Niko state reactions
Wire NikoMonitor's AlertRaised event to actually change NikoForm's state:
- Disk alert → Worried state
- Memory alert → Worried state
- All clear → back to Calm
- While a file/folder drop is being sized → Scanning state

#### GlowPanel hover glow
GlowPanel currently draws a static border glow. On mouse enter, animate
the glow opacity from its resting value up to 100% over 150 ms.
On mouse leave, fade back down. Use a Timer per panel.

#### Sidebar active indicator
The active nav button already gets a border. Add a 3px left-edge accent bar
(filled cyan rect) that slides vertically to the new active item when you
navigate (animate Y position over 200 ms).

---

## Rules (same as always)
- C# 5 only. No `$""`, no `?.`, no `nameof()`.
- No admin rights.
- No data leaves the PC.
- Every slow operation on a BackgroundWorker.
- Work on branch `improve/phase-3-worksetup`. Do not push to main.
- Commit one logical change at a time.
- Test: confirm zero compile errors with
  `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`
  using all .cs files in `src/NexusPcCare/` with the references in Build.ps1.

## How to build
```powershell
powershell -ExecutionPolicy Bypass -File src\NexusPcCare\Build.ps1
```

## References
- `WindowsActions.cs` — existing power plan code (GetPowerPlans, SetPowerPlan, RestorePowerPlan)
- `MonitorService.cs` — existing CPU/memory/disk readings
- `NikoForm.cs` / `NikoMonitor.cs` — Niko on branch improve/phase-2-niko
- `Theme.cs` — colors (Theme.Cyan, Theme.CardAlt, Theme.Background etc.)
- `GlowPanel` — custom panel class used for all cards
