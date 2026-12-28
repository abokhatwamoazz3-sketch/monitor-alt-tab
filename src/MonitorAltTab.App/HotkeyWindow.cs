using MonitorAltTab.Core;

namespace MonitorAltTab.App;

/// <summary>A hidden window that receives the switcher hotkeys (forward, and the same with Shift for backwards).</summary>
internal sealed class HotkeyWindow : NativeWindow, IDisposable
{
    private const int ForwardId = 0x4D41, BackwardId = 0x4D42;
    private readonly List<int> _ids = new();
    public event Action<bool>? Pressed; // true = backwards

    public HotkeyWindow() => CreateHandle(new CreateParams());

    /// <summary>Returns false when another app already uses the combination.</summary>
    public bool Register(Hotkey forward)
    {
        UnregisterAll();
        if (!Add(ForwardId, forward)) return false;
        if (Hotkeys.Backwards(forward) is { } back) Add(BackwardId, back); // optional: may be taken
        return true;
    }

    private bool Add(int id, Hotkey h)
    {
        // No MOD_NOREPEAT: holding the key keeps moving the highlight, as Alt+Tab does.
        if (!Native.RegisterHotKey(Handle, id, (uint)h.Mods, (uint)h.Key)) return false;
        _ids.Add(id);
        return true;
    }

    public void UnregisterAll()
    {
        foreach (var id in _ids) Native.UnregisterHotKey(Handle, id);
        _ids.Clear();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Native.WM_HOTKEY)
        {
            var id = m.WParam.ToInt32();
            if (id == ForwardId) Pressed?.Invoke(false);
            else if (id == BackwardId) Pressed?.Invoke(true);
        }
        base.WndProc(ref m);
    }

    public void Dispose()
    {
        UnregisterAll();
        DestroyHandle();
    }
}
