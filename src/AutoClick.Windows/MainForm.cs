using System.Globalization;
using AutoClick.Core;
using Microsoft.Win32;

namespace AutoClick.Windows;

internal sealed class MainForm : Form
{
    private static readonly Size InitialClientSize = new(500, 300);
    private static readonly Size MinimumClientSize = new(460, 300);

    private readonly WindowsInput input = new(new NativeMouse());
    private readonly ClickController controller;
    private readonly HotkeyRegistration hotkeys = new(new NativeHotkeys());
    private readonly Label hotkeyStatus = FieldLabel("Unavailable");
    private string? systemNotice;
    private bool monitoring;
    private bool initialized;
    private bool closing;
    private int sessionLocked;
    private readonly System.Windows.Forms.Timer refreshTimer = new() { Interval = 100 };
    private readonly TextBox baseField = new();
    private readonly TextBox randomField = new();
    private readonly Label status = FieldLabel("Stopped");
    private readonly Label range = FieldLabel("10 s");
    private readonly Label lockedTarget = FieldLabel("—");
    private readonly Label notice = new() { AutoSize = true, Margin = new Padding(3, 4, 3, 4) };
    private readonly Button stop = new() { Text = "Stop", AutoSize = true, Dock = DockStyle.Fill };

    public MainForm()
    {
        controller = new(input, input, new IntervalPolicy(new SystemRandomSource()), new SystemClickDelay());
        Text = "AutoClicker";
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = InitialClientSize;

        var defaults = ClickSettings.Default;
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(14),
            ColumnCount = 2,
            RowCount = 9
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        for (var i = 0; i < 9; i++)
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        layout.Controls.Add(new Label
        {
            Text = "AutoClicker",
            AutoSize = true,
            Margin = new Padding(3, 4, 3, 10),
            Font = new Font(Font, FontStyle.Bold)
        }, 0, 0);
        status.Anchor = AnchorStyles.Right;
        layout.Controls.Add(status, 1, 0);

        AddField(layout, 1, "Base interval (s)", defaults.BaseSeconds, baseField);
        AddField(layout, 2, "Random delay (s)", defaults.RandomSeconds, randomField);
        layout.Controls.Add(FieldLabel("Interval range"), 0, 3);
        layout.Controls.Add(range, 1, 3);
        layout.Controls.Add(FieldLabel("Locked target"), 0, 4);
        layout.Controls.Add(lockedTarget, 1, 4);
        Span(layout, new CheckBox
        {
            Text = "Start with Windows",
            Checked = false,
            Enabled = false,
            AutoSize = true,
            Margin = new Padding(3, 6, 3, 6)
        }, 5);
        layout.Controls.Add(FieldLabel("Global shortcut"), 0, 6);
        layout.Controls.Add(hotkeyStatus, 1, 6);
        Span(layout, stop, 7);
        Span(layout, notice, 8);
        Controls.Add(layout);

        baseField.TextChanged += (_, _) => RefreshView();
        randomField.TextChanged += (_, _) => RefreshView();
        stop.Click += async (_, _) => await StopAndRefreshAsync();
        refreshTimer.Tick += (_, _) => RefreshView();
        RefreshView();
        refreshTimer.Start();
    }

