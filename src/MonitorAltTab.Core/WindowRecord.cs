namespace MonitorAltTab.Core;

/// <summary>
/// What the app reads about one top-level window. The Windows layer fills it in; the rules
/// below decide whether it belongs in the switcher, so they can be tested without Windows.
/// </summary>
public sealed record WindowRecord
{
    public long Handle { get; init; }
    public string Title { get; init; } = "";
    public string ProcessName { get; init; } = "";
    public int ProcessId { get; init; }
    /// <summary>Position on the screen. For a minimized window, where it will come back to.</summary>
    public Rect Bounds { get; init; }
    public bool Visible { get; init; } = true;
    /// <summary>DWM hides it (DWMWA_CLOAKED): other virtual desktops, suspended Store apps.</summary>
    public bool Cloaked { get; init; }
    public bool Minimized { get; init; }
    /// <summary>WS_EX_TOOLWINDOW: floating palettes, never in Alt+Tab.</summary>
    public bool ToolWindow { get; init; }
    /// <summary>WS_EX_APPWINDOW: always in Alt+Tab, even when owned.</summary>
    public bool AppWindow { get; init; }
    /// <summary>WS_EX_NOACTIVATE: cannot take the focus, so switching to it is pointless.</summary>
    public bool NoActivate { get; init; }
    /// <summary>Handle of the owner window, 0 when none. Owned windows (dialogs) are reached through their owner.</summary>
    public long Owner { get; init; }
    /// <summary>Position in the z-order, 0 = top. EnumWindows returns windows in this order.</summary>
    public int ZOrder { get; init; }
}

public static class WindowRules
{
    /// <summary>
    /// The same kind of test Windows' own Alt+Tab makes: shown, has a title, not hidden by DWM,
    /// not a tool window, can take the focus, and not owned by another window unless it asks
    /// to be listed with WS_EX_APPWINDOW.
    /// </summary>
    public static bool IsSwitchable(WindowRecord w, int ownProcessId = -1)
    {
        if (!w.Visible || w.Cloaked) return false;
        if (string.IsNullOrWhiteSpace(w.Title)) return false;
        if (w.ProcessId == ownProcessId) return false;
        if (w.AppWindow) return true;
        if (w.ToolWindow || w.NoActivate) return false;
        if (w.Owner != 0) return false;
        return true;
    }
}

public enum MonitorChoice
{
    /// <summary>The monitor the mouse pointer is on.</summary>
    Mouse,
    /// <summary>The monitor of the window that had the focus.</summary>
    ActiveWindow,
}

public static class SwitchList
{
    /// <summary>
    /// The windows to show: switchable ones on the given monitor, top of the z-order first,
    /// so the second entry is the window used just before the current one.
    /// </summary>
    public static IReadOnlyList<WindowRecord> Build(
        IEnumerable<WindowRecord> windows,
        IReadOnlyList<MonitorInfo> monitors,
        int monitorIndex,
        bool includeMinimized,
        int ownProcessId = -1)
    {
        return windows
            .Where(w => WindowRules.IsSwitchable(w, ownProcessId))
            .Where(w => includeMinimized || !w.Minimized)
            .Where(w => Monitors.ForRect(w.Bounds, monitors) == monitorIndex)
            .OrderBy(w => w.ZOrder)
            .ToList();
    }

    /// <summary>Which monitor to show the switcher for.</summary>
    public static int TargetMonitor(
        MonitorChoice choice, int mouseX, int mouseY, Rect? activeWindowBounds, IReadOnlyList<MonitorInfo> monitors)
    {
        if (choice == MonitorChoice.ActiveWindow && activeWindowBounds is { } r && !r.IsEmpty)
            return Monitors.ForRect(r, monitors);
        return Monitors.ForPoint(mouseX, mouseY, monitors);
    }
}
