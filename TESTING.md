# Clean 1.6.0 testing

This report records checks actually performed on the current 1.6.0 build. System-changing and destructive actions were not run against this PC.

| # | Check | Result | Evidence |
|---|---|---|---|
| 1 | Clean compilation | PASS | `src\NexusPcCare\Build.ps1` completed with the legacy .NET Framework compiler. |
| 2 | Application startup | PASS | Launched the generated Clean 1.6.0 executable. |
| 3 | New conversation | PASS | Started a new chat in the running application. |
| 4 | Chat navigation | PASS | Opened Chat from the sidebar. |
| 5 | Monitor navigation | PASS | Opened Monitor and verified live CPU, memory, system-drive, disk-activity, and top-process readings. |
| 6 | Settings navigation | PASS | Opened the Windows appearance/power tools without applying changes. |
| 7 | Sidebar collapse | PASS | Collapsed the sidebar in the running application. |
| 8 | Sidebar expansion | PASS | Expanded the sidebar again. |
| 9 | Message sending and local routing | PASS | Sent “Show system usage”; the request opened the local Monitor view. |
| 10 | Multiline composer | PARTIAL | An isolated WinForms test verified growth from 58 px to 109 px with five lines, then a 118 px cap and vertical scrolling with twelve lines. Enter/Shift+Enter keystroke behavior was not verified. |
| 11 | Message scrolling and auto-scroll | NOT RUN | Not separately exercised. |
| 12 | PC monitoring | PASS | Live readings and top processes were displayed. |
| 13 | Disk analysis | PASS | A read-only system-drive scan completed and displayed temporary-file, large-file, Recycle Bin, and unreadable-location results. |
| 14 | Temporary-file review dialog | NOT RUN | The review action was not opened. |
| 15 | Cleanup confirmation and deletion | NOT RUN | No user files were deleted. |
| 16 | Duplicate detection | PASS | On an isolated temporary folder, the scanner found one duplicate group containing two identical 1 MiB files and excluded a same-size different-content file. |
| 17 | Scan cancellation | PARTIAL | The duplicate scanner stopped when cancellation was requested before enumeration. Disk-scan UI cancellation was not exercised. |
| 18 | Startup application listing | PASS | Read-only enumeration returned 19 current-account entries. |
| 19 | Startup disable and restoration | NOT RUN | Registry and Startup-folder entries were not changed. |
| 20 | Graphics driver information | PASS | Read-only Windows scan returned one graphics device. |
| 21 | Windows appearance change and restoration | NOT RUN | Settings were viewed, but appearance was not changed. |
| 22 | Power-plan change and restoration | NOT RUN | No power plan was changed. |
| 23 | Work Setup activation | NOT RUN | It changes power, sleep, notification, and process-priority settings. |
| 24 | Work Setup restoration | NOT RUN | No Work Setup changes were applied. |
| 25 | System report generation | PARTIAL | `SystemReport.Build()` returned 177 characters; saving or copying a report was not tested. |
| 26 | Niko visibility and navigation | NOT RUN | Not separately exercised. |
| 27 | Niko dragging and animation | NOT RUN | Not separately exercised. |
| 28 | Window resizing | PASS | Inspected captures at 900×600, 1100×700, 1366×768, and 1920×1080 at 96 DPI. |
| 29 | Application shutdown and resource cleanup | PARTIAL | The isolated composer-test form closed and disposed. The primary app was left open; full shutdown was not tested. |
| 30 | Final release build and metadata | PASS | Generated `Clean v1.6.0.exe`; product and file version were verified as Clean 1.6.0. |

Additional unverified checks include attachment-picker behavior, 125%/150% DPI scaling, and cleanup confirmation dialogs. The interactive tests above were performed at 96 DPI.
