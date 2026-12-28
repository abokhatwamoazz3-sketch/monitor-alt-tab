using MonitorAltTab.Core;

namespace MonitorAltTab.App;

internal sealed class SettingsForm : Form
{
    private readonly TextBox _hotkey = new() { Width = 220 };
    private readonly Label _hotkeyError = new() { AutoSize = true, ForeColor = Color.Firebrick };
    private readonly RadioButton _mouse = new() { Text = "the monitor the mouse pointer is on", AutoSize = true };
    private readonly RadioButton _active = new() { Text = "the monitor of the window I was using", AutoSize = true };
    private readonly CheckBox _minimized = new() { Text = "Include minimized windows (listed on the monitor they come back to)", AutoSize = true };
    private readonly CheckBox _altTab = new() { Text = "Take over Alt+Tab (off by default)", AutoSize = true };
    public AppSettings Result { get; private set; }

    public SettingsForm(AppSettings s)
    {
        Result = s;
        Text = "monitor-alt-tab settings";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(12);

        var flow = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        flow.Controls.Add(new Label { Text = "Hotkey that opens the switcher (examples: Alt+`, Ctrl+Alt+Tab, Win+F12):", AutoSize = true });
        flow.Controls.Add(_hotkey);
        flow.Controls.Add(_hotkeyError);
        flow.Controls.Add(new Label { Text = "Hold the modifier keys and press the key again to move down; add Shift to move up; let go to switch.", AutoSize = true, MaximumSize = new Size(520, 0) });
        flow.Controls.Add(new Label { Text = "Show the windows on:", AutoSize = true, Margin = new Padding(3, 12, 3, 3) });
        flow.Controls.Add(_mouse);
        flow.Controls.Add(_active);
        flow.Controls.Add(_minimized);
        _altTab.Margin = new Padding(3, 12, 3, 3);
        flow.Controls.Add(_altTab);
        flow.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(520, 0),
            ForeColor = Color.DimGray,
            Text = "Alt+Tab will then show only the current monitor's windows, and Windows' own Alt+Tab will not appear. " +
                   "It does not work while a program running as administrator has the focus (Windows keeps those keys from normal programs), " +
                   "and Win+Tab and Ctrl+Alt+Tab still open Windows' own view. Turn this off here or quit the app to get the normal Alt+Tab back.",
        });

        var ok = new Button { Text = "Save", DialogResult = DialogResult.None };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Bottom };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);
        flow.Controls.Add(buttons);
        Controls.Add(flow);
        AcceptButton = ok;
        CancelButton = cancel;

        _hotkey.Text = s.Hotkey;
        _mouse.Checked = s.Monitor == MonitorChoice.Mouse;
        _active.Checked = s.Monitor == MonitorChoice.ActiveWindow;
        _minimized.Checked = s.IncludeMinimized;
        _altTab.Checked = s.TakeOverAltTab;
        ok.Click += (_, _) => Save();
    }

    private void Save()
    {
        if (!Hotkeys.TryParse(_hotkey.Text, out var hk, out var err))
        {
            _hotkeyError.Text = err;
            return;
        }
        Result = new AppSettings
        {
            Hotkey = hk.ToString(),
            Monitor = _active.Checked ? MonitorChoice.ActiveWindow : MonitorChoice.Mouse,
            IncludeMinimized = _minimized.Checked,
            TakeOverAltTab = _altTab.Checked,
        };
        DialogResult = DialogResult.OK;
        Close();
    }
}
