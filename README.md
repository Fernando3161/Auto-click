# Auto-click

A minimal portable Windows 11 autoclicker with a locked screen position, immediate first click, randomized positive delay and a global Ctrl + minus shortcut.

**Status:** Phase 01 — application foundation preview. Clicking, global hotkeys, startup and persistence are not implemented yet.

## Build and test

Use the .NET 10 SDK feature band specified in [global.json](global.json), on Windows 11 or a Windows build runner.

```powershell
dotnet restore
dotnet build -c Release --no-restore
dotnet test -c Release --no-build
dotnet run --project src/AutoClick.Windows
```

The preview displays the intended compact GUI in a stopped state with read-only defaults and disabled action controls. It sends no mouse input and registers no hotkey. The [Windows CI workflow](.github/workflows/windows-ci.yml) builds, runs tests and uploads a self-contained x64 preview folder (download and unzip the artifact before running AutoClicker.exe). This is not the final single-file executable. See the [Windows smoke test](tests/manual/phase-01.md).

## Documentation

- [Agent instructions and development workflow](AGENTS.md)
- [Product description and requirements](docs/product.md)
- [Technical design](docs/design.md)
- [Development plan and phase gates](docs/roadmap.md)
- [Test rules and acceptance matrix](docs/testing.md)

Development proceeds through one issue, branch and reviewed pull request per phase. The planned release is a self-contained x64 Windows executable; no installer or separate .NET runtime is required.
