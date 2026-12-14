using System.Globalization;
using AutoClick.Core;

namespace AutoClick.Windows;

internal sealed class MainForm : Form
{
    private static readonly Size InitialClientSize = new(500, 300);
    private static readonly Size MinimumClientSize = new(460, 300);

    private readonly ClickController controller = new(
        new SyntheticCursor(), new NoOpClickSink(), new IntervalPolicy(new SystemRandomSource()), new SystemClickDelay());
    private readonly System.Windows.Forms.Timer refreshTimer = new() { Interval = 100 };
    private readonly TextBox baseField = new();
    private readonly TextBox randomField = new();
    private readonly Label status = FieldLabel("Stopped");
    private readonly Label range = FieldLabel("10 s");
    private readonly Label lockedTarget = FieldLabel("—");
    private readonly Label notice = new() { AutoSize = true, Margin = new Padding(3, 4, 3, 4) };
    private readonly Button simulate = new() { Text = "Simulate", AutoSize = true, Dock = DockStyle.Fill };
    private readonly Button stop = new() { Text = "Stop", AutoSize = true, Dock = DockStyle.Fill };

    public MainForm()
    {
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
        layout.Controls.Add(FieldLabel("Synthetic target"), 0, 4);
        layout.Controls.Add(lockedTarget, 1, 4);
        Span(layout, new CheckBox
        {
            Text = "Start with Windows",
            Checked = false,
            Enabled = false,
            AutoSize = true,
            Margin = new Padding(3, 6, 3, 6)
        }, 5);
        AddRow(layout, 6, "Global shortcut (planned)", "Ctrl + -");
        layout.Controls.Add(simulate, 0, 7);
        layout.Controls.Add(stop, 1, 7);
        Span(layout, notice, 8);
        Controls.Add(layout);

        baseField.TextChanged += (_, _) => RefreshView();
        randomField.TextChanged += (_, _) => RefreshView();
        simulate.Click += (_, _) =>
        {
            if (ClickSettings.TryParse(baseField.Text, randomField.Text, out var settings, out _))
                controller.Start(settings);
            RefreshView();
        };
        stop.Click += async (_, _) =>
        {
            var pending = controller.StopAsync();
            RefreshView();
            await pending;
            if (!IsDisposed)
                RefreshView();
        };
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
        simulate.Enabled = !active && valid;
        stop.Enabled = active;
        status.Text = snapshot.State == ClickState.Running ? "Simulating" : snapshot.State.ToString();
        lockedTarget.Text = snapshot.Target is { } point ? $"({point.X}, {point.Y})" : "—";
        range.Text = valid
            ? settings.RandomSeconds == 0
                ? $"{Format(settings.BaseSeconds)} s"
                : $"{Format(settings.BaseSeconds)}–{Format(settings.MaximumSeconds)} s"
            : "Invalid";
        notice.Text = !valid ? error : snapshot.Error ?? $"Simulation only (no mouse input). Clicks: {snapshot.ClickCount}";
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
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

    // Deliberately synthetic; Phase 03 supplies Windows adapters.
    private sealed class SyntheticCursor : ICursorProvider
    {
        public ScreenPoint Capture() => new(-100, 200);
    }

    private sealed class NoOpClickSink : IClickSink
    {
        public void Click(ScreenPoint target) { }
    }

    private static void AddRow(TableLayoutPanel panel, int row, string name, string value)
    {
        panel.Controls.Add(FieldLabel(name), 0, row);
        panel.Controls.Add(FieldLabel(value), 1, row);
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
