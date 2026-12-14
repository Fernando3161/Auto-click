# Auto-click

A minimal portable Windows 11 autoclicker with a locked screen position, immediate first click, randomized positive delay and a global Ctrl + period shortcut.

**Status:** Phase 04 — lifecycle preview. Real clicks, global shortcut, tray, settings, single instance and opt-in startup are implemented. Final single-file packaging remains Phase 05.

## Build and test

Use the .NET 10 SDK feature band specified in [global.json](global.json), on Windows 11 or a Windows build runner.

```powershell
dotnet restore
dotnet build -c Release --no-restore
dotnet test -c Release --no-build
dotnet run --project src/AutoClick.Windows
```

The preview starts stopped. Set decimal intervals (e.g. 10.5 and 5), place the pointer over a harmless target and press Ctrl+. to capture its physical screen position, click immediately and repeat using the configured Windows primary button (left or right physical button). Press Ctrl+. again or click Stop to stop. The main shortcut is mandatory; numpad decimal is optional if available. The app temporarily moves the pointer to the locked coordinates and restores its previous location best effort. The first click may carry the Ctrl modifier while the shortcut is held. Do not test on destructive or sensitive targets. The [Windows CI workflow](.github/workflows/windows-ci.yml) builds, runs tests and uploads a self-contained x64 preview folder (download and unzip the artifact before running AutoClicker.exe). This is not the final single-file executable. See the [Phase 03 Windows smoke test](tests/manual/phase-03.md) and the bundled click-test.html.

## Tray and startup

Closing or minimizing hides the window; the tray icon offers Open, Stop and Exit. Exit fully stops clicking and releases the shortcut. Valid intervals are saved under `%LOCALAPPDATA%\\AutoClicker\\settings.json`; target and active state are never saved. Start with Windows is opt-in, registers the current executable path for this user and launches stopped in the tray at login. If the EXE moves, uncheck/re-enable to update the entry. Windows may independently disable startup apps. See [Phase 04 smoke test](tests/manual/phase-04.md).

## Documentation

- [Agent instructions and development workflow](AGENTS.md)
- [Product description and requirements](docs/product.md)
- [Technical design](docs/design.md)
- [Development plan and phase gates](docs/roadmap.md)
- [Test rules and acceptance matrix](docs/testing.md)

Development proceeds through one issue, branch and reviewed pull request per phase. The planned release is a self-contained x64 Windows executable; no installer or separate .NET runtime is required.
