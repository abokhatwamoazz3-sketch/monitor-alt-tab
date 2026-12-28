using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace MonitorAltTab.App;

/// <summary>Draws the tray icon at run time (two small screens, the right one highlighted), so the repo has no image files.</summary>
internal static class TrayIcon
{
    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr handle);

    public static Icon Make()
    {
        var s = SystemInformation.SmallIconSize.Width;
        using var bmp = new Bitmap(s, s);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var w = (s - 3) / 2f;
            var h = s * 0.55f;
            var top = (s - h) / 2;
            using var dim = new SolidBrush(Color.FromArgb(120, 130, 140));
            using var lit = new SolidBrush(Color.FromArgb(0, 120, 215));
            g.FillRectangle(dim, 1, top, w, h);
            g.FillRectangle(lit, 2 + w, top, w, h);
            using var pen = new Pen(Color.White, Math.Max(1, s / 12f));
            g.DrawLine(pen, 2 + w + w * 0.25f, top + h * 0.35f, 2 + w + w * 0.75f, top + h * 0.35f);
            g.DrawLine(pen, 2 + w + w * 0.25f, top + h * 0.65f, 2 + w + w * 0.75f, top + h * 0.65f);
        }
        var handle = bmp.GetHicon();
        try { return (Icon)Icon.FromHandle(handle).Clone(); }
        finally { DestroyIcon(handle); }
    }
}
