using System.Diagnostics;
using System.Text;
using MonitorAltTab.Core;

namespace MonitorAltTab.App;

/// <summary>Reads the real top-level windows from Windows into WindowRecords.</summary>
internal static class WindowSource
{
    public static List<WindowRecord> ReadAll()
    {
        var list = new List<WindowRecord>();
        var z = 0;
        Native.EnumWindows((h, _) =>
        {
            // Cheap tests first: most top-level windows are invisible helpers.
            if (Native.IsWindowVisible(h)) list.Add(Read(h, z));
            z++;
            return true;
        }, IntPtr.Zero);
        return list;
    }

    private static WindowRecord Read(IntPtr h, int z)
    {
        var len = Native.GetWindowTextLength(h);
        var sb = new StringBuilder(len + 1);
        if (len > 0) Native.GetWindowText(h, sb, sb.Capacity);
        var ex = Native.GetWindowLongPtr(h, Native.GWL_EXSTYLE).ToInt64();
        Native.DwmGetWindowAttribute(h, Native.DWMWA_CLOAKED, out int cloaked, sizeof(int));
        Native.GetWindowThreadProcessId(h, out var pid);
        var minimized = Native.IsIconic(h);
        return new WindowRecord
        {
            Handle = h.ToInt64(),
            Title = sb.ToString(),
            ProcessId = (int)pid,
            Visible = true,
            Cloaked = cloaked != 0,
            Minimized = minimized,
            ToolWindow = (ex & Native.WS_EX_TOOLWINDOW) != 0,
            AppWindow = (ex & Native.WS_EX_APPWINDOW) != 0,
            NoActivate = (ex & Native.WS_EX_NOACTIVATE) != 0,
            Owner = Native.GetWindow(h, Native.GW_OWNER).ToInt64(),
            ZOrder = z,
            Bounds = minimized ? RestoreBounds(h) : Bounds(h),
        };
    }

    /// <summary>The visible frame (without the invisible resize border Windows 10 adds), else the window rectangle.</summary>
    public static Rect Bounds(IntPtr h)
    {
        if (Native.DwmGetWindowAttribute(h, Native.DWMWA_EXTENDED_FRAME_BOUNDS, out Native.RECT r, System.Runtime.InteropServices.Marshal.SizeOf<Native.RECT>()) == 0)
            return new Rect(r.Left, r.Top, r.Right, r.Bottom);
        Native.GetWindowRect(h, out r);
        return new Rect(r.Left, r.Top, r.Right, r.Bottom);
    }

    /// <summary>Where a minimized window comes back to. GetWindowPlacement gives that in
    /// "workspace" coordinates, which are shifted by the primary taskbar when it sits on the top or left.</summary>
    private static Rect RestoreBounds(IntPtr h)
    {
        var wp = new Native.WINDOWPLACEMENT { length = System.Runtime.InteropServices.Marshal.SizeOf<Native.WINDOWPLACEMENT>() };
        if (!Native.GetWindowPlacement(h, ref wp)) return default;
        var p = wp.rcNormalPosition;
        var primary = Screen.PrimaryScreen;
        var dx = primary == null ? 0 : primary.WorkingArea.Left - primary.Bounds.Left;
        var dy = primary == null ? 0 : primary.WorkingArea.Top - primary.Bounds.Top;
        return new Rect(p.Left, p.Top, p.Right, p.Bottom).Offset(dx, dy);
    }

    public static List<MonitorInfo> Monitors() =>
        Screen.AllScreens.Select((s, i) => new MonitorInfo(i,
            new Rect(s.Bounds.Left, s.Bounds.Top, s.Bounds.Right, s.Bounds.Bottom),
            new Rect(s.WorkingArea.Left, s.WorkingArea.Top, s.WorkingArea.Right, s.WorkingArea.Bottom),
            s.Primary)).ToList();

    public static string ProcessName(int pid)
    {
        try { using var p = Process.GetProcessById(pid); return p.ProcessName; }
        catch (Exception) { return ""; }
    }

    /// <summary>The window's own icon. SendMessageTimeout so a hung app cannot freeze the switcher.</summary>
    public static Icon? IconOf(IntPtr h, int pid)
    {
        IntPtr hi = IntPtr.Zero;
        foreach (var kind in new[] { Native.ICON_BIG, Native.ICON_SMALL2, Native.ICON_SMALL })
        {
            if (Native.SendMessageTimeout(h, Native.WM_GETICON, (IntPtr)kind, IntPtr.Zero, Native.SMTO_ABORTIFHUNG, 50, out hi) != IntPtr.Zero && hi != IntPtr.Zero) break;
            hi = IntPtr.Zero;
        }
        if (hi == IntPtr.Zero) hi = Native.GetClassLongPtr(h, Native.GCLP_HICON);
        if (hi == IntPtr.Zero) hi = Native.GetClassLongPtr(h, Native.GCLP_HICONSM);
        try
        {
            if (hi != IntPtr.Zero) return (Icon)Icon.FromHandle(hi).Clone();
            using var p = Process.GetProcessById(pid);
            var path = p.MainModule?.FileName;
            return path == null ? null : Icon.ExtractAssociatedIcon(path);
        }
        catch (Exception) { return null; } // elevated or protected processes: no icon
    }

    /// <summary>Brings a window to the front. The switcher has the focus at that moment, so
    /// Windows allows SetForegroundWindow; the other steps cover the cases where it still refuses.</summary>
    public static void Activate(IntPtr h)
    {
        if (!Native.IsWindow(h)) return;
        if (Native.IsIconic(h)) Native.ShowWindow(h, Native.SW_RESTORE);
        Native.GetWindowThreadProcessId(h, out var pid);
        Native.AllowSetForegroundWindow((int)pid);
        if (Native.SetForegroundWindow(h) && Native.GetForegroundWindow() == h) return;

        var fg = Native.GetForegroundWindow();
        var fgThread = Native.GetWindowThreadProcessId(fg, out _);
        var me = Native.GetCurrentThreadId();
        var attached = fgThread != me && Native.AttachThreadInput(me, fgThread, true);
        try
        {
            Native.BringWindowToTop(h);
            Native.SetForegroundWindow(h);
        }
        finally
        {
            if (attached) Native.AttachThreadInput(me, fgThread, false);
        }
        if (Native.GetForegroundWindow() != h) Native.SwitchToThisWindow(h, true);
    }
}
