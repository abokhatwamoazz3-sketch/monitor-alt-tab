namespace MonitorAltTab.Core;

/// <summary>Modifier flags with the values RegisterHotKey uses (MOD_ALT, MOD_CONTROL, MOD_SHIFT, MOD_WIN).</summary>
[Flags]
public enum Mods
{
    None = 0,
    Alt = 1,
    Ctrl = 2,
    Shift = 4,
    Win = 8,
}

/// <summary>A key combination. Key is a Windows virtual-key code.</summary>
public readonly record struct Hotkey(Mods Mods, int Key)
{
    public override string ToString() => Hotkeys.Format(this);
}

public static class Hotkeys
{
    public const int VkTab = 0x09;
    /// <summary>VK_OEM_3: the key left of 1 on US keyboards (` and ~).</summary>
    public const int VkBacktick = 0xC0;

    public static readonly Hotkey Default = new(Mods.Alt, VkBacktick);

    // First name for each code is the one Format writes.
    private static readonly (string Name, int Vk)[] Names = BuildNames();

    private static (string, int)[] BuildNames()
    {
        var l = new List<(string, int)>
        {
            ("`", VkBacktick), ("Backtick", VkBacktick), ("Tilde", VkBacktick),
            ("Tab", VkTab), ("Space", 0x20), ("Enter", 0x0D), ("Esc", 0x1B), ("Escape", 0x1B),
            ("Insert", 0x2D), ("Delete", 0x2E), ("Home", 0x24), ("End", 0x23),
            ("PageUp", 0x21), ("PageDown", 0x22), ("Left", 0x25), ("Up", 0x26), ("Right", 0x27), ("Down", 0x28),
            ("Minus", 0xBD), ("Plus", 0xBB), ("Comma", 0xBC), ("Period", 0xBE),
            ("Semicolon", 0xBA), ("Slash", 0xBF), ("Backslash", 0xDC),
        };
        for (var c = 'A'; c <= 'Z'; c++) l.Add((c.ToString(), c));
        for (var d = 0; d <= 9; d++) l.Add((d.ToString(), 0x30 + d));
        for (var f = 1; f <= 24; f++) l.Add(("F" + f, 0x6F + f));
        return l.ToArray();
    }

    public static bool TryParse(string? text, out Hotkey hotkey, out string error)
    {
        hotkey = default;
        error = "";
        if (string.IsNullOrWhiteSpace(text)) { error = "Type a hotkey, for example Alt+`."; return false; }
        // "Alt++" would split badly; the key names use words (Plus) instead.
        var parts = text.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var mods = Mods.None;
        int? key = null;
        foreach (var p in parts)
        {
            switch (p.ToLowerInvariant())
            {
                case "alt": mods |= Mods.Alt; continue;
                case "ctrl" or "control": mods |= Mods.Ctrl; continue;
                case "shift": mods |= Mods.Shift; continue;
                case "win" or "windows": mods |= Mods.Win; continue;
            }
            if (key is not null) { error = $"Only one key can come after the modifiers ('{p}' is one too many)."; return false; }
            var found = Names.FirstOrDefault(n => string.Equals(n.Name, p, StringComparison.OrdinalIgnoreCase));
            if (found.Name is null) { error = $"'{p}' is not a key name this app knows."; return false; }
            key = found.Vk;
        }
        if (key is null) { error = "Add a key after the modifiers, for example Alt+`."; return false; }
        if (mods == Mods.None) { error = "Add Alt, Ctrl or Win. A key on its own would stop typing it anywhere."; return false; }
        if (mods == Mods.Shift) { error = "Shift alone is not enough: it would stop you typing that key's capital letter. Add Alt, Ctrl or Win."; return false; }
        if (key == VkTab && mods == Mods.Alt)
        {
            error = "Alt+Tab belongs to Windows. To use it, turn on \"Take over Alt+Tab\" instead.";
            return false;
        }
        hotkey = new Hotkey(mods, key.Value);
        return true;
    }

    public static string Format(Hotkey h)
    {
        var parts = new List<string>();
        if (h.Mods.HasFlag(Mods.Ctrl)) parts.Add("Ctrl");
        if (h.Mods.HasFlag(Mods.Alt)) parts.Add("Alt");
        if (h.Mods.HasFlag(Mods.Shift)) parts.Add("Shift");
        if (h.Mods.HasFlag(Mods.Win)) parts.Add("Win");
        var name = Names.FirstOrDefault(n => n.Vk == h.Key).Name ?? "0x" + h.Key.ToString("X2");
        parts.Add(name);
        return string.Join("+", parts);
    }

    /// <summary>The same combination with Shift added, used to go backwards through the list.
    /// Null when the hotkey already uses Shift.</summary>
    public static Hotkey? Backwards(Hotkey h) =>
        h.Mods.HasFlag(Mods.Shift) ? null : h with { Mods = h.Mods | Mods.Shift };
}
