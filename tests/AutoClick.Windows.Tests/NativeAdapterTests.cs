using System.Runtime.InteropServices;
using AutoClick.Core;
using Xunit;

namespace AutoClick.Windows.Tests;

public sealed class NativeAdapterTests
{
    private static readonly ScreenPoint Target = new(-70, 40);
    private static readonly ScreenPoint Other = new(200, 300);

    [Fact]
    public void InputStructureMatchesNativeAbi()
    {
        Assert.Equal(IntPtr.Size == 8 ? 40 : 28, Marshal.SizeOf<NativeMethods.Input>());
        Assert.Equal(IntPtr.Size == 8 ? 8 : 4, Marshal.OffsetOf<NativeMethods.Input>(nameof(NativeMethods.Input.Mouse)).ToInt32());
    }

    [Fact]
    public void ClicksLockedNegativeCoordinateAndRestoresCursor()
    {
        var native = new FakeMouse { Position = Target };
        var input = new WindowsInput(native);
        Assert.Equal(Target, input.Capture());
        native.Position = Other;
        input.TryClick(Target);
        Assert.Equal(Target, Assert.Single(native.Clicks));
        Assert.Equal(new[] { Other }, native.Moves.ToArray());
        Assert.Equal(Other, native.Position);
    }

    [Fact]
    public void FirstClickAlreadyAtTargetDoesNotMove()
    {
        var native = new FakeMouse { Position = Target };
        var input = new WindowsInput(native);
        input.TryClick(input.Capture());
        Assert.Equal(Target, Assert.Single(native.Clicks));
        Assert.Empty(native.Moves);
    }

    [Fact]
    public void UserMovementAfterDispatchIsNotOverwritten()
    {
        var native = new FakeMouse { Position = Target, MoveDuringClick = new(400, 400) };
        var input = new WindowsInput(native);
        input.Capture();
        native.Position = Other;
        input.TryClick(Target);
        Assert.Empty(native.Moves);
        Assert.Equal(new ScreenPoint(400, 400), native.Position);
    }

    [Fact]
    public void RejectsGapBetweenMonitors()
    {
        var native = new FakeMouse { Position = new(-10, 500) };
        Assert.Throws<InvalidOperationException>(() => new WindowsInput(native).Capture());
        Assert.Empty(native.Clicks);
    }

    [Fact]
    public void RejectsOwnWindow()
    {
        var native = new FakeMouse { Position = Target, OwnWindow = true };
        Assert.Throws<InvalidOperationException>(() => new WindowsInput(native).Capture());
        Assert.Empty(native.Clicks);
    }

    [Fact]
    public void RejectsChangedTopologyEvenWhenTargetStillExists()
    {
        var native = new FakeMouse { Position = Target };
        var input = new WindowsInput(native);
        input.Capture();
        native.Monitors = [new(1, -200, 0, 0, 400), new(2, 0, 0, 1600, 900)];
        Assert.Throws<InvalidOperationException>(() => input.TryClick(Target));
        Assert.Empty(native.Clicks);
    }

    [Fact]
    public void InvalidationStopsUntilRecaptured()
    {
        var native = new FakeMouse { Position = Target };
        var input = new WindowsInput(native);
        input.Capture();
        input.Invalidate();
        Assert.Throws<InvalidOperationException>(() => input.TryClick(Target));
        input.TryClick(input.Capture());
        Assert.Single(native.Clicks);
    }

    [Fact]
    public void ClippedTargetDefersClickUntilReachable()
    {
        var native = new FakeMouse { Position = Target };
        var input = new WindowsInput(native);
        input.Capture();
        native.Position = Other;
        native.Clipped = true;
        Assert.False(input.TryClick(Target));
        Assert.Empty(native.Clicks);
        native.Clipped = false;
        Assert.True(input.TryClick(Target));
        Assert.Equal(Target, Assert.Single(native.Clicks));
    }

    [Fact]
    public void OwnWindowCoveringTargetOnlyDefersClick()
    {
        var native = new FakeMouse { Position = Target };
        var input = new WindowsInput(native);
        input.Capture();
        native.OwnWindow = true;
        Assert.False(input.TryClick(Target));
        native.OwnWindow = false;
        Assert.True(input.TryClick(Target));
        Assert.Equal(Target, Assert.Single(native.Clicks));
    }

