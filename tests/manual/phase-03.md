# Phase 03 — interactive Windows input smoke

**Real mouse clicks are emitted only after explicit hotkey activation.** Use the supplied click-test.html in an ordinary browser window, keep it visible and unobstructed, and keep the stop shortcut ready. Do not test on real data, purchases, games or destructive controls. CI only uses fake native adapters.

1. Extract preview, launch AutoClicker.exe and open click-test.html separately. Confirm Stopped, shortcut available and 0 clicks. Set base 1 and random 0.5.
2. Place pointer over A in the test page, press Ctrl+. once (release both keys). First primary-button click should occur immediately; after a few seconds A should count up. The first click may carry Ctrl because the hotkey is still physically held.
3. Move pointer to B without clicking manually; A continues counting, B does not. AutoClicker shows locked X/Y. Cursor restoration is best effort; do not move the pointer during a dispatch.
4. Hold Ctrl+. once to stop, release. Wait at least 3 s; A and B must stay unchanged. Reposition to B and activate again, verify B counts and A stays fixed. Stop via shortcut and then independently test the GUI Stop button.
5. Reset the test log only while stopped. Test 1 + 0 and 10.5 + 5; record min/max/mean of successive intervals, sample count, monitor scaling and Windows version. The page logs browser CSS screen coordinates, not necessarily physical pixels at high DPI.
6. With AutoClicker stopped, open a second copy: main shortcut should show unavailable and must not activate. Close the second copy. Try numpad decimal if available. Test invalid inputs, and holding shortcut to verify no key-repeat toggle.
7. If available, move the test page to a second monitor with negative coordinates and differing DPI; repeat. While running in a safe test surface, change display arrangement or lock session, then verify stop and no automatic restart. If test is unsafe on current setup, defer to a controlled VM.
8. Close the app while stopped and while active; verify it terminates and releases the hotkey. Tray and startup are Phase 04.

If Hotkey or mouse input is rejected, report status; do not run elevated or change OS security. If anything unexpected happens, stop at once; Task Manager is the fallback.

Record PASS/FAIL/NOT RUN with actual results. Do not infer results from CI.
