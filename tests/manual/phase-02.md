# Phase 02 — simulation preview

No desktop automation is implemented. The preview uses a synthetic coordinate (-100, 200) and a no-op click sink; it cannot move your pointer or click other windows. Ctrl+- is not registered yet.

1. Launch the preview and verify Stopped, default 10 and 0, 10 s range.
2. Enter 10.5 and 5; range should read 10.5–15.5 s. Try 10,5 and 0.01, which must disable Simulate and show validation feedback. Restore valid values.
3. Select 1 and 0.5; click Simulate. Status changes to Simulating, target displays (-100, 200), count is at least one immediately, and rises about once per 1–1.5 seconds. Input fields lock.
4. Click Stop during a wait. Count stops; wait three seconds and verify no increase. Settings unlock and target clears.
5. Simulate again; count restarts at one. Close while simulating. The process exits. No physical mouse actions occur.

Record the preview artifact/commit and pass/fail for the above. Precise timing and actual mouse input acceptance belong to Phase 03.
