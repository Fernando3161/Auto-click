# Test rules and acceptance matrix

## Principles

Use deterministic unit tests for pure logic and controller behavior. Use fakes for time, random numbers, cursor position, input sink, persistence and startup access. Do not inject real clicks or change the host registry from unattended CI. Separate automated Windows adapter checks from operator-assisted smoke tests. Treat missing evidence as NOT RUN, not PASS. Avoid flaky wall-clock assertions in unit tests.

## Build and test commands

- `dotnet restore`
- `dotnet build -c Release --no-restore`
- `dotnet test -c Release --no-build`
- Phase 05: `pwsh -File scripts/publish-win-x64.ps1` produces and verifies a single self-contained compressed EXE and checksum in a fresh output directory.

Commands are executed by CI; actual evidence is recorded for each PR. CI must run on a pinned/recorded supported Windows runner, report test results and produce a phase artifact where applicable.

## Requirements matrix

| ID | Automated evidence (A) | Windows/manual evidence (M) |
|---|---|---|
| R01 | Publish job verifies exactly one EXE, version, checksum and headless isolated-package launch | Clean Windows 11 x64 VM, ordinary user, no installed app/runtime prerequisite; launch from folder with spaces and read-only executable folder. |
| R02 | View-model enabled/disabled states, labels/range | Check compact GUI, readable on 100/125/150/200% DPI; status, X/Y, range and explicit stop visible. |
| R03 | Test 10.5 under en-US and de-DE; reject blank, comma, NaN, infinity, scientific notation, negative, B < 0.1, B+R > 86400; accept boundary and zero R. | Invalid GUI input cannot start; valid settings can. |
| R04 | Adapter conflict/error and toggle dispatch tests | Ctrl+. from another ordinary window; held key toggles once; main period on German layout; numpad shortcut if registered; conflict reported. |
| R05 | Fake cursor changes after start; target remains original; new activation captures again; first sink call before any wait | Use dedicated click counter at target A, move pointer to B, verify clicks only at A, stop/restart at B. |
| R06 | Fake random samples 0, 0.5, just below 1 produce expected bounds; R=0 exact; fresh RNG call each interval; seeded distribution sanity check | Record timestamps for a 10.5 + 0–5 run; use a shorter interval test for repeatability. Inspect delay range and scheduler jitter; document any overshoot. |
| R07 | Cancellation during a long wait; repeated toggles; in-flight click synchronization; sink failure; no clicks after stop acknowledgement; no catch-up | Press stop while waiting, verify no new click; repeat start/stop quickly; stop while GUI hidden. |
| R08 | State transitions and disposal | Close/minimize to tray; reopen; tray Stop; exit while active; confirm no remaining worker/process or registered hotkey. |
| R09 | Atomic config save, missing/corrupt/unknown version, invalid data, valid reload | Change values, exit/relaunch; see persisted values but stopped state and no locked target. |
| R10 | Fake registration quoting, enable/disable, access failure, stale path, ignored writes and Windows approval states | Enable, sign out/in, verify one stopped tray instance; disable and verify no launch next sign-in; relocate and re-enable if needed. |
| R11 | Simulated duplicate instance policy | Launch twice (including during active run); no duplicate worker/process remains. |
| R12 | Negative coordinates, bounds, topology change, primary-button mapping, held-button and partial release tests through fake adapter | Use two monitors with differing scaling and one negative-coordinate display; click correct target; unplug/rearrange or lock session and verify safe stop; confirm no automatic restart. Test both Windows primary-button settings on the harmless surface. |

## Safe manual input procedure (Phase 03 onward)

1. Use an ordinary Windows 11 desktop or disposable VM and open a dedicated test window that logs each primary-click coordinate and monotonic timestamp; no destructive actions or other applications under the target.
2. Start with base 1 s, jitter 0.5 s, and keep hands ready for Ctrl+. to stop. Confirm the test window is in front before activation.
3. Activate at A, verify the first click without the interval delay, then move the mouse to B. Confirm subsequent clicks land at A. Stop while waiting, wait at least the maximum interval plus margin, and confirm no additional clicks.
4. Reactivate at B, check new lock; repeat with jitter 0 and with B=10.5, R=5. Check behavior on a second monitor and during failure cases.
5. In Phase 03 close the window (tray exit is available from Phase 04); confirm the process is gone. If anything behaves unexpectedly, stop immediately; use Task Manager to terminate only if needed.

For timing evidence report sample count, requested range, observed min/max/mean, Windows/CPU context and timestamp source. Proposed ordinary idle-machine smoke targets: first click within 250 ms of recognized hotkey; stop acknowledgement within 250 ms during a wait; typical measured intervals within nominal bounds plus 250 ms scheduling allowance. These are diagnostic targets, not hard real-time guarantees. Investigate missed/extra clicks and systematic early intervals; never hide OS jitter by altering the configured interval.

See the [Phase 06 regression checklist](../tests/manual/phase-06.md) and [full release checklist](../tests/manual/phase-05.md). R05/R07/R12 also cover one absolute move and click batch, temporary blocks, cancellation during a retry and recovery without bursts.

## Evidence and definition of done

For every phase PR record:
- Requirement IDs and exact commands/commit/runner/SDK version.
- PASS / FAIL / NOT RUN and concise observed results, with logs or screenshots if useful.
- Expected vs actual, reproduction steps for defects and impact on release.
- Which tests need owner Windows verification and how to perform them safely.
- No untracked generated binaries or sensitive data in the diff.

Blocking defects include accidental start on launch, wrong coordinate, a new click after stop acknowledgement, duplicate loops, inability to stop, unsafe invalid configuration, and failed portable launch. No release while any required R01–R12 acceptance is unresolved. Owner approval required for phase merge and separate release publication.
