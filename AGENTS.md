# Working on Auto-click

## Start here

Read [product scope](docs/product.md), [technical design](docs/design.md), [development plan](docs/roadmap.md) and [test rules](docs/testing.md) before changing anything. The product specification is the source of truth for behavior; update it explicitly if owner-approved scope changes. This is a small, original Windows utility, not a clone of another application's UI.

## Phase workflow

Fernando reviews from a phone. Keep one GitHub issue, one phase branch and one linked pull request per phase.

1. Read the issue, existing tree and relevant documentation. Record the outcome, scope, acceptance tests, dependencies and owner approval (GitHub or project conversation).
2. Branch from the latest accepted main as `phase/NN-short-name`. Do not create future implementation branches before their prerequisites are accepted.
3. Implement only that phase. Keep commits coherent, testable and reversible. Never force-push main or commit binaries, credentials, machine-specific settings or build output.
4. Run the phase's automated tests and feasible Windows smoke tests. Record actual commands, outcomes and environment. If Windows testing is unavailable, say so and provide short manual instructions rather than claiming a pass.
5. Open one PR referencing the issue. Include changed files/behavior, test evidence, artifact link if applicable, known limitations and a short mobile-friendly acceptance checklist.
6. Wait for owner review before merging or starting the next phase. Do not publish a release without owner acceptance. Fix review findings on the same branch.

The lead agent owns integration and checks the final diff. If delegation is explicitly authorized, assign bounded outcomes and non-overlapping paths, and require verification evidence. Do not let additional agents change scope.

## Implementation rules

- Use C# and a supported LTS .NET SDK with Windows Forms; pin the SDK when the foundation is implemented. Keep the core independently testable.
- No external services, telemetry, elevated privileges, installers, global low-level hooks unless justified, or unnecessary dependencies.
- Use invariant decimal parsing for seconds. Keep delay calculation and scheduling separate from Windows input. Never let UI input cause a zero-delay flood.
- Activation locks screen coordinates, issues the first click immediately and starts exactly one cancellable loop. A second hotkey press stops it. Every launch starts inactive.
- Test real input only in a dedicated harmless test window, with the operator aware and able to stop. CI must never inject input into an arbitrary foreground application.
- Keep documentation and test traceability current; no invented test results. See [testing](docs/testing.md) for the definition of done.

## Repository navigation

- `docs/`: product, design, phase plan and acceptance rules.
- `src/`, `tests/`, `.github/workflows/`: planned paths introduced by implementation phases.
- `README.md`: project entry point; update usage and build instructions once those features exist.
