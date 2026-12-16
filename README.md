# Clean 1.6.1

Clean is a local-first Windows PC-care utility built around a compact chat workspace. It uses the existing Nexus PC Care codebase and keeps its Windows restoration data under `%LOCALAPPDATA%\NexusPcCare`. The new VirusTotal integration is opt-in: it sends a selected file's SHA-256 only after confirmation, and uploads a file only after a separate confirmation.

## Run

Build the executable or open `src\NexusPcCare\dist\Clean v1.6.1.exe`. No installer, administrator access, NuGet packages, or network access to build are required. Windows 10 and 11 are supported.

## Features

- **Chat and local commands:** Route PC checks, disk review, duplicate scans, startup management, driver information, system reports, Work Setup, and Windows settings to the existing local tools. There is no remote AI backend; PC information is not sent to an external service. Conversation history is kept in memory for the current app session.
- **Responsive workspace:** Collapse or expand the sidebar, switch among recent conversations, start a new conversation, and use the multiline composer. Enter sends; Shift+Enter inserts a line break.
- **Local attachments:** Attachments display their file names in the conversation. Clean's PC-maintenance commands do not read attachment contents.
- **Disk review and cleanup:** Analyze the Windows system drive or a selected folder for large files, review temporary files and cleanup recommendations, cancel scans, and open file locations. Scans are read-only and skip reparse points. Temporary-file removal is reviewed and confirmed; large-file results are never deleted by Clean. Emptying the Recycle Bin requires a separate confirmation.
- **Duplicate finder:** Compare file contents in selected folders, review duplicate groups and locations, and cancel a scan. Clean does not delete duplicates.
- **Monitor:** View CPU, memory, system-drive space, disk activity, and top CPU processes. Refresh readings or open Task Manager.
- **Startup apps:** Review supported startup entries, disable selected entries, restore saved entries, and refresh.
- **Windows settings:** Apply or restore appearance preferences, choose and apply an existing power plan, and open relevant Windows Settings pages.
- **Drivers:** View graphics adapter and driver information, including reported device warning codes. NVIDIA users can open NVIDIA App to check available drivers; other driver checks link to Windows Update. Clean does not install drivers.
- **Work Setup:** Apply high-performance power settings, prevent sleep, adjust supported background-process priorities, and manage notification beeps. Clean attempts restoration when Work Setup is disabled or the app closes. Restoration state is held in memory while the app runs; an unexpected process termination may prevent restoration.
- **System information:** View hardware and Windows details, generate a health report, and save or copy it.
- **Niko companion:** Show or hide the draggable animated desktop companion, view tips, and navigate back to Clean.
- **VirusTotal file check:** Configure an API v3 key protected with Windows DPAPI for the current user, select a file, and confirm before sending its SHA-256 for an existing report. A separate confirmation is required to upload; VirusTotal submissions may be shared. Direct uploads use the documented 32 MiB endpoint, larger files use the upload-URL flow up to 650 MiB, and requests are rate-limited and cancellable. A zero-detection report is not a safety guarantee.
- **Additional local analysis:** Inspect disk volumes, ranked process CPU/memory readings, startup targets, PC health readings, file SHA-256 integrity, and a bounded local activity log. No metrics or scan results are fabricated; activity history records action/outcome labels rather than file paths or hashes.
- **Motion and lifecycle:** Message entrance, button hover, sidebar collapse/expand, feedback-border, progress, and Niko state animations use short-lived timers. Motion respects the Windows client-area animation setting and high-contrast mode; Niko's animation timer stops when its state is static, hidden, or minimized.

## Build from source

From the repository root, run:

```powershell
.\src\NexusPcCare\Build.ps1
```

Or double-click `src\NexusPcCare\Build.bat`. The scripts use the installed .NET Framework `csc.exe` compiler and build top-level C# sources into `src\NexusPcCare\dist`. The project targets WinForms and .NET Framework, uses C# 5-compatible syntax, and has no NuGet dependencies. The executable is unsigned, so SmartScreen may show an unknown-publisher warning.

## Version 1.6.1

- Added VirusTotal API v3 hash lookup and explicit file-upload flow, with DPAPI-protected local credentials, cancellation, bounded polling, rate limiting, and report details.
- Added local process, startup-target, storage, hardware/health, file-integrity, and activity-history analysis.
- Added reusable motion handling for message entrances and hover/feedback transitions; reduced unnecessary Niko timer activity.
- Preserved the 1.6 chat-first design and existing local PC-care commands, system tools, confirmation flows, restoration mechanisms, and Niko companion.
- See [TESTING.md](TESTING.md) for the executed build/smoke checks and unperformed system-changing tests.
