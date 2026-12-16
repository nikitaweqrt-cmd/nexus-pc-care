# Nexus PC Care 1.4.0

A portable Windows helper for disk review, cleanup suggestions, live system readings, startup management, common Windows settings, NVIDIA driver checks, and an optional animated desktop companion. The interface keeps everything in one rounded chat-style workspace.

## Start

Open `Nexus PC Care v1.4.0.exe`. There is no installer, and it does not request administrator access. Windows 10/11 is supported.

## Disk review and cleanup

- **Analyze this PC** scans the Windows system drive for files of 100 MB or more, checks the current account's temporary files older than seven days, and reads the Recycle Bin total. It runs as a cancellable background scan. It reads names, sizes, and dates only; it does not open file contents. Reparse point folders are skipped, and inaccessible files/folders are reported as skipped.
- **Choose a folder** performs the same read-only large-file review on one folder or drive selected by the user.
- Large-file results are for inspection and are never deleted by Nexus.
- Temporary-file cleanup shows the exact selected files and asks before removal. Before deleting, Nexus checks that each file is still in the current user's temp folder, is still older than seven days, and still has the same size and modified time as the scan.
- Emptying the Recycle Bin is a separate permanent-delete action with its own confirmation.

Suggestions use local age/size rules. The chat box routes common requests to local Windows actions; it is not a cloud AI model and sends no PC data to a service. Disk scans require a deliberate click and do not run in the background.

## Other tools

- **PC monitor:** CPU, memory, system-drive space, disk activity, and processes with the highest recent CPU use. Windows Task Manager is one click away.
- **Startup apps:** manage and restore supported startup entries for the current Windows account. Nexus saves restore data under `%LOCALAPPDATA%\NexusPcCare`.
- **Windows settings:** apply or restore the current account's appearance preferences, choose an existing power plan, and open the matching Windows Settings pages.
- **Drivers:** see the display adapter's version, date, signer details when reported, and Windows device warning code. For NVIDIA graphics, use NVIDIA App → Drivers to check the official compatible Game Ready or Studio offer. Nexus does not download or install driver packages. Other optional driver updates open Windows Update.
- **Desktop companion:** show Niko, a draggable, animated desktop robot. Niko can be hidden or reopened and does not launch automatically.

## Build from source

From the repository root, run:

```powershell
.\src\NexusPcCare\Build.ps1
```

The build uses the Windows .NET Framework C# compiler, WinForms, WMI, and the included companion artwork. No NuGet package or network access is needed. The executable is unsigned, so SmartScreen may show an unknown-publisher warning.


## New in 1.4

- Purple chat workspace with interactive system-health, hardware, storage, and performance quick checks.
- Fixed the clipped Run scan action and made the welcome layout adapt to narrower and shorter windows.
- Added welcome, message, and scan-progress motion that follows the Windows animation and high-contrast settings.

## Previous updates (1.3)

- Compact chat-first interface with a narrow three-destination sidebar.
- Updated graphite and muted sage-green palette, tighter typography and reduced control sizing.

## Previous updates (1.2)

- Find duplicates: reads file contents on this PC to compare them; never deletes.
- System info and a saved text health report.
- Fixed: window buttons off-screen, edge resizing, maximize covering the taskbar, clipped buttons, repeated chat bubbles.

To build and launch, double-click `src\NexusPcCare\Build.bat`. The executable is created in `src\NexusPcCare\dist`.