    [Theory]
    [InlineData(-1920, -180)]
    [InlineData(0, 0)]
    [InlineData(-70, 40)]
    [InlineData(2559, 1439)]
    public void AbsoluteMoveAndClickAreOneOrderedBatch(int x, int y)
    {
        var bounds = new Rectangle(-1920, -180, 4480, 1620);
        var inputs = NativeMouse.ClickInputs(new(x, y), PhysicalMouseButton.Right, bounds);
        Assert.Equal(new uint[] { 0xc001, 0x08, 0x10 }, inputs.Select(i => i.Mouse.Flags));
        Assert.Equal(x, bounds.Left + inputs[0].Mouse.Dx * bounds.Width / 65536);
        Assert.Equal(y, bounds.Top + inputs[0].Mouse.Dy * bounds.Height / 65536);
    }

    [Fact]
    public void MotionImmediatelyBeforeDispatchCannotRedirectClick()
    {
        var native = new FakeMouse { Position = Target, MoveBeforeClick = Other };
        var input = new WindowsInput(native);
        Assert.True(input.TryClick(input.Capture()));
        Assert.Equal(Target, Assert.Single(native.Clicks));
        Assert.Empty(native.Moves);
    }

    [Fact]
    public void DoesNotClickWhilePhysicalButtonHeld()
    {
        var native = new FakeMouse { Position = Target, Held = true };
        var input = new WindowsInput(native);
        input.Capture();
        Assert.False(input.TryClick(Target));
        Assert.Empty(native.Clicks);
        native.Held = false;
        Assert.True(input.TryClick(Target));
        Assert.Equal(Target, Assert.Single(native.Clicks));
    }

    [Theory]
    [InlineData(0u, 0)]
    [InlineData(1u, 0)]
    [InlineData(2u, 1)]
    public void PartialOrRejectedInputStopsAndReleasesIfNeeded(uint returned, int releases)
    {
        var native = new FakeMouse { Position = Target, SendResult = returned };
        var input = new WindowsInput(native);
        input.Capture();
        native.Position = Other;
        Assert.Throws<InvalidOperationException>(() => input.TryClick(Target));
        Assert.Equal(releases, native.Releases);
        Assert.Equal(Other, native.Position);
    }

    [Theory]
    [InlineData(false, 0x01, 0x0002u, 0x0004u)]
    [InlineData(true, 0x02, 0x0008u, 0x0010u)]
    public void PrimaryClickUsesPhysicalButtonMappedByWindows(bool swapped, int key, uint down, uint up)
    {
        var native = new FakeMouse { Position = Target, Swapped = swapped };
        var input = new WindowsInput(native);
        input.TryClick(input.Capture());
        native.Position = Other;
        input.TryClick(Target);
        var expected = swapped ? PhysicalMouseButton.Right : PhysicalMouseButton.Left;
        Assert.Equal(new[] { expected, expected }, native.ClickButtons.ToArray());
        Assert.All(native.CheckedButtons, button => Assert.Equal(expected, button));
        Assert.Equal(key, NativeMouse.VirtualKey(expected));
        Assert.Equal((down, up), NativeMouse.ButtonFlags(expected));
    }

    [Fact]
    public void SwappedPrimaryPartialInputReleasesSamePhysicalButton()
    {
        var native = new FakeMouse { Position = Target, Swapped = true, SendResult = 2 };
        var input = new WindowsInput(native);
        input.Capture();
        Assert.Throws<InvalidOperationException>(() => input.TryClick(Target));
        Assert.Equal(PhysicalMouseButton.Right, Assert.Single(native.ClickButtons));
        Assert.Equal(PhysicalMouseButton.Right, Assert.Single(native.ReleasedButtons));
    }

    [Fact]
    public void SwappedPrimaryHeldDoesNotClick()
    {
        var native = new FakeMouse { Position = Target, Swapped = true, Held = true };
        var input = new WindowsInput(native);
        input.Capture();
        Assert.False(input.TryClick(Target));
        Assert.Equal(PhysicalMouseButton.Right, Assert.Single(native.CheckedButtons));
        Assert.Empty(native.ClickButtons);
    }

    [Fact]
    public void MappingChangeStopsUntilNewActivation()
    {
        var native = new FakeMouse { Position = Target };
        var input = new WindowsInput(native);
        input.Capture();
        native.Swapped = true;
        Assert.Throws<InvalidOperationException>(() => input.TryClick(Target));
        Assert.Empty(native.Clicks);
        input.TryClick(input.Capture());
        Assert.Equal(PhysicalMouseButton.Right, Assert.Single(native.ClickButtons));
    }

