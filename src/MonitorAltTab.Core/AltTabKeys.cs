namespace MonitorAltTab.Core;

/// <summary>
/// Decides, for the optional "Take over Alt+Tab" mode, which key presses the keyboard hook
/// swallows. Only Tab while Alt is held, without Ctrl or Win, is taken; everything else passes on.
/// </summary>
public static class AltTabKeys
{
    public enum Action { PassOn, Forward, Backward, SwallowOnly }

    public static Action Decide(int vk, bool keyDown, bool altDown, bool ctrlDown, bool winDown, bool shiftDown, bool switcherOpen)
    {
        if (vk != Hotkeys.VkTab || !altDown || ctrlDown || winDown) return Action.PassOn;
        if (!keyDown) return switcherOpen ? Action.SwallowOnly : Action.PassOn;
        return shiftDown ? Action.Backward : Action.Forward;
    }

    /// <summary>The switcher picks the highlighted window once every modifier of the
    /// hotkey that opened it has been let go.</summary>
    public static bool AllReleased(Mods held, Mods hotkeyMods) => (held & hotkeyMods & ~Mods.Shift) == Mods.None;
}
