# Technical design

The implementation is intentionally small. These are design decisions to validate, not claims that software already exists.

## Stack and repository layout

C#, Windows Forms, a supported LTS .NET SDK pinned through global.json in Phase 01 (prefer .NET 10, subject to SDK/runner verification). Target Windows 11 x64 for v1. Use the base class library and minimal Win32 interop; add other dependencies only with a documented reason.

```
src/AutoClick.Core/       timing policy, validation, controller, ports
src/AutoClick.Windows/    WinForms UI, Win32 adapters, settings, tray
tests/AutoClick.Core.Tests/
tests/AutoClick.Windows.Tests/  Windows adapter tests without real injection
tests/manual/            safe manual test procedure / evidence
.github/workflows/       build, tests, publish
docs/
```

Core has no dependency on Windows Forms or user32. Windows host depends on Core and implements its ports. Unit tests supply fake clock/delay, random source, cursor provider and click sink. Avoid a DI framework.

## Runtime state

Stopped -> Starting -> Running -> Stopping -> Stopped.
Startup defaults to Stopped on every process launch. Errors return to Stopped with a visible status. A single serialized controller governs hotkey toggling and Stop controls; do not launch multiple tasks. During activation validate settings, capture coordinates, snapshot settings, dispatch first click and begin delay loop. During stopping cancel pending delay, synchronize against dispatch and acknowledge only when no future click can occur. Stop and exit are idempotent.

## Scheduling

Represent user input as invariant decimal seconds. Round computed durations up to 100 ns ticks, and the production timer wait up to whole milliseconds (sub-millisecond quantization, not real-time precision). For each subsequent click sample a fresh uniform value u in [0,1), then compute B + R*u. Use an asynchronous cancellable delay with monotonic timing for measured intervals; no busy-wait, catch-up burst or wall-clock dependence. Schedule from the completed prior click. When a dispatch is temporarily blocked, retry that one pending click every 100 ms using the same cancellable wait. Only successful clicks advance the count or start another interval. OS scheduling can add latency; do not promise real-time precision. Cancellation is checked before dispatch inside the same serialized gate used for stop.

## Windows interaction

- RegisterHotKey with Ctrl + main period and no-repeat; optionally register numpad decimal separately. Handle conflicts explicitly and unregister on disposal. Verify layouts on Windows, including a German keyboard. No hidden keyboard capture.
- Declare per-monitor DPI awareness before UI creation; use consistent virtual-desktop physical pixel coordinates. Capture the position at activation, including negative coordinates.
- Use conventional Win32 cursor position and SendInput for ordinary desktop single primary-button down/up injection. Read GetSystemMetrics(SM_SWAPBUTTON) at activation: emit physical left down/up for normal mapping and physical right down/up for swapped mapping; check the same physical button with GetAsyncKeyState and release it on partial dispatch. Check the mapping before dispatch and stop if it changes. Batch a virtual desktop absolute move and primary down/up in one SendInput call so other input cannot interleave. Restore the previous position only if the pointer remains at the target. Defer while the primary button is held, the cursor clip excludes the target or AutoClicker covers it. Treat a failed/partial injection as an error and stop; avoid leaving a button held. Account for concurrent user motion (do not blindly restore if movement detected). Validate physical coordinates against current display topology. Stop on display change. No guarantee of clicks into elevated apps, secure desktop, locked sessions or unsupported targets; do not bypass Windows input restrictions.
- Only the supplied dedicated safe test surface receives real integration-test input. Monitor session and display notifications; invalidate the captured target on change and stop. Never resume without explicit activation. Do not click the application's own windows or dispatch when the physical primary button is held. The immediate first click may inherit a physically held Ctrl modifier; do not synthesize keyboard releases. Cursor restoration is best effort; a concurrent pointer move at the instant of dispatch cannot be eliminated.

## GUI and lifecycle

WinForms window with simple original layout, system tray icon and context menu. Phase 02 only: a temporary Simulate button invokes the core with a synthetic coordinate and a no-op sink; it never registers a global shortcut or uses physical mouse input. Phase 03 removes that simulated activation from the production GUI. Activate only with the global hotkey; GUI and tray expose Stop while active, so mouse activation cannot inadvertently target the app's own controls. All UI updates marshalled to UI thread. Hide window on close/minimize; explicit tray Exit shuts down. Notify user of hotkey registration failure so they can recover. Single instance by a named per-session mutex; second launch must not start another worker. No network calls.

## Configuration and startup

Store versioned JSON in %LOCALAPPDATA%\\AutoClicker\\settings.json (not beside the EXE, so portable copies can run from read-only folders). Persist validated interval settings only, using same-directory temporary file, flush and replacement. Debounce edits and flush valid pending settings on hide/exit. Missing config uses defaults; malformed config falls back safely with notice. No active state/coordinates saved. Autostart uses HKCU Run value Fernando3161.AutoClicker with correctly quoted full EXE path and --tray argument. Only explicit checkbox or Use this copy interaction writes or removes the value; login starts stopped without a visible window. Never write HKLM or request admin elevation. Read back changes and recheck on activation. Read Explorer's undocumented per-user StartupApproved Run flags as a best-effort indicator. Display a mixed checkbox for stale, disabled-by-Windows or unknown status and link to Windows Startup apps for user control. Never change approval flags. Disabling removes only this app's own Run entry.

## Build and release

Phase 01 pins SDK and establishes repeatable restore/build/test commands. Phase 05 uses a Windows GitHub Actions runner and scripts/publish-win-x64.ps1: self-contained compressed single-file publish for win-x64 with native libraries bundled/extracted as needed, no trimming or separate PDB. The script checks that publish produces exactly one file, launches a copy of the executable from a fresh path with spaces via a side-effect-free --package-check, then records SHA-256 and build provenance. The check does not open a GUI or inject input. Do not promise zero runtime extraction or zero OS-side state: portable means no setup and no separate runtime, not no configuration files. Avoid trimming until validated for WinForms. Release assets AutoClicker.exe, AutoClicker.exe.sha256 and build-info.txt. After owner acceptance and merge, a manually dispatched draft-release workflow checks the approved CI run's tree against main, verifies checksum/version/source and prepares a draft using the exact accepted binary rather than rebuilding. Public publication requires a separate owner decision. Manual clean Windows 11 test without .NET installed separately is mandatory. Unsigned builds may trigger SmartScreen; do not instruct users to disable protection. Signing and Arm64 are outside v1 unless separately approved.
