# Phase 05 — release acceptance

Status: manual final candidate checks pending. Automated CI and headless package check are separate evidence; neither proves the real GUI or a clean Windows VM.

## Portable candidate

1. Download CI artifact AutoClicker-v1.0.0-win-x64; extract only AutoClicker.exe to a stable folder with spaces in its name. No DLLs, installer or separate .NET install. Verify the checksum against AutoClicker.exe.sha256 (PowerShell: `Get-FileHash .\AutoClicker.exe -Algorithm SHA256`).
2. Exit any earlier preview using tray Exit. On a clean Windows 11 x64 desktop/VM with no separately installed .NET 10 Desktop Runtime, launch as ordinary user. Verify GUI starts Stopped, no target/clicks, Ctrl+. is available, readable at normal and higher DPI. Repeat from a folder not writable by ordinary user if available (settings/cache remain in per-user directories). Do not disable Windows security if reputation warning occurs.
3. Use the separate safe click-test.html artifact. With Windows primary button set to your usual configuration, test 1 + 0.5 on target A, move pointer to B without changing the visible surface, confirm only A increments and secondary events stay zero. Stop, wait 3 s, verify stable count; recapture B and test GUI Stop. If available, test opposite primary setting in a controlled environment, restoring original mouse setting afterward.
4. Test 10.5 + 5 for several intervals, record min/max/mean/sample count; set random=0 and repeat fixed delays. Invalid inputs block activation. Hold shortcut once, verify no key-repeat toggling. Verify pause cancellation and no extra click after acknowledged stop.
5. On mixed-DPI/negative-coordinate displays if available, repeat. Stop on topology or session change, no automatic resume. If unavailable, mark NOT RUN.
6. Verify close/minimize hides, tray Open/Stop/Exit, duplicate launch rejection, valid settings persist, invalid/corrupt config handled as in Phase 04 checklist.
7. Optional explicit startup verification: check Start with Windows, sign out/in after saving work, verify one stopped hidden tray instance; uncheck then sign out/in again, verify no startup. Check relocation warning if enabled, update registration path deliberately. Do not assume logon test passed merely because --tray works.

## Release decision

Record requirement IDs R01–R12, observed PASS/FAIL/NOT RUN, candidate run ID, source commit, checksum, Windows version and any outstanding evidence. Owner must explicitly approve Phase 05 and authorize publication. Unresolved blocking checks preclude release; no silent substitution of a fresh build.

After owner acceptance, merge Phase 05. The manually dispatched **Prepare approved draft release** workflow on main takes the accepted successful push CI run ID, compares its tree with the merged main tree, downloads and checksum-verifies the exact candidate, checks its version, and makes a draft v1.0.0 GitHub release. No public publication is automatic; verify the draft and obtain owner release authorization before publication. Draft assets: AutoClicker.exe, AutoClicker.exe.sha256, build-info.txt.
