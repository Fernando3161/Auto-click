using System.Globalization;
using AutoClick.Core;

namespace AutoClick.Windows;

internal sealed class MainForm : Form
{
    public MainForm()
    {
        Text = "AutoClicker";
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(380, 295);
        MinimumSize = new Size(360, 330);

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
        layout.Controls.Add(new Label
        {
            Text = "Stopped",
            AutoSize = true,
            Anchor = AnchorStyles.Right,
            Margin = new Padding(3, 4, 3, 10)
        }, 1, 0);

        AddField(layout, 1, "Base interval (s)", defaults.BaseSeconds);
        AddField(layout, 2, "Random delay (s)", defaults.RandomSeconds);
        AddRow(layout, 3, "Interval range", $"{defaults.BaseSeconds.ToString(CultureInfo.InvariantCulture)} s");
        AddRow(layout, 4, "Locked target", "—");
        Span(layout, new CheckBox
        {
            Text = "Start with Windows",
            Checked = false,
            Enabled = false,
            AutoSize = true,
            Margin = new Padding(3, 6, 3, 6)
        }, 5);
        AddRow(layout, 6, "Global shortcut (planned)", "Ctrl + -");
        Span(layout, new Button
        {
            Text = "Stop",
            Enabled = false,
            AutoSize = true,
            Dock = DockStyle.Fill,
            Margin = new Padding(3, 8, 3, 8)
        }, 7);
        Span(layout, new Label
        {
            Text = "Phase 01 preview — clicking is not enabled.",
            AutoSize = true,
            Margin = new Padding(3, 4, 3, 4)
        }, 8);
        Controls.Add(layout);
    }

    private static void AddField(TableLayoutPanel panel, int row, string label, decimal value)
    {
        panel.Controls.Add(FieldLabel(label), 0, row);
        panel.Controls.Add(new TextBox
        {
            Text = value.ToString(CultureInfo.InvariantCulture),
            ReadOnly = true,
            Dock = DockStyle.Fill,
            AccessibleName = label
        }, 1, row);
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
