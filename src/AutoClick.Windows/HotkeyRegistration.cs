namespace AutoClick.Windows;

internal interface IHotkeyNative
{
    bool Register(nint handle, int id, uint modifiers, uint key);
    bool Unregister(nint handle, int id);
}

internal sealed class HotkeyRegistration(IHotkeyNative native) : IDisposable
{
    internal const int Message = 0x0312;
    internal const int MainId = 0x4101;
    internal const int NumpadId = 0x4102;
    internal const uint Modifiers = 0x0002 | 0x4000; // CTRL | NOREPEAT
    internal const uint Period = 0xBE;
    internal const uint DecimalKey = 0x6E;

    private nint handle;
    public bool MainRegistered { get; private set; }
    public bool NumpadRegistered { get; private set; }
    public string Status => !MainRegistered
        ? "Ctrl+. unavailable. Close conflicting apps and restart."
        : NumpadRegistered ? "Ctrl + .  /  Ctrl + Num decimal" : "Ctrl + .  (numpad unavailable)";

    public void Register(nint window)
    {
        Dispose();
        if (window == 0)
            return;
        handle = window;
        MainRegistered = native.Register(window, MainId, Modifiers, Period);
        if (MainRegistered)
            NumpadRegistered = native.Register(window, NumpadId, Modifiers, DecimalKey);
    }

    public bool Accepts(int id) => MainRegistered &&
        (id == MainId || (id == NumpadId && NumpadRegistered));

    public void Dispose()
    {
        if (NumpadRegistered)
            native.Unregister(handle, NumpadId);
        if (MainRegistered)
            native.Unregister(handle, MainId);
        NumpadRegistered = false;
        MainRegistered = false;
        handle = 0;
    }
}
