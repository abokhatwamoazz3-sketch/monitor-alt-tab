namespace MonitorAltTab.Core;

/// <summary>A screen rectangle in pixels. Right and Bottom are exclusive, like Win32 RECT.</summary>
public readonly record struct Rect(int Left, int Top, int Right, int Bottom)
{
    public int Width => Math.Max(0, Right - Left);
    public int Height => Math.Max(0, Bottom - Top);
    public bool IsEmpty => Width == 0 || Height == 0;
    public long Area => (long)Width * Height;

    public Rect Intersect(Rect o) =>
        new(Math.Max(Left, o.Left), Math.Max(Top, o.Top), Math.Min(Right, o.Right), Math.Min(Bottom, o.Bottom));

    public long OverlapArea(Rect o)
    {
        var i = Intersect(o);
        return i.Right <= i.Left || i.Bottom <= i.Top ? 0 : i.Area;
    }

    public bool Contains(int x, int y) => x >= Left && x < Right && y >= Top && y < Bottom;

    public Rect Offset(int dx, int dy) => new(Left + dx, Top + dy, Right + dx, Bottom + dy);

    /// <summary>Squared distance from a point to the nearest point of this rectangle (0 inside).</summary>
    public long DistanceSquaredTo(int x, int y)
    {
        long dx = x < Left ? Left - x : x >= Right ? x - (Right - 1) : 0;
        long dy = y < Top ? Top - y : y >= Bottom ? y - (Bottom - 1) : 0;
        return dx * dx + dy * dy;
    }
}

/// <summary>One monitor: its full bounds and the part not covered by the taskbar.</summary>
public sealed record MonitorInfo(int Index, Rect Bounds, Rect WorkArea, bool Primary);

public static class Monitors
{
    /// <summary>
    /// The monitor a window belongs to: the one it overlaps most. A window that overlaps none
    /// (for example parked off-screen) goes to the monitor nearest its centre, the same rule
    /// Windows uses for MONITOR_DEFAULTTONEAREST. Returns -1 when there are no monitors.
    /// </summary>
    public static int ForRect(Rect r, IReadOnlyList<MonitorInfo> monitors)
    {
        if (monitors.Count == 0) return -1;
        var best = -1;
        long bestArea = 0;
        foreach (var m in monitors)
        {
            var a = m.Bounds.OverlapArea(r);
            if (a > bestArea) { bestArea = a; best = m.Index; }
        }
        if (best >= 0) return best;
        var cx = r.Left + r.Width / 2;
        var cy = r.Top + r.Height / 2;
        return ForPoint(cx, cy, monitors);
    }

    /// <summary>The monitor under a point, or the nearest one when the point is between screens.</summary>
    public static int ForPoint(int x, int y, IReadOnlyList<MonitorInfo> monitors)
    {
        if (monitors.Count == 0) return -1;
        var best = monitors[0];
        var bestD = long.MaxValue;
        foreach (var m in monitors)
        {
            var d = m.Bounds.DistanceSquaredTo(x, y);
            if (d < bestD) { bestD = d; best = m; }
        }
        return best.Index;
    }
}
