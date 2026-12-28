using System.Text.Json;
using System.Text.Json.Serialization;

namespace MonitorAltTab.Core;

public sealed class AppSettings
{
    public string Hotkey { get; set; } = "Alt+`";
    public MonitorChoice Monitor { get; set; } = MonitorChoice.Mouse;
    public bool IncludeMinimized { get; set; } = true;
    /// <summary>Off by default. When on, Alt+Tab opens this switcher instead of Windows' own.</summary>
    public bool TakeOverAltTab { get; set; }
}

public static class SettingsFile
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string DefaultPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "monitor-alt-tab", "settings.json");

    /// <summary>Missing file: defaults. A file that cannot be read is kept as *.bad and defaults are used.</summary>
    public static AppSettings Load(string path)
    {
        if (!File.Exists(path)) return new AppSettings();
        try
        {
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), Options) ?? new AppSettings();
        }
        catch (JsonException)
        {
            File.Copy(path, path + ".bad", overwrite: true);
            return new AppSettings();
        }
    }

    public static void Save(string path, AppSettings s)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(s, Options));
        File.Move(tmp, path, overwrite: true);
    }
}

/// <summary>The "Start with Windows" value under HKCU\...\Run.</summary>
public static class StartupCommand
{
    public static string Build(string exePath) => "\"" + exePath + "\"";

    public static bool PointsAt(string? value, string exePath)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        var v = value.Trim();
        if (v.StartsWith('"'))
        {
            var end = v.IndexOf('"', 1);
            v = end > 0 ? v[1..end] : v.Trim('"');
        }
        return string.Equals(Path.GetFullPath(v), Path.GetFullPath(exePath), StringComparison.OrdinalIgnoreCase);
    }
}
