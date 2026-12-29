# Product description — AutoClicker v1.0

Status: baseline approved by owner on 2026-12-13 (PR #2). Shortcut revised to Ctrl + period on 2026-12-14 (owner feedback, PR #8); all other behavior unchanged. Phase 06 reliability changes requested by owner on 2026-12-29 (issue #13). Primary mouse button semantics clarified on 2026-12-14: honor Windows left/right swap settings.

## Objective

A minimal portable Windows 11 utility for repeating single primary-button clicks at one fixed point, with a configurable delay and optional positive random jitter. Inspired by the general functionality of MurGee AutoClicker; use an original, restrained interface. No installer or separate runtime installation.

## User journey

1. Launch AutoClicker.exe; the app is stopped.
2. Set a base interval B in seconds (e.g. 10.5) and a random delay R in seconds (e.g. 5).
3. Place the pointer at the desired screen location.
4. Press the global Ctrl + period shortcut while any ordinary desktop window has focus. Capture physical screen coordinates and click immediately with the Windows-configured primary mouse button.
5. Repeat single primary-button clicks at the captured location. Moving the pointer does not change that target.
6. Press Ctrl + period again to stop promptly. A later activation captures a new target and clicks immediately.
7. Optionally select Start with Windows; a subsequent login starts the app quietly in the tray, never clicking automatically.

## Requirements and acceptance identifiers

| ID | Requirement |
|---|---|
| R01 | Portable Windows 11 x64 single EXE; no installer, external runtime or admin rights for ordinary use. |
| R02 | Minimal GUI: base seconds, random seconds, current interval range, Start with Windows, Running/Stopped, locked X/Y when running, Stop button (enabled only while active). |
| R03 | Decimal periods accepted independently of Windows locale. Invalid, empty, negative, nonfinite and out-of-range inputs block activation and display an explanation. Proposed guardrails: B >= 0.1 s, R >= 0, B + R <= 86400 s; defaults B = 10, R = 0. |
| R04 | Global Ctrl + period toggles start/stop. Main keyboard period is mandatory; numpad decimal is supported if registration succeeds. Holding a key does not repeatedly toggle. |
| R05 | Activation captures pointer coordinates once; first click uses the configured primary mouse button and is immediate, not after a delay. Mouse motion, held keys and ordinary window switches do not cancel the run or change the locked point. A held primary button, a clipped target or AutoClicker covering it temporarily defers dispatch. Resume automatically without catching up. New activation recaptures. |
| R06 | Every subsequent delay independently samples T = B + U(0,R). For B = 10.5 and R = 5: 10.5–15.5 s; expected delay 13 s. R = 0 yields B exactly. |
| R07 | Stop cancels waiting and prevents any new click after stop is acknowledged; an already-dispatched click cannot be undone. Only one active worker. |
| R08 | Minimize/close hides in tray; tray Open, Stop, Exit. Exit cancels work, releases hotkeys and terminates. Activation is through the global hotkey only, avoiding accidental capture and clicking of the app's own controls. |
| R09 | Store valid settings automatically and restore at next launch; never persist an active session or locked point. |
| R10 | Optional per-user Windows autostart; disabled by default. Enable/disable is explicit and reversible; login starts stopped in tray. Distinguish stale paths and Windows-disabled startup entries from enabled ones and offer recovery. |
| R11 | Single instance per interactive user session; no duplicate workers on repeat launch. |
| R12 | Support ordinary multi-monitor layouts, negative coordinates and Windows DPI scaling. Stop if display topology or primary-button mapping changes during a run, or injection fails; show an actionable status. |

## GUI sketch (not a proprietary interface reproduction)

```
 AutoClicker                           Stopped
 ------------------------------------------------
 Base interval (s)   [ 10.5 ]
 Random delay (s)    [  5.0 ]
 Interval range:      10.5 – 15.5 s
 Locked target:       — 
 [ ] Start with Windows
 Global hotkey:       Ctrl + .
 [                     Stop                  ]
```

Keep labels readable at common scaling factors and states distinguishable without color alone. Disable interval edits while running (change settings after stopping). If hotkey registration fails, expose the failure and prevent activation without a reliable escape path. The hotkey is the sole activation control; the GUI and tray provide redundant Stop controls. This avoids capturing the GUI itself when activating by mouse.

## Scope exclusions

No macros, multiple targets, mouse-movement patterns, click sequences, profiles, scripting, remote control, telemetry, network access, background-window messaging, administrator elevation or evasion of software restrictions. Clicks affect the visible desktop, not a specific application window. If windows move, the screen point stays fixed. The user must choose a harmless target and stop before changing what lies beneath it. Cursor restoration is best effort, not a guarantee of concurrent mouse operation.

See [design](design.md), [plan](roadmap.md) and [test rules](testing.md).
