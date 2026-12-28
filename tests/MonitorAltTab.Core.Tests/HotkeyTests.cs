using MonitorAltTab.Core;
using Xunit;

namespace MonitorAltTab.Core.Tests;

public class HotkeyTests
{
    [Theory]
    [InlineData("Alt+`", Mods.Alt, 0xC0)]
    [InlineData("alt + backtick", Mods.Alt, 0xC0)]
    [InlineData("Ctrl+Alt+Tab", Mods.Ctrl | Mods.Alt, 0x09)]
    [InlineData("Win+F12", Mods.Win, 0x7B)]
    [InlineData("Ctrl+Shift+S", Mods.Ctrl | Mods.Shift, 'S')]
    public void Parses(string text, Mods mods, int key)
    {
        Assert.True(Hotkeys.TryParse(text, out var h, out var err), err);
        Assert.Equal(new Hotkey(mods, key), h);
    }

    [Theory]
    [InlineData("", "Type a hotkey")]
    [InlineData("Alt", "Add a key")]
    [InlineData("Q", "Add Alt")]
    [InlineData("Shift+Q", "Shift alone")]
    [InlineData("Alt+Q+W", "one too many")]
    [InlineData("Alt+Banana", "not a key name")]
    [InlineData("Alt+Tab", "Take over Alt+Tab")]
    public void Rejects_with_a_reason(string text, string part)
    {
        Assert.False(Hotkeys.TryParse(text, out _, out var err));
        Assert.Contains(part, err);
    }

    [Fact]
    public void Formats_and_round_trips()
    {
        Assert.Equal("Alt+`", Hotkeys.Default.ToString());
        foreach (var t in new[] { "Alt+`", "Ctrl+Alt+Tab", "Win+F12", "Ctrl+Shift+S", "Alt+Space" })
        {
            Assert.True(Hotkeys.TryParse(t, out var h, out _));
            Assert.Equal(t, h.ToString());
        }
    }

    [Fact]
    public void Backwards_adds_shift_once()
    {
        Assert.Equal(new Hotkey(Mods.Alt | Mods.Shift, 0xC0), Hotkeys.Backwards(Hotkeys.Default));
        Assert.Null(Hotkeys.Backwards(new Hotkey(Mods.Ctrl | Mods.Shift, 'S')));
    }
}

public class AltTabKeysTests
{
    [Fact]
    public void Takes_alt_tab_and_alt_shift_tab_only()
    {
        Assert.Equal(AltTabKeys.Action.Forward, AltTabKeys.Decide(0x09, true, true, false, false, false, false));
        Assert.Equal(AltTabKeys.Action.Backward, AltTabKeys.Decide(0x09, true, true, false, false, true, true));
        Assert.Equal(AltTabKeys.Action.PassOn, AltTabKeys.Decide(0x09, true, false, false, false, false, false)); // plain Tab
        Assert.Equal(AltTabKeys.Action.PassOn, AltTabKeys.Decide(0x09, true, true, true, false, false, false));  // Ctrl+Alt+Tab
        Assert.Equal(AltTabKeys.Action.PassOn, AltTabKeys.Decide(0x09, true, true, false, true, false, false));  // Win+Alt+Tab
        Assert.Equal(AltTabKeys.Action.PassOn, AltTabKeys.Decide(0x41, true, true, false, false, false, true));  // Alt+A
    }

    [Fact]
    public void Swallows_the_tab_release_only_while_open()
    {
        Assert.Equal(AltTabKeys.Action.SwallowOnly, AltTabKeys.Decide(0x09, false, true, false, false, false, true));
        Assert.Equal(AltTabKeys.Action.PassOn, AltTabKeys.Decide(0x09, false, true, false, false, false, false));
    }

    [Fact]
    public void Picks_when_the_hotkey_modifiers_are_let_go_but_not_shift()
    {
        Assert.False(AltTabKeys.AllReleased(Mods.Alt, Mods.Alt));
        Assert.True(AltTabKeys.AllReleased(Mods.Shift, Mods.Alt));
        Assert.True(AltTabKeys.AllReleased(Mods.None, Mods.Ctrl | Mods.Alt));
        Assert.False(AltTabKeys.AllReleased(Mods.Ctrl, Mods.Ctrl | Mods.Alt));
    }
}

public class SettingsTests
{
    [Fact]
    public void Saves_and_loads()
    {
        var dir = Path.Combine(Path.GetTempPath(), "mat-" + Guid.NewGuid());
        var path = Path.Combine(dir, "settings.json");
        try
        {
            Assert.Equal("Alt+`", SettingsFile.Load(path).Hotkey);
            SettingsFile.Save(path, new AppSettings { Hotkey = "Win+F12", Monitor = MonitorChoice.ActiveWindow, TakeOverAltTab = true });
            var back = SettingsFile.Load(path);
            Assert.Equal("Win+F12", back.Hotkey);
            Assert.Equal(MonitorChoice.ActiveWindow, back.Monitor);
            Assert.True(back.TakeOverAltTab);
            Assert.Contains("ActiveWindow", File.ReadAllText(path));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void A_broken_file_is_kept_and_defaults_used()
    {
        var dir = Path.Combine(Path.GetTempPath(), "mat-" + Guid.NewGuid());
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "settings.json");
        try
        {
            File.WriteAllText(path, "{ not json");
            Assert.False(SettingsFile.Load(path).TakeOverAltTab);
            Assert.True(File.Exists(path + ".bad"));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void Startup_command_matches_its_own_exe_only()
    {
        var exe = Path.Combine(Path.GetTempPath(), "monitor-alt-tab.exe");
        Assert.True(StartupCommand.PointsAt(StartupCommand.Build(exe), exe));
        Assert.False(StartupCommand.PointsAt("\"" + Path.Combine(Path.GetTempPath(), "other.exe") + "\"", exe));
        Assert.False(StartupCommand.PointsAt(null, exe));
    }
}
