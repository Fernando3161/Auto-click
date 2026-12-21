# Auto-click

A minimal portable Windows 11 autoclicker with a locked screen position, immediate first click, randomized positive delay and a global Ctrl + period shortcut.

**Status:** Phase 05 — v1.0.0 release candidate. Portable compressed single-file packaging implemented; public release awaits acceptance.

## Portable executable

Download the latest accepted [GitHub release](https://github.com/Fernando3161/Auto-click/releases) (once published), or the current Windows CI candidate artifact. Only `AutoClicker.exe` is required to run. The SHA-256 and build metadata are for verification. No installation or separate .NET runtime; native components may extract to the Windows temporary folder. Exit any earlier preview first. Unsigned builds may trigger Windows reputation warnings; do not disable security protections.

## Build and test

Use the .NET 10 SDK feature band specified in [global.json](global.json), on Windows 11 or a Windows build runner.

```powershell
dotnet restore
dotnet build -c Release --no-restore
dotnet test -c Release --no-build
dotnet run --project src/AutoClick.Windows
```

The preview starts stopped. Set decimal intervals (e.g. 10.5 and 5), place the pointer over a harmless target and press Ctrl+. to capture its physical screen position, click immediately and repeat using the configured Windows primary button (left or right physical button). Press Ctrl+. again or click Stop to stop. The main shortcut is mandatory; numpad decimal is optional if available. The app temporarily moves the pointer to the locked coordinates and restores its previous location best effort. The first click may carry the Ctrl modifier while the shortcut is held. Do not test on destructive or sensitive targets. The [Windows CI workflow](.github/workflows/windows-ci.yml) runs tests and publishes a self-contained compressed single-file candidate using `pwsh -File scripts/publish-win-x64.ps1`. The separately uploaded safe click-test.html is for manual verification only. See the [Phase 05 acceptance checklist](tests/manual/phase-05.md).

## Tray and startup

Closing or minimizing hides the window; the tray icon offers Open, Stop and Exit. Exit fully stops clicking and releases the shortcut. Valid intervals are saved under `%LOCALAPPDATA%\\AutoClicker\\settings.json`; target and active state are never saved. Start with Windows is opt-in, registers the current executable path for this user and launches stopped in the tray at login. If the EXE moves, uncheck/re-enable to update the entry. Windows may independently disable startup apps. See [Phase 04 smoke test](tests/manual/phase-04.md).

## Documentation

- [Agent instructions and development workflow](AGENTS.md)
- [Product description and requirements](docs/product.md)
- [Technical design](docs/design.md)
- [Development plan and phase gates](docs/roadmap.md)
- [Test rules and acceptance matrix](docs/testing.md)

Development proceeds through one issue, branch and reviewed pull request per phase. After approval, a manually dispatched [draft release workflow](.github/workflows/draft-release.yml) prepares the exact accepted CI executable; public publication is separately authorized.
