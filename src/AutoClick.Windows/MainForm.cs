using System.Globalization;
using System.Security;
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
    private bool exitRequested;
    private StartupState startupState;
    private ClickSettings? lastSaved;
    private bool settingsDirty;
    private string? settingsNotice;
    private string? startupNotice;
    private int sessionLocked;
    private readonly SettingsStore settingsStore = SettingsStore.ForCurrentUser();
    private readonly StartupRegistration startup = new(new RegistryStartupStore(), Environment.ProcessPath ?? Application.ExecutablePath);
    private readonly CheckBox startupCheck = new()
    {
        Text = "Start with Windows", AutoSize = true, Margin = new Padding(3, 6, 3, 6)
    };
    private readonly LinkLabel startupAction = new() { AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly NotifyIcon tray = new() { Icon = SystemIcons.Application, Text = "AutoClicker — Stopped" };
    private readonly ContextMenuStrip trayMenu = new();
    private readonly ToolStripMenuItem trayStop = new("Stop") { Enabled = false };
    private readonly System.Windows.Forms.Timer settingsTimer = new() { Interval = 400 };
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

        var loaded = settingsStore.Load();
        var defaults = loaded.Settings;
        lastSaved = loaded.HasSavedSettings ? defaults : null;
        settingsNotice = loaded.Warning;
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
        layout.Controls.Add(startupCheck, 0, 5);
        layout.Controls.Add(startupAction, 1, 5);
        layout.Controls.Add(FieldLabel("Global shortcut"), 0, 6);
        layout.Controls.Add(hotkeyStatus, 1, 6);
        Span(layout, stop, 7);
        Span(layout, notice, 8);
        Controls.Add(layout);

        baseField.TextChanged += (_, _) => SettingsEdited();
        randomField.TextChanged += (_, _) => SettingsEdited();
        settingsTimer.Tick += (_, _) => SavePendingSettings();
        startupCheck.Click += (_, _) => ChangeStartup(startupCheck.Checked);
        startupAction.LinkClicked += (_, _) => ResolveStartup();
        Activated += (_, _) => { RefreshStartupState(); RefreshView(); };
        var open = new ToolStripMenuItem("Open");
        var exit = new ToolStripMenuItem("Exit");
        open.Click += (_, _) => OpenFromTray();
        trayStop.Click += async (_, _) => await StopAndRefreshAsync();
        exit.Click += (_, _) => { exitRequested = true; Close(); };
        trayMenu.Items.AddRange([open, trayStop, new ToolStripSeparator(), exit]);
        tray.ContextMenuStrip = trayMenu;
        tray.DoubleClick += (_, _) => OpenFromTray();
        stop.Click += async (_, _) => await StopAndRefreshAsync();
        refreshTimer.Tick += (_, _) => RefreshView();
        RefreshStartupState();
        RefreshView();
    }

    // Explicit initialization also works for an initially hidden tray launch.
    public void InitializeRuntime()
    {
        if (initialized)
            return;
        _ = Handle;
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
        tray.Visible = true;
        refreshTimer.Start();
        RefreshView();
    }

    // Establish the minimum after WinForms has selected the monitor and scaled the form.
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ApplyMinimumSize();
        ClientSize = ScaleForCurrentDpi(InitialClientSize);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (initialized && !closing && WindowState == FormWindowState.Minimized)
            HideToTray();
    }

    private void HideToTray()
    {
        SavePendingSettings();
        Hide();
    }

    private void OpenFromTray()
    {
        if (closing)
            return;
        RefreshStartupState();
        WindowState = FormWindowState.Normal;
        Show();
        Activate();
        RefreshView();
    }

    private void SettingsEdited()
    {
        settingsDirty = true;
        settingsTimer.Stop();
        settingsTimer.Start();
        RefreshView();
    }

    private void SavePendingSettings()
    {
        settingsTimer.Stop();
        if (!settingsDirty || !ClickSettings.TryParse(baseField.Text, randomField.Text, out var settings, out _))
            return;
        if (settings == lastSaved)
        {
            settingsDirty = false;
            return;
        }
        try
        {
            settingsStore.Save(settings);
            lastSaved = settings;
            settingsDirty = false;
            settingsNotice = null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            settingsNotice = "Could not save settings. Check local folder access.";
        }
        if (!closing)
            RefreshView();
    }

    private void RefreshStartupState()
    {
        if (closing)
            return;
        try
        {
            startupState = startup.ReadState();
            startupCheck.Enabled = true;
            startupCheck.CheckState = startupState switch
            {
                StartupState.Current => CheckState.Checked,
                StartupState.Disabled => CheckState.Unchecked,
                _ => CheckState.Indeterminate
            };
            startupAction.Visible = startupCheck.CheckState == CheckState.Indeterminate;
            startupAction.Text = startupState == StartupState.Stale ? "Use this copy" : "Open Startup apps";
            startupNotice = startupState switch
            {
                StartupState.Stale => "Startup points to a different copy of AutoClicker.",
                StartupState.Blocked => "Windows has disabled AutoClicker. Enable it in Startup apps.",
                StartupState.Unknown => "Check AutoClicker in Windows Startup apps.",
                _ => null
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or ArgumentException)
        {
            startupCheck.Enabled = false;
            startupCheck.CheckState = CheckState.Indeterminate;
            startupAction.Visible = false;
            startupNotice = "Could not read startup registration.";
        }
    }

    private void ResolveStartup()
    {
        if (startupState == StartupState.Stale)
        {
            ChangeStartup(true);
            return;
        }
        try
        {
            using var settings = System.Diagnostics.Process.Start(
                new System.Diagnostics.ProcessStartInfo("ms-settings:startupapps") { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            startupNotice = "Open Windows Settings > Apps > Startup to enable AutoClicker.";
            RefreshView();
        }
    }

    private void ChangeStartup(bool enabled)
    {
        if (closing)
            return;
        try
        {
            startup.SetEnabled(enabled);
            RefreshStartupState();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or ArgumentException)
        {
            RefreshStartupState();
            startupNotice = "Could not change startup registration. Check permissions or path.";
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
        InvalidateRun("Display changed. Press Ctrl+. to capture a new target.");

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
        trayStop.Enabled = active;
        tray.Text = snapshot.WaitingForTarget ? "AutoClicker — Running, waiting for target" : $"AutoClicker — {snapshot.State}";
        status.Text = snapshot.State.ToString();
        hotkeyStatus.Text = hotkeys.MainRegistered ? hotkeys.Status : "Unavailable";
        lockedTarget.Text = snapshot.Target is { } point ? $"({point.X}, {point.Y})" : "—";
        range.Text = valid
            ? settings.RandomSeconds == 0
                ? $"{Format(settings.BaseSeconds)} s"
                : $"{Format(settings.BaseSeconds)}–{Format(settings.MaximumSeconds)} s"
            : "Invalid";
        notice.Text = !hotkeys.MainRegistered ? systemNotice ?? hotkeys.Status
            : snapshot.WaitingForTarget ? "Waiting for a free mouse button and target. Ctrl+. stops."
            : !valid ? error : snapshot.Error ?? systemNotice ?? startupNotice ?? settingsNotice ?? $"Clicks: {snapshot.ClickCount}  |  Ctrl+. toggles";
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (e.Cancel)
            return;
        if (e.CloseReason == CloseReason.UserClosing && !exitRequested)
        {
            e.Cancel = true;
            HideToTray();
            return;
        }
        closing = true;
        SavePendingSettings();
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
        settingsTimer.Stop();
        settingsTimer.Dispose();
        tray.Visible = false;
        tray.Dispose();
        trayMenu.Dispose();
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