    // Establish the minimum after WinForms has selected the monitor and scaled the form.
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ApplyMinimumSize();
        ClientSize = ScaleForCurrentDpi(InitialClientSize);
        initialized = true;
        try
        {
            SystemEvents.DisplaySettingsChanged += OnDisplayChange;
            SystemEvents.SessionSwitch += OnSessionSwitch;
            monitoring = true;
            hotkeys.Register(Handle);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.ExternalException)
        {
            SystemEvents.DisplaySettingsChanged -= OnDisplayChange;
            SystemEvents.SessionSwitch -= OnSessionSwitch;
            monitoring = false;
            hotkeys.Dispose();
            systemNotice = "System monitoring unavailable. Restart AutoClicker.";
        }
        RefreshView();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (initialized && monitoring && !closing)
            hotkeys.Register(Handle);
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        if (initialized)
        {
            hotkeys.Dispose();
            input.Invalidate();
            controller.StopAsync().GetAwaiter().GetResult();
        }
        base.OnHandleDestroyed(e);
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == HotkeyRegistration.Message && initialized && !closing &&
            hotkeys.Accepts(message.WParam.ToInt32()))
        {
            if (controller.Snapshot.State != ClickState.Stopped)
                _ = StopAndRefreshAsync();
            else if (Volatile.Read(ref sessionLocked) == 0 &&
                ClickSettings.TryParse(baseField.Text, randomField.Text, out var settings, out _))
            {
                systemNotice = null;
                controller.Start(settings);
                RefreshView();
            }
            else
                RefreshView();
            return;
        }
        base.WndProc(ref message);
    }

    private async Task StopAndRefreshAsync()
    {
        var pending = controller.StopAsync();
        if (!closing)
            RefreshView();
        await pending;
        if (!closing && !IsDisposed)
            RefreshView();
    }

    private void OnDisplayChange(object? sender, EventArgs e) =>
        InvalidateRun("Display changed. Press Ctrl+- to capture a new target.");

    private void OnSessionSwitch(object? sender, SessionSwitchEventArgs e)
    {
        if (e.Reason is SessionSwitchReason.SessionLock or SessionSwitchReason.SessionLogoff
            or SessionSwitchReason.ConsoleDisconnect or SessionSwitchReason.RemoteDisconnect)
        {
            Volatile.Write(ref sessionLocked, 1);
            InvalidateRun("Session changed. Stopped.");
        }
        else if (e.Reason is SessionSwitchReason.SessionUnlock or SessionSwitchReason.SessionLogon
            or SessionSwitchReason.ConsoleConnect or SessionSwitchReason.RemoteConnect)
            Volatile.Write(ref sessionLocked, 0);
    }

    private void InvalidateRun(string reason)
    {
        input.Invalidate();
        try
        {
            if (IsHandleCreated && !IsDisposed)
                BeginInvoke((Action)(() =>
                {
                    if (closing || IsDisposed)
                        return;
                    if (controller.Snapshot.State != ClickState.Stopped)
                    {
                        systemNotice = reason;
                        _ = StopAndRefreshAsync();
                    }
                }));
        }
        catch (InvalidOperationException)
        {
            // The form is closing or recreating its window; destruction also stops the worker.
        }
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        if (IsHandleCreated && !IsDisposed)
            BeginInvoke((Action)ApplyMinimumSize);
    }

    private Size ScaleForCurrentDpi(Size logicalSize) => new(
        (int)Math.Ceiling(logicalSize.Width * DeviceDpi / 96.0),
        (int)Math.Ceiling(logicalSize.Height * DeviceDpi / 96.0));

    private void ApplyMinimumSize()
    {
        if (IsDisposed || !IsHandleCreated)
            return;
        MinimumSize = SizeFromClientSize(ScaleForCurrentDpi(MinimumClientSize));
        Size = new Size(Math.Max(Width, MinimumSize.Width), Math.Max(Height, MinimumSize.Height));
    }

    private void RefreshView()
    {
        var snapshot = controller.Snapshot;
        var active = snapshot.State != ClickState.Stopped;
        var valid = ClickSettings.TryParse(baseField.Text, randomField.Text, out var settings, out var error);
        baseField.ReadOnly = active;
        randomField.ReadOnly = active;
        stop.Enabled = active;
        status.Text = snapshot.State.ToString();
        hotkeyStatus.Text = hotkeys.MainRegistered ? hotkeys.Status : "Unavailable";
        lockedTarget.Text = snapshot.Target is { } point ? $"({point.X}, {point.Y})" : "—";
        range.Text = valid
            ? settings.RandomSeconds == 0
                ? $"{Format(settings.BaseSeconds)} s"
                : $"{Format(settings.BaseSeconds)}–{Format(settings.MaximumSeconds)} s"
            : "Invalid";
        notice.Text = !hotkeys.MainRegistered ? systemNotice ?? hotkeys.Status
            : !valid ? error : snapshot.Error ?? systemNotice ?? $"Clicks: {snapshot.ClickCount}  |  Ctrl+- toggles";
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (e.Cancel)
            return;
        closing = true;
        hotkeys.Dispose();
        controller.StopAsync().GetAwaiter().GetResult();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (monitoring)
        {
            SystemEvents.DisplaySettingsChanged -= OnDisplayChange;
            SystemEvents.SessionSwitch -= OnSessionSwitch;
            monitoring = false;
        }
        refreshTimer.Stop();
        refreshTimer.Dispose();
        // The core worker never uses the UI synchronization context.
        controller.DisposeAsync().AsTask().GetAwaiter().GetResult();
        base.OnFormClosed(e);
    }

    private static string Format(decimal value) => value.ToString("0.############################", CultureInfo.InvariantCulture);

    private static void AddField(TableLayoutPanel panel, int row, string label, decimal value, TextBox field)
    {
        panel.Controls.Add(FieldLabel(label), 0, row);
        field.Text = Format(value);
        field.Dock = DockStyle.Fill;
        field.AccessibleName = label;
        panel.Controls.Add(field, 1, row);
    }

    private static Label FieldLabel(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Anchor = AnchorStyles.Left,
        Margin = new Padding(3, 6, 3, 6)
    };

    private static void Span(TableLayoutPanel panel, Control control, int row)
    {
        panel.Controls.Add(control, 0, row);
        panel.SetColumnSpan(control, 2);
    }
}
