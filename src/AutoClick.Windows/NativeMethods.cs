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

    public bool CanReach(ScreenPoint target)
    {
        if (!NativeMethods.GetClipCursor(out var clip))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not check the cursor bounds.");
        return target.X >= clip.Left && target.X < clip.Right && target.Y >= clip.Top && target.Y < clip.Bottom;
    }

    public uint SendClick(ScreenPoint target, PhysicalMouseButton button)
    {
        var desktop = new Rectangle(
            NativeMethods.GetSystemMetrics(76), NativeMethods.GetSystemMetrics(77), // SM_X/YVIRTUALSCREEN
            NativeMethods.GetSystemMetrics(78), NativeMethods.GetSystemMetrics(79)); // SM_CX/CYVIRTUALSCREEN
        return Send(ClickInputs(target, button, desktop));
    }

    internal static NativeMethods.Input[] ClickInputs(ScreenPoint target, PhysicalMouseButton button, Rectangle desktop)
    {
        // Aim at the center of the pixel in Windows' 16-bit absolute coordinate space.
        static int Normalize(int offset, int extent)
        {
            if (extent is <= 0 or > 65536 || offset < 0 || offset >= extent)
                throw new InvalidOperationException("Cannot address the target on this desktop.");
            return (int)((2L * offset + 1) * 32768 / extent);
        }

        var (down, up) = ButtonFlags(button);
        var move = MouseEvent(0x8000 | 0x4000 | 0x0001); // ABSOLUTE | VIRTUALDESK | MOVE
        move.Mouse.Dx = Normalize(target.X - desktop.Left, desktop.Width);
        move.Mouse.Dy = Normalize(target.Y - desktop.Top, desktop.Height);
        // One SendInput batch prevents physical motion between targeting and pressing.
        return [move, MouseEvent(down), MouseEvent(up)];
    }

    public bool ReleaseButton(PhysicalMouseButton button) => Send([MouseEvent(ButtonFlags(button).Up)]) == 1;

    private static NativeMethods.Input MouseEvent(uint flags) => new()
    {
        Mouse = new NativeMethods.MouseInput { Flags = flags }
    };

    private static uint Send(NativeMethods.Input[] inputs) =>
        NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<NativeMethods.Input>());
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

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetClipCursor(out Rect rect);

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
