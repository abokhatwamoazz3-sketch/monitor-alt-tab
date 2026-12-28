using Microsoft.Win32;
using MonitorAltTab.Core;

namespace MonitorAltTab.App;

/// <summary>"Start with Windows": one value under HKCU\...\Run, for this user only.</summary>
internal static class StartupRegistry
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "monitor-alt-tab";

    public static bool IsEnabled(string exe)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return StartupCommand.PointsAt(key?.GetValue(ValueName) as string, exe);
    }

    public static void Set(string exe, bool on)
    {
        if (on)
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            key.SetValue(ValueName, StartupCommand.Build(exe));
        }
        else
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            key?.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }
}
