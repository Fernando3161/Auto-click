# Phase 04 — lifecycle and settings smoke

Use the Phase 04 preview on Windows 11. Close any older AutoClicker first. Real clicks are opt-in via Ctrl+. Test only the bundled harmless click-test.html or another dedicated harmless test window. Stop before switching or moving the target window.

1. Open normally, verify Stopped and startup unchecked on a fresh profile. Set 10.5 and 5, wait a second, close X. Verify the window hides, tray icon remains and Open/double-click restores it with the values. Minimize and restore.
2. Launch a second preview while the first is open or hidden. Verify the second exits with an already-running notice and does not create a second worker. The first remains usable. Right-click the tray icon and choose Exit; verify the process and icon disappear. Then relaunch; verify 10.5 and 5, Stopped, no locked point.
3. Change to an invalid interval, Exit and relaunch. Last valid settings must remain. Optional disposable profile test: while exited, temporarily move your own settings file to a backup, create malformed JSON at %LOCALAPPDATA%\AutoClicker\settings.json, launch, verify safe defaults and warning; exit, restore backup if desired.
4. Set 1 and 0.5. Use the bundled harmless test surface; activate on A with Ctrl+., check click count, hide the GUI and stop from tray Stop or Ctrl+.; ensure counts stop. If Chrome context menu appears, stop immediately and record the observation; do not click through a menu. Confirm tray Exit cancels a run and releases the hotkey.
5. Check Start with Windows deliberately. Exit and sign out/in (save your work first); verify one tray icon, no foreground window and Stopped after Open. No clicks or locked target on startup. You can separately test the inactive tray-launch path by running `AutoClicker.exe --tray` while no instance is running, but that does not prove the actual Windows logon registration.
6. Uncheck Start with Windows and Exit, sign out/in again and verify no launch. For relocation, exit, move the preview to a new folder and launch; if a previous startup entry points to old path, warning is shown. Uncheck/recheck to update or keep disabled. Windows startup settings may separately disable a registered entry; respect OS settings.

Settings and autostart are per-user. Startup uses HKCU Run value Fernando3161.AutoClicker only; no elevation. The checkbox reflects this entry, not Windows' independent Startup Apps policy. No tests in CI modify the real registry or inject mouse input.

Report actual outcomes, particularly sign-in and tray stop. Prior Phase 03 Chrome context menu observation is unresolved; repeat only on safe target and record PASS/FAIL/NOT RUN.
