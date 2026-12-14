# Nexus PC Care

A small Windows desktop app for people who want a clearer view of a cluttered or sluggish PC. It combines a simple system check, live activity monitor, large-file finder, guided cleanup, startup controls, and reversible Windows appearance and power options.

## Download

Get **Nexus PC Care.exe** from the [latest release](https://github.com/nikitaweqrt-cmd/nexus-pc-care/releases/latest). It is a portable Windows app with no installer. It targets Windows 10/11 and .NET Framework 4.x.

## What it does

- **Quick Check:** reads system load and scans your user temporary folder for files older than seven days. It only recommends; it does not clean automatically.
- **Monitor:** shows CPU, memory, system-drive space and activity, plus the busiest processes.
- **Clean up:** finds the largest files in a folder you choose and previews selected temporary files before cleanup.
- **Startup apps:** turns current-user startup entries off and provides a restore option.
- **Windows Look:** applies light/dark appearance presets and existing power plans with confirmation and restore controls.

## Before using cleanup

- Selected temporary files are permanently deleted after confirmation.
- Emptying the Recycle Bin permanently removes its contents and requires a separate confirmation.
- Large-file scanning never deletes files. Review them in Explorer before removing anything.
- Startup and appearance restore data is saved under `%LOCALAPPDATA%\\NexusPcCare`.
- Nexus PC Care does not change machine-wide startup entries, disable services, clear browser data, or run in the background. It does not need administrator access.
- The executable is unsigned, so Windows SmartScreen may show an unknown-publisher notice. Run it only if you trust the source.

## Build from source

Source files and `Build.ps1` are in [`src/NexusPcCare`](src/NexusPcCare). The script uses the .NET Framework compiler already available on Windows.

## Workflow references

The Quick Check and storage workflows take inspiration from [Microsoft PC Manager](https://pcmanager.microsoft.com/en-us), [WinDirStat](https://windirstat.net/), and [Wintoys](https://apps.microsoft.com/detail/9p8ltpgcbzxd?gl=US&hl=en-US). Nexus PC Care uses original UI, names, and implementation.
