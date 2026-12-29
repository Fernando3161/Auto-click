# Phase 06 reliability checks

Use the v1.0.1 Windows x64 candidate for the [full release checklist](phase-05.md), including the matching v1.0.1 artifact and draft version. Record the Windows build, source, checksum and outcomes. Do not publish without approval.

1. Exit older copies. Start with Windows should be clear on a new profile. Enable it and check Windows Settings > Apps > Startup. Turn AutoClicker off there, return to AutoClicker and expect a dash and warning. Use Open Startup apps, enable it and return to see a check. Move the EXE while stopped and exited, launch it and choose Use this copy. Verify the quoted path and --tray.
2. After saving work, sign out and in. Expect one stopped tray instance with no locked target. Clear the checkbox and verify no launch at the next sign-in.
3. Use only [the harmless test page](click-test.html) with the operator ready to cancel. Set 1 s with zero jitter. Hold Ctrl+. at A for several intervals, release, move continuously across A and B, and hold an ordinary key. Expect clicks only at A and no repeat toggles. Switch between two harmless test windows covering the same point. Only the visible surface at A should receive the click.
4. Hold the primary mouse button over a blank test area for several intervals. Expect Running and a waiting notice, then resumption at A on release with no burst. Cover A with AutoClicker and uncover it. Expect the same recovery. Repeat while cancelling with Ctrl+. during the wait. Uncover or release and verify no more clicks for at least three seconds.
5. Repeat with swapped primary buttons and on a negative-coordinate monitor if available. Confirm that locking the session or changing the display layout still stops the run and requires a new activation.
