# Development plan and phase gates

Use sequential testable phases, one issue and one linked PR per phase, following [AGENTS.md](../AGENTS.md). Each implementation phase branches from latest accepted main after the previous phase is merged. Do not precreate stale branches. Each review must identify what works and what remains deliberately unavailable. No implementation in Phase 00.

| Phase / branch | Deliverable | Required exit evidence |
|---|---|---|
| 00 — phase/00-documentation | Product scope, architecture, testing and phase plan | Links resolve; requirements, assumptions and exit criteria cover the brief; owner approves docs. |
| 01 — phase/01-foundation | C# solution, WinForms shell, Core/test projects, pinned SDK, initial Windows CI | Restore/build/test from clean checkout; shell launches/resizes at 100% and 150%; no real mouse input; baseline build artifact and CI log. |
| 02 — phase/02-click-engine | Invariant parsing, delay policy, controller, cancellable scheduler, simulated click sink | Automated tests for min/max validation, 10.5 + 0–5, zero jitter, first immediate click, cancellation, rapid toggling, errors and one worker. No desktop input yet. |
| 03 — phase/03-windows-input | Global hotkey, actual locked-coordinate input adapter, GUI status and Stop control | Safe Windows test window verifies first click, repeated clicks at original coordinates, moving pointer, fresh capture, stop, conflict, key repeat, multi-monitor/DPI. Timing evidence on real Windows. |
| 04 — phase/04-lifecycle | Tray, persistent settings, single instance, opt-in Windows startup | Restart/regression tests; corrupted config, duplicate process, tray open/exit, enable/disable startup, actual sign-out/sign-in and inactive launch. |
| 05 — phase/05-portable-release | Automated publish, final polish, versioned single EXE and checksum | Clean Windows 11 x64 without preinstalled app runtime; run from paths with spaces; no installation/admin; full R01–R12 matrix; inspect release artifact, owner accepts release before publication. |
| 06 — phase/06-reliability | v1.0.1 startup feedback and continuous locked clicking (issue #13) | R01, R04–R07, R10, R12 automated regression, portable package check and [manual verification](../tests/manual/phase-06.md). |

## Review procedure

- Issue records scope, dependencies, requirement IDs and acceptance tests before work begins.
- Each phase ends in a reviewable PR, not self-approval. PR includes actual automated results, manual steps, artifacts, environment and unresolved items.
- Fix defects within the phase; defer new features to a separate planned phase. Never skip an unresolved blocking test.
- Owner reviews with short steps and expected results on GitHub mobile; Windows-dependent checks may require the owner's desktop. Request Windows evidence only where needed.
- Mark a phase complete by merged PR and accepted evidence. Release publication is a separate owner decision.

## Current progress

Phase 00: accepted and merged in PR #2. Phase 01: accepted by owner and merged in PR #4 (owner confirmed revised GUI). Phase 02: accepted and merged in PR #6. Phase 03: accepted and merged in PR #8; owner observed clicking and stop, Chrome context-menu observation later traced by owner to swapped mouse buttons; primary-button mapping corrected in Phase 04 and confirmed working by owner. Full timing/monitor evidence pending final regression. Phase 04: accepted and merged in PR #10; detailed logon measures not independently supplied. Phase 05 merged in PR #12. Phase 06 requested by Fernando in conversation on 2026-12-29 after testing v1.0.0. No release authorization implied.
