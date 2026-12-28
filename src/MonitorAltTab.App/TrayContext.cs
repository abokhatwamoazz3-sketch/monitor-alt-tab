using MonitorAltTab.Core;

namespace MonitorAltTab.App;

/// <summary>The tray icon and its menu. Owns the hotkeys, the optional Alt+Tab hook and the switcher.</summary>
internal sealed class TrayContext : ApplicationContext
{
    private readonly string _settingsPath = SettingsFile.DefaultPath();
    private readonly string _exe = Environment.ProcessPath ?? Application.ExecutablePath;
    private AppSettings _settings;
    private readonly HotkeyWindow _hotkeys = new();
    private readonly AltTabHook _hook;
    private readonly SwitcherForm _switcher = new();
    private readonly NotifyIcon _tray = new();
    private readonly Icon _icon = TrayIcon.Make();
    private readonly ToolStripMenuItem _startup = new("Start with Windows");
    private Hotkey _active = Hotkeys.Default;
    private Mods _openedWith;

    public TrayContext()
    {
        _settings = SettingsFile.Load(_settingsPath);
        _hook = new AltTabHook(() => _switcher.IsOpen);
        _hotkeys.Pressed += back => OnPressed(back, fromAltTab: false);
        _hook.Pressed += back => OnPressed(back, fromAltTab: true);
        _ = _switcher.Handle; // create it on this thread

        var menu = new ContextMenuStrip();
        menu.Items.Add("Open the switcher", null, (_, _) => OnPressed(false, fromAltTab: false, fromMenu: true));
        menu.Items.Add("Settings...", null, (_, _) => ShowSettings());
        menu.Items.Add(_startup);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());
        _startup.Click += (_, _) =>
        {
            try { StartupRegistry.Set(_exe, !StartupRegistry.IsEnabled(_exe)); }
            catch (Exception e) { MessageBox.Show("Could not change the startup setting: " + e.Message, "monitor-alt-tab"); }
        };
        menu.Opening += (_, _) => _startup.Checked = StartupRegistry.IsEnabled(_exe);
        _tray.ContextMenuStrip = menu;
        _tray.Icon = _icon;
        _tray.DoubleClick += (_, _) => ShowSettings();
        _tray.Visible = true;

        var problem = Apply();
        _tray.Text = "monitor-alt-tab: " + _active;
        _tray.ShowBalloonTip(4000, "monitor-alt-tab is running",
            problem ?? $"Press {_active} to switch between the windows on this monitor." + (_settings.TakeOverAltTab ? " Alt+Tab does the same." : ""),
            problem == null ? ToolTipIcon.Info : ToolTipIcon.Warning);
    }

    /// <summary>Registers the hotkey and the hook from the settings. Returns a problem to show, or null.</summary>
    private string? Apply()
    {
        string? problem = null;
        if (!Hotkeys.TryParse(_settings.Hotkey, out var hk, out var err))
        {
            problem = $"The saved hotkey is not valid ({err}), so {Hotkeys.Default} is used.";
            hk = Hotkeys.Default;
        }
        if (_hotkeys.Register(hk)) _active = hk;
        else problem = $"{hk} is already used by another app. Pick another hotkey in Settings.";
        _tray.Text = "monitor-alt-tab: " + _active;

        _hook.Stop();
        if (_settings.TakeOverAltTab && !_hook.Start())
            problem = "Windows did not allow the Alt+Tab take-over, so the normal Alt+Tab stays. The hotkey still works.";
        return problem;
    }

    private void OnPressed(bool backwards, bool fromAltTab, bool fromMenu = false)
    {
        if (_switcher.IsOpen) { _switcher.Step(backwards); return; }

        var monitors = WindowSource.Monitors();
        var fg = Native.GetForegroundWindow();
        Rect? fgBounds = fg == IntPtr.Zero ? null : WindowSource.Bounds(fg);
        var pos = Cursor.Position;
        var target = SwitchList.TargetMonitor(_settings.Monitor, pos.X, pos.Y, fgBounds, monitors);
        if (target < 0) return;
        var list = SwitchList.Build(WindowSource.ReadAll(), monitors, target, _settings.IncludeMinimized, Environment.ProcessId);
        var firstIsActive = list.Count > 0 && list[0].Handle == fg.ToInt64();
        _openedWith = fromMenu ? Mods.None : fromAltTab ? Mods.Alt : _active.Mods;
        _switcher.Open(list, monitors[target], monitors.Count, firstIsActive, _openedWith, backwards);
    }

    private void ShowSettings()
    {
        using var f = new SettingsForm(_settings);
        if (f.ShowDialog() != DialogResult.OK) return;
        _settings = f.Result;
        try { SettingsFile.Save(_settingsPath, _settings); }
        catch (Exception e) { MessageBox.Show("Could not save the settings: " + e.Message, "monitor-alt-tab"); }
        var problem = Apply();
        if (problem != null) MessageBox.Show(problem, "monitor-alt-tab", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    protected override void ExitThreadCore()
    {
        _hook.Dispose();
        _hotkeys.Dispose();
        _switcher.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        _icon.Dispose();
        base.ExitThreadCore();
    }
}
