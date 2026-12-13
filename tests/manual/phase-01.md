# Phase 01 — Windows shell smoke test

Status: NOT RUN until a Windows 11 interactive session is available.

1. Unzip the Phase 01 CI artifact `autoclicker-phase01-win-x64` into a folder and launch AutoClicker.exe. This is a preview folder, not the final single-file distribution.
2. Confirm the window opens normally as Stopped, with 10 and 0, interval range 10 s, no target, disabled startup and Stop, and an explicit preview notice.
3. Confirm Ctrl+- does not trigger any click (the hotkey is not registered yet). Close the preview and confirm it exits normally; tray behavior is not implemented yet.
4. Repeat with Windows display scaling at 100% and 150%. Resize the window; check all text is readable and controls are not clipped. Restore prior display settings.
5. Record Windows build, scale values, artifact run/commit, observed results and screenshots if practical. Report FAIL if the shell cannot launch or the required controls cannot be reached.

Do not test injecting clicks; Phase 01 contains no input adapter.
