using MonitorAltTab.Core;

namespace MonitorAltTab.App;

/// <summary>The switcher: a borderless list of the windows on one monitor, centred on that monitor.</summary>
internal sealed class SwitcherForm : Form
{
    private sealed record Entry(WindowRecord Window, Icon? Icon, string Process);

    private readonly ListBox _list = new();
    private readonly Label _header = new();
    private readonly System.Windows.Forms.Timer _releaseTimer = new() { Interval = 25 };
    private List<Entry> _entries = new();
    private Selection _sel = new(0);
    private Mods _holdMods;
    private bool _picking;

    public bool IsOpen => Visible;

    public SwitcherForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.FromArgb(32, 32, 36);
        Padding = new Padding(8);
        KeyPreview = true;

        _header.Dock = DockStyle.Top;
        _header.ForeColor = Color.FromArgb(170, 170, 180);
        _header.Height = 28;
        _header.TextAlign = ContentAlignment.MiddleLeft;

        _list.Dock = DockStyle.Fill;
        _list.BorderStyle = BorderStyle.None;
        _list.BackColor = BackColor;
        _list.ForeColor = Color.White;
        _list.DrawMode = DrawMode.OwnerDrawFixed;
        _list.IntegralHeight = false;
        _list.DrawItem += DrawEntry;
        _list.MouseMove += (_, e) =>
        {
            var i = _list.IndexFromPoint(e.Location);
            if (i >= 0 && i != _sel.Index) { _sel.Set(i); Sync(); }
        };
        _list.MouseClick += (_, e) =>
        {
            var i = _list.IndexFromPoint(e.Location);
            if (i >= 0) { _sel.Set(i); Pick(); }
        };

