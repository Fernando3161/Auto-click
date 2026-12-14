# AutoClicker v1.0.0

Portable Windows 11 x64 utility. Download AutoClicker.exe, place it in a stable folder and double-click. No installation, separate .NET runtime or administrator rights required for ordinary use.

- User-configurable decimal base interval plus independent positive random delay.
- Global Ctrl+. toggles; first primary click is immediate, then repeats at locked screen coordinates.
- Automatically honors Windows primary mouse button setting (including swapped left/right).
- Stop button and tray Stop; close/minimize hides to tray, Exit terminates.
- Valid interval settings saved per user; opt-in Windows autostart in inactive tray; single instance.
- Self-contained compressed single executable. SHA-256 and source/build metadata supplied separately.

No automatic clicks at launch, no telemetry or networking. Native runtime components may extract to the Windows temporary folder; local settings are saved under %LOCALAPPDATA%\AutoClicker. The application is unsigned; Windows may show a reputation warning. Do not disable operating-system protections. Do not use against elevated/secure desktops or sensitive/destructive controls. Moving the pointer or target window during dispatch may affect results; stop before changing the target surface.

To update from a preview, first Exit the old instance from its tray icon. If you use Start with Windows, uncheck and re-enable after moving the executable to its final folder.
