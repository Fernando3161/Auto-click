using System.ComponentModel;
using System.Runtime.InteropServices;
using AutoClick.Core;

namespace AutoClick.Windows;

internal sealed class NativeMouse : IMouseNative
{
    public ScreenPoint GetCursor()
    {
        if (!NativeMethods.GetCursorPos(out var point))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not read the cursor position.");
        return new(point.X, point.Y);
    }

    public bool SetCursor(ScreenPoint point) => NativeMethods.SetCursorPos(point.X, point.Y);

    public MonitorArea[] GetMonitors()
    {
        var monitors = new List<MonitorArea>();
        NativeMethods.MonitorEnumProc collect = (nint monitor, nint _, ref NativeMethods.Rect rect, nint data) =>
        {
            monitors.Add(new(monitor, rect.Left, rect.Top, rect.Right, rect.Bottom));
            return true;
        };
        if (!NativeMethods.EnumDisplayMonitors(0, 0, collect, 0))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not enumerate displays.");
        return monitors.ToArray();
    }

    public bool AreButtonsSwapped() => NativeMethods.GetSystemMetrics(NativeMethods.SmSwapButton) != 0;

    public bool IsButtonDown(PhysicalMouseButton button) =>
        (NativeMethods.GetAsyncKeyState(VirtualKey(button)) & 0x8000) != 0;

    internal static int VirtualKey(PhysicalMouseButton button) => button switch
    {
        PhysicalMouseButton.Left => 0x01,
        PhysicalMouseButton.Right => 0x02,
        _ => throw new ArgumentOutOfRangeException(nameof(button))
    };

    public bool IsOwnWindow(ScreenPoint point)
    {
        var window = NativeMethods.WindowFromPoint(new NativeMethods.Point { X = point.X, Y = point.Y });
        if (window == 0)
            return false;
        NativeMethods.GetWindowThreadProcessId(window, out var pid);
        return pid == (uint)Environment.ProcessId;
    }

    internal static (uint Down, uint Up) ButtonFlags(PhysicalMouseButton button) => button switch
    {
        PhysicalMouseButton.Left => (NativeMethods.MouseLeftDown, NativeMethods.MouseLeftUp),
        PhysicalMouseButton.Right => (NativeMethods.MouseRightDown, NativeMethods.MouseRightUp),
        _ => throw new ArgumentOutOfRangeException(nameof(button))
    };

    public uint SendClick(PhysicalMouseButton button)
    {
        var (down, up) = ButtonFlags(button);
        return Send(down, up);
    }

    public bool ReleaseButton(PhysicalMouseButton button) => Send(ButtonFlags(button).Up) == 1;

    private static uint Send(params uint[] flags)
    {
        var inputs = flags.Select(flag => new NativeMethods.Input
        {
            Type = 0,
            Mouse = new NativeMethods.MouseInput { Flags = flag }
        }).ToArray();
        return NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<NativeMethods.Input>());
    }
}

internal sealed class NativeHotkeys : IHotkeyNative
{
    public bool Register(nint handle, int id, uint modifiers, uint key) =>
        NativeMethods.RegisterHotKey(handle, id, modifiers, key);
    public bool Unregister(nint handle, int id) => NativeMethods.UnregisterHotKey(handle, id);
}

internal static class NativeMethods
{
    internal const uint MouseLeftDown = 0x0002;
    internal const uint MouseLeftUp = 0x0004;
    internal const uint MouseRightDown = 0x0008;
    internal const uint MouseRightUp = 0x0010;
    internal const int SmSwapButton = 23;

    [StructLayout(LayoutKind.Sequential)]
    internal struct Point { public int X; public int Y; }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Rect { public int Left; public int Top; public int Right; public int Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MouseInput
    {
        public int Dx;
        public int Dy;
        public uint MouseData;
        public uint Flags;
        public uint Time;
        public nuint ExtraInfo;
    }

    // MouseInput is the largest member of the native INPUT union on x86/x64.
    [StructLayout(LayoutKind.Sequential)]
    internal struct Input
    {
        public uint Type;
        public MouseInput Mouse;
    }

    [return: MarshalAs(UnmanagedType.Bool)]
    internal delegate bool MonitorEnumProc(nint monitor, nint dc, ref Rect rect, nint data);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool EnumDisplayMonitors(nint dc, nint clip, MonitorEnumProc callback, nint data);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetCursorPos(out Point point);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    internal static extern short GetAsyncKeyState(int key);

    [DllImport("user32.dll")]
    internal static extern int GetSystemMetrics(int index);

    [DllImport("user32.dll")]
    internal static extern nint WindowFromPoint(Point point);

    [DllImport("user32.dll")]
    internal static extern uint GetWindowThreadProcessId(nint window, out uint processId);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern uint SendInput(uint count, [In] Input[] inputs, int size);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool RegisterHotKey(nint window, int id, uint modifiers, uint key);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool UnregisterHotKey(nint window, int id);
}