        Controls.Add(_list);
        Controls.Add(_header);
        _releaseTimer.Tick += (_, _) => CheckRelease();
        Deactivate += (_, _) => { if (!_picking) Cancel(); };
    }

    /// <summary>Opens for the given windows. holdMods are the hotkey's modifiers: letting go of them picks the highlighted window.</summary>
    public void Open(IReadOnlyList<WindowRecord> windows, MonitorInfo monitor, int monitorCount, bool firstIsActive, Mods holdMods, bool backwards)
    {
        DisposeIcons();
        _entries = windows.Select(w => new Entry(w, WindowSource.IconOf((IntPtr)w.Handle, w.ProcessId), WindowSource.ProcessName(w.ProcessId))).ToList();
        _sel = new Selection(_entries.Count, firstIsActive);
        if (backwards && _entries.Count > 1) { _sel = new Selection(_entries.Count, false); _sel.Previous(); }
        _holdMods = holdMods;

        var scale = DeviceDpi / 96f;
        _list.Font = new Font("Segoe UI", 10.5f);
        _header.Font = new Font("Segoe UI", 9f);
        _list.ItemHeight = (int)(46 * scale);
        _header.Text = monitorCount > 1
            ? $"  Monitor {monitor.Index + 1} of {monitorCount}" + (monitor.Primary ? " (main)" : "") + $": {_entries.Count} window(s)"
            : $"  {_entries.Count} window(s)";

        _list.BeginUpdate();
        _list.Items.Clear();
        if (_entries.Count == 0) _list.Items.Add("No windows on this monitor. Press Esc.");
        else foreach (var e in _entries) _list.Items.Add(e);
        _list.EndUpdate();

        var wa = monitor.WorkArea;
        var width = (int)Math.Min(760 * scale, wa.Width * 0.8);
        var rows = Math.Max(1, Math.Min(_list.Items.Count, (int)(wa.Height * 0.7 / _list.ItemHeight)));
        var height = rows * _list.ItemHeight + _header.Height + Padding.Vertical;
        Bounds = new Rectangle(wa.Left + (wa.Width - width) / 2, wa.Top + (wa.Height - height) / 2, width, height);

        Sync();
        Show();
        Activate();
        _list.Focus();
        if (_holdMods != Mods.None) _releaseTimer.Start();
    }

    public void Step(bool backwards)
    {
        if (backwards) _sel.Previous(); else _sel.Next();
        Sync();
    }

    private void Sync()
    {
        if (_sel.Index >= 0 && _sel.Index < _list.Items.Count) _list.SelectedIndex = _sel.Index;
        _list.Invalidate();
    }

    private Mods HeldNow()
    {
        var m = Mods.None;
        if (Native.IsDown(Native.VK_MENU)) m |= Mods.Alt;
        if (Native.IsDown(Native.VK_CONTROL)) m |= Mods.Ctrl;
        if (Native.IsDown(Native.VK_SHIFT)) m |= Mods.Shift;
        if (Native.IsDown(Native.VK_LWIN) || Native.IsDown(Native.VK_RWIN)) m |= Mods.Win;
        return m;
    }

    private void CheckRelease()
    {
        if (AltTabKeys.AllReleased(HeldNow(), _holdMods)) Pick();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        var key = keyData & Keys.KeyCode;
        var shift = (keyData & Keys.Shift) != 0;
        switch (key)
        {
            case Keys.Escape: Cancel(); return true;
            case Keys.Enter or Keys.Space: Pick(); return true;
            case Keys.Down or Keys.Right: Step(false); return true;
            case Keys.Up or Keys.Left: Step(true); return true;
            case Keys.Tab: Step(shift); return true;
            case Keys.Home: _sel.Set(0); Sync(); return true;
            case Keys.End: _sel.Set(_entries.Count - 1); Sync(); return true;
            case Keys.Menu: return true; // stop Alt from opening a window menu
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void Pick()
    {
        _releaseTimer.Stop();
        if (_picking) return;
        _picking = true;
        try
        {
            var target = _sel.Index >= 0 && _sel.Index < _entries.Count ? _entries[_sel.Index].Window : null;
            Hide();
            if (target != null) WindowSource.Activate((IntPtr)target.Handle);
        }
        finally { _picking = false; }
    }

    private void Cancel()
    {
        _releaseTimer.Stop();
        Hide();
    }

    private void DrawEntry(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        var selected = e.Index == _sel.Index;
        using (var bg = new SolidBrush(selected ? Color.FromArgb(0, 95, 184) : BackColor)) e.Graphics.FillRectangle(bg, e.Bounds);
        var pad = e.Bounds.Height / 6;
        if (_list.Items[e.Index] is not Entry en)
        {
            TextRenderer.DrawText(e.Graphics, _list.Items[e.Index]?.ToString(), _list.Font, Rectangle.Inflate(e.Bounds, -pad, 0), Color.Gainsboro, TextFormatFlags.VerticalCenter);
            return;
        }
        var iconSize = e.Bounds.Height - 2 * pad;
        var iconRect = new Rectangle(e.Bounds.Left + pad, e.Bounds.Top + pad, iconSize, iconSize);
        if (en.Icon != null) e.Graphics.DrawIcon(en.Icon, iconRect);
        var textLeft = iconRect.Right + pad * 2;
        var textRect = new Rectangle(textLeft, e.Bounds.Top, e.Bounds.Right - textLeft - pad, e.Bounds.Height);
        var title = en.Window.Title + (en.Window.Minimized ? "  (minimized)" : "");
        TextRenderer.DrawText(e.Graphics, title, _list.Font, new Rectangle(textRect.Left, textRect.Top, textRect.Width, textRect.Height * 3 / 5), Color.White,
            TextFormatFlags.Bottom | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        TextRenderer.DrawText(e.Graphics, en.Process, _header.Font, new Rectangle(textRect.Left, textRect.Top + textRect.Height * 3 / 5, textRect.Width, textRect.Height * 2 / 5), Color.FromArgb(190, 190, 200),
            TextFormatFlags.Top | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
    }

    private void DisposeIcons()
    {
        foreach (var e in _entries) e.Icon?.Dispose();
        _entries.Clear();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { DisposeIcons(); _releaseTimer.Dispose(); }
        base.Dispose(disposing);
    }
}
