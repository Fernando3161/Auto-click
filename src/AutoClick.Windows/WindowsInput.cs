using AutoClick.Core;

namespace AutoClick.Windows;

internal readonly record struct MonitorArea(nint Id, int Left, int Top, int Right, int Bottom)
{
    public bool Contains(ScreenPoint point) =>
        point.X >= Left && point.X < Right && point.Y >= Top && point.Y < Bottom;
}

internal enum PhysicalMouseButton { Left, Right }

internal interface IMouseNative
{
    ScreenPoint GetCursor();
    bool SetCursor(ScreenPoint point);
    MonitorArea[] GetMonitors();
    bool AreButtonsSwapped();
    bool IsButtonDown(PhysicalMouseButton button);
    bool IsOwnWindow(ScreenPoint point);
    bool CanReach(ScreenPoint target);
    uint SendClick(ScreenPoint target, PhysicalMouseButton button);
    bool ReleaseButton(PhysicalMouseButton button);
}

/// <summary>Uses physical virtual-desktop pixels; no background-window messages.</summary>
internal sealed class WindowsInput(IMouseNative native) : ICursorProvider, IClickSink
{
    private MonitorArea[]? capturedLayout;
    private ScreenPoint capturedTarget;
    private PhysicalMouseButton capturedPrimary;
    private long generation;
    private long capturedGeneration;

    public void Invalidate() => Interlocked.Increment(ref generation);

    public ScreenPoint Capture()
    {
        capturedGeneration = Volatile.Read(ref generation);
        var layout = GetLayout();
        var point = native.GetCursor();
        ValidatePoint(point, layout);
        if (native.IsOwnWindow(point))
            throw new InvalidOperationException("Choose a target outside AutoClicker.");
        capturedPrimary = PrimaryButton();
        capturedLayout = layout;
        capturedTarget = point;
        return point;
    }

    public bool TryClick(ScreenPoint target)
    {
        if (capturedLayout is null || target != capturedTarget)
            throw new InvalidOperationException("No matching locked target. Capture again.");
        CheckLayout(target);
        if (native.IsOwnWindow(target) || !native.CanReach(target) || native.IsButtonDown(capturedPrimary))
            return false;

        var original = native.GetCursor();
        var sent = native.SendClick(target, capturedPrimary);
        try
        {
            if (sent == 3)
                return true;
            // Only a move followed by a down leaves a button to release.
            var released = sent != 2 || native.ReleaseButton(capturedPrimary);
            throw new InvalidOperationException(released
                ? "Windows rejected or partially accepted the click. Stopped."
                : "Windows rejected the release event. Release the mouse button manually. Stopped.");
        }
        finally
        {
            // Best effort only: never deliberately overwrite a detected user move.
            if (sent != 0 && original != target)
            {
                try
                {
                    if (native.GetCursor() == target)
                        native.SetCursor(original);
                }
                catch (Exception)
                {
                    // A changed desktop may prevent restoration; preserve the original error.
                }
            }
        }
    }

    private MonitorArea[] GetLayout() => native.GetMonitors().OrderBy(m => m.Id.ToInt64()).ToArray();

    private PhysicalMouseButton PrimaryButton() => native.AreButtonsSwapped()
        ? PhysicalMouseButton.Right : PhysicalMouseButton.Left;

    private void CheckLayout(ScreenPoint point)
    {
        if (capturedGeneration != Volatile.Read(ref generation))
            throw new InvalidOperationException("Display or session changed. Start again.");
        var current = GetLayout();
        if (!current.SequenceEqual(capturedLayout!))
            throw new InvalidOperationException("Monitor layout changed. Start again.");
        ValidatePoint(point, current);
        if (PrimaryButton() != capturedPrimary)
            throw new InvalidOperationException("Primary mouse button setting changed. Start again.");
    }

    private static void ValidatePoint(ScreenPoint point, MonitorArea[] layout)
    {
        if (!layout.Any(monitor => monitor.Contains(point)))
            throw new InvalidOperationException("Target is outside the available displays.");
    }
}
