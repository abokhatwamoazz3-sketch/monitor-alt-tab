using System.Runtime.InteropServices;
using MonitorAltTab.Core;

namespace MonitorAltTab.App;

/// <summary>
/// Only used when "Take over Alt+Tab" is on. A low-level keyboard hook sees Alt+Tab before
/// Windows does and swallows it. If this app ever stops responding, Windows drops the hook by
/// itself after a short timeout, so Alt+Tab cannot stay broken.
/// </summary>
internal sealed class AltTabHook : IDisposable
{
    private readonly Native.LowLevelKeyboardProc _proc; // kept alive so the GC cannot collect it
    private IntPtr _hook;
    private readonly Func<bool> _isOpen;
    public event Action<bool>? Pressed; // true = backwards

    public AltTabHook(Func<bool> isOpen)
    {
        _isOpen = isOpen;
        _proc = Callback;
    }

    public bool Start()
    {
        if (_hook != IntPtr.Zero) return true;
        _hook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, _proc, Native.GetModuleHandle(null), 0);
        return _hook != IntPtr.Zero;
    }

    public void Stop()
    {
        if (_hook != IntPtr.Zero) Native.UnhookWindowsHookEx(_hook);
        _hook = IntPtr.Zero;
    }

    private IntPtr Callback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var k = Marshal.PtrToStructure<Native.KBDLLHOOKSTRUCT>(lParam);
            var msg = wParam.ToInt32();
            var down = msg is Native.WM_KEYDOWN or Native.WM_SYSKEYDOWN;
            var altDown = (k.flags & 0x20) != 0 /* LLKHF_ALTDOWN */ || Native.IsDown(Native.VK_MENU);
            var action = AltTabKeys.Decide((int)k.vkCode, down, altDown,
                Native.IsDown(Native.VK_CONTROL), Native.IsDown(Native.VK_LWIN) || Native.IsDown(Native.VK_RWIN),
                Native.IsDown(Native.VK_SHIFT), _isOpen());
            switch (action)
            {
                case AltTabKeys.Action.Forward: Pressed?.Invoke(false); return (IntPtr)1;
                case AltTabKeys.Action.Backward: Pressed?.Invoke(true); return (IntPtr)1;
                case AltTabKeys.Action.SwallowOnly: return (IntPtr)1;
            }
        }
        return Native.CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    public void Dispose() => Stop();
}
