using MonitorAltTab.Core;
using Xunit;

namespace MonitorAltTab.Core.Tests;

public class SwitchListTests
{
    // Two 1920x1080 monitors side by side; the right one is primary.
    private static readonly MonitorInfo Left = new(0, new Rect(-1920, 0, 0, 1080), new Rect(-1920, 0, 0, 1040), false);
    private static readonly MonitorInfo Right = new(1, new Rect(0, 0, 1920, 1080), new Rect(0, 0, 1920, 1040), true);
    private static readonly MonitorInfo[] Two = { Left, Right };

    private static WindowRecord W(long h, int z, Rect r, string title = "Doc") =>
        new() { Handle = h, ZOrder = z, Bounds = r, Title = title, ProcessId = 100 + (int)h };

    [Fact]
    public void Keeps_only_windows_on_the_chosen_monitor_in_z_order()
    {
        var windows = new[]
        {
            W(1, 2, new Rect(100, 100, 900, 700)),        // right
            W(2, 0, new Rect(-1800, 100, -1000, 700)),    // left
            W(3, 1, new Rect(200, 200, 800, 600)),        // right
        };
        var list = SwitchList.Build(windows, Two, 1, includeMinimized: true);
        Assert.Equal(new long[] { 3, 1 }, list.Select(w => w.Handle));
    }

    [Fact]
    public void A_window_across_two_monitors_goes_to_the_one_it_covers_most()
    {
        // 300 px on the left monitor, 700 px on the right.
        var w = W(1, 0, new Rect(-300, 0, 700, 500));
        Assert.Equal(1, Monitors.ForRect(w.Bounds, Two));
        var w2 = W(2, 0, new Rect(-700, 0, 300, 500));
        Assert.Equal(0, Monitors.ForRect(w2.Bounds, Two));
    }

    [Fact]
    public void A_window_off_every_screen_goes_to_the_nearest_monitor()
    {
        Assert.Equal(0, Monitors.ForRect(new Rect(-5000, 100, -4000, 500), Two));
        Assert.Equal(1, Monitors.ForRect(new Rect(3000, 100, 3500, 500), Two));
    }

    [Fact]
    public void Point_between_or_outside_screens_picks_the_nearest()
    {
        Assert.Equal(1, Monitors.ForPoint(500, 500, Two));
        Assert.Equal(0, Monitors.ForPoint(-1, 500, Two));
        Assert.Equal(1, Monitors.ForPoint(500, 2000, Two));
        Assert.Equal(-1, Monitors.ForPoint(0, 0, Array.Empty<MonitorInfo>()));
    }

    [Fact]
    public void Minimized_windows_can_be_left_out()
    {
        var windows = new[] { W(1, 0, new Rect(0, 0, 500, 500)) with { Minimized = true }, W(2, 1, new Rect(0, 0, 500, 500)) };
        Assert.Equal(2, SwitchList.Build(windows, Two, 1, includeMinimized: true).Count);
        Assert.Single(SwitchList.Build(windows, Two, 1, includeMinimized: false));
    }

    [Fact]
    public void Target_monitor_follows_the_mouse_or_the_active_window()
    {
        var active = new Rect(-1500, 100, -500, 600);
        Assert.Equal(1, SwitchList.TargetMonitor(MonitorChoice.Mouse, 100, 100, active, Two));
        Assert.Equal(0, SwitchList.TargetMonitor(MonitorChoice.ActiveWindow, 100, 100, active, Two));
        // No active window (desktop focused): fall back to the mouse.
        Assert.Equal(1, SwitchList.TargetMonitor(MonitorChoice.ActiveWindow, 100, 100, null, Two));
    }

    [Fact]
    public void Overlap_area_is_zero_for_touching_rectangles()
    {
        Assert.Equal(0, new Rect(0, 0, 10, 10).OverlapArea(new Rect(10, 0, 20, 10)));
        Assert.Equal(25, new Rect(0, 0, 10, 10).OverlapArea(new Rect(5, 5, 20, 20)));
    }
}

public class WindowRulesTests
{
    private static WindowRecord Normal => new() { Handle = 1, Title = "Notes", ProcessId = 5, Bounds = new Rect(0, 0, 100, 100) };

    [Fact] public void A_normal_window_is_listed() => Assert.True(WindowRules.IsSwitchable(Normal));
    [Fact] public void Hidden_windows_are_not() => Assert.False(WindowRules.IsSwitchable(Normal with { Visible = false }));
    [Fact] public void Cloaked_windows_on_other_desktops_are_not() => Assert.False(WindowRules.IsSwitchable(Normal with { Cloaked = true }));
    [Fact] public void Untitled_windows_are_not() => Assert.False(WindowRules.IsSwitchable(Normal with { Title = "  " }));
    [Fact] public void Tool_windows_are_not() => Assert.False(WindowRules.IsSwitchable(Normal with { ToolWindow = true }));
    [Fact] public void No_activate_windows_are_not() => Assert.False(WindowRules.IsSwitchable(Normal with { NoActivate = true }));
    [Fact] public void Owned_dialogs_are_not() => Assert.False(WindowRules.IsSwitchable(Normal with { Owner = 42 }));
    [Fact] public void App_window_style_wins_over_owner_and_tool_style() =>
        Assert.True(WindowRules.IsSwitchable(Normal with { Owner = 42, ToolWindow = true, AppWindow = true }));
    [Fact] public void Our_own_windows_are_not() => Assert.False(WindowRules.IsSwitchable(Normal, ownProcessId: 5));
    [Fact] public void Even_app_windows_must_be_visible() =>
        Assert.False(WindowRules.IsSwitchable(Normal with { AppWindow = true, Cloaked = true }));
}

public class SelectionTests
{
    [Fact]
    public void Starts_on_the_previous_window_and_wraps()
    {
        var s = new Selection(3);
        Assert.Equal(1, s.Index);
        s.Next(); Assert.Equal(2, s.Index);
        s.Next(); Assert.Equal(0, s.Index);
        s.Previous(); Assert.Equal(2, s.Index);
    }

    [Fact]
    public void Starts_on_the_first_when_the_active_window_is_elsewhere()
    {
        Assert.Equal(0, new Selection(3, firstIsActive: false).Index);
    }

    [Fact]
    public void One_and_zero_windows()
    {
        var one = new Selection(1);
        Assert.Equal(0, one.Index);
        one.Next(); Assert.Equal(0, one.Index);
        var none = new Selection(0);
        Assert.Equal(-1, none.Index);
        none.Next(); none.Previous(); none.Set(0);
        Assert.Equal(-1, none.Index);
    }
}