    [Fact]
    public void HotkeyRegistersNoRepeatAndReleasesBoth()
    {
        var native = new FakeHotkeys();
        using var hotkeys = new HotkeyRegistration(native);
        hotkeys.Register(123);
        Assert.Equal(new[] {
            (HotkeyRegistration.MainId, 0x4002u, 0xBEu),
            (HotkeyRegistration.NumpadId, 0x4002u, 0x6Eu)
        }, native.Registrations.ToArray());
        Assert.True(hotkeys.Accepts(HotkeyRegistration.MainId));
        Assert.True(hotkeys.Accepts(HotkeyRegistration.NumpadId));
        Assert.False(hotkeys.Accepts(123));
        hotkeys.Dispose();
        Assert.Equal(new[] { HotkeyRegistration.NumpadId, HotkeyRegistration.MainId }, native.Unregistered.ToArray());
        Assert.False(hotkeys.Accepts(HotkeyRegistration.MainId));
    }

    [Fact]
    public void RequiredHotkeyConflictDisablesActivation()
    {
        var native = new FakeHotkeys { Conflict = HotkeyRegistration.MainId };
        using var hotkeys = new HotkeyRegistration(native);
        hotkeys.Register(123);
        Assert.Single(native.Registrations);
        Assert.False(hotkeys.Accepts(HotkeyRegistration.MainId));
        Assert.False(hotkeys.Accepts(HotkeyRegistration.NumpadId));
        Assert.Contains("unavailable", hotkeys.Status);
    }

    [Fact]
    public void OptionalNumpadConflictPreservesMainShortcut()
    {
        var native = new FakeHotkeys { Conflict = HotkeyRegistration.NumpadId };
        using var hotkeys = new HotkeyRegistration(native);
        hotkeys.Register(123);
        Assert.True(hotkeys.Accepts(HotkeyRegistration.MainId));
        Assert.False(hotkeys.Accepts(HotkeyRegistration.NumpadId));
        Assert.Contains("numpad unavailable", hotkeys.Status);
    }

    private sealed class FakeMouse : IMouseNative
    {
        public ScreenPoint Position { get; set; }
        public ScreenPoint? MoveDuringClick { get; init; }
        public MonitorArea[] Monitors { get; set; } = [new(1, -200, 0, 0, 400), new(2, 0, 0, 1920, 1080)];
        public List<ScreenPoint> Moves { get; } = [];
        public List<ScreenPoint> Clicks { get; } = [];
        public bool Clipped { get; set; }
        public ScreenPoint? MoveBeforeClick { get; init; }
        public bool Held { get; set; }
        public bool Swapped { get; set; }
        public List<PhysicalMouseButton> ClickButtons { get; } = [];
        public List<PhysicalMouseButton> CheckedButtons { get; } = [];
        public List<PhysicalMouseButton> ReleasedButtons { get; } = [];
        public bool OwnWindow { get; set; }
        public uint SendResult { get; init; } = 3;
        public int Releases { get; private set; }
        public ScreenPoint GetCursor() => Position;
        public bool SetCursor(ScreenPoint point)
        {
            Moves.Add(point);
            Position = point;
            return true;
        }
        public MonitorArea[] GetMonitors() => Monitors;
        public bool AreButtonsSwapped() => Swapped;
        public bool IsButtonDown(PhysicalMouseButton button) { CheckedButtons.Add(button); return Held; }
        public bool IsOwnWindow(ScreenPoint point) => OwnWindow;
        public bool CanReach(ScreenPoint target) => !Clipped;
        public uint SendClick(ScreenPoint target, PhysicalMouseButton button)
        {
            if (MoveBeforeClick is { } before) Position = before;
            if (SendResult >= 1) Position = target;
            if (SendResult == 3) Clicks.Add(Position);
            ClickButtons.Add(button);
            if (MoveDuringClick is { } point) Position = point;
            return SendResult;
        }
        public bool ReleaseButton(PhysicalMouseButton button) { Releases++; ReleasedButtons.Add(button); return true; }
    }

    private sealed class FakeHotkeys : IHotkeyNative
    {
        public int Conflict { get; init; }
        public List<(int, uint, uint)> Registrations { get; } = [];
        public List<int> Unregistered { get; } = [];
        public bool Register(nint handle, int id, uint modifiers, uint key)
        {
            Registrations.Add((id, modifiers, key));
            return id != Conflict;
        }
        public bool Unregister(nint handle, int id) { Unregistered.Add(id); return true; }
    }
}
