using Swiveron.Core.Services;
using Swiveron.Platform.Shared;

namespace Swiveron.Platform.Linux;

public class LinuxStartupService : IStartupService
{
    private static readonly char[] UnsupportedPathChars = { '"', '`', '$', '\\', '%', '\n', '\r' };

    private readonly string _filePath;
    private readonly string? _executablePath;

    public LinuxStartupService(string? autostartFolder = null, string? executablePath = null)
    {
        autostartFolder ??= Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "autostart");

        _filePath = Path.Combine(autostartFolder, "swiveron.desktop");
        _executablePath = executablePath;
    }

    public ServiceCapability Capability { get; } = BuildCapability();

    public Task<bool> IsEnabledAsync() =>
        Task.Run(() => File.Exists(_filePath) && IsEnabledInEntry(File.ReadAllText(_filePath)));
    
    public Task SetEnabledAsync(bool enabled) => Task.Run(() =>
    {
        if (enabled)
        {
            string entry = BuildDesktopEntry(_executablePath ?? RunningProgram.GetPath());
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
            File.WriteAllText(_filePath, entry);
        }
        else
        {
            File.Delete(_filePath);
        }
    });

    public static string BuildDesktopEntry(string executablePath)
    {
        if (executablePath.IndexOfAny(UnsupportedPathChars) >= 0)
            throw new NotSupportedException($"The path '{executablePath}' contains a character that autostart entries cannot represent safely.");

        return string.Join('\n',
            "[Desktop Entry]",
            "Type=Application",
            "Name=Swiveron",
            "Comment=Session switcher",
            $"Exec=\"{executablePath}\" --tray",
            "Terminal=false",
            "X-GNOME-Autostart-enabled=true",
            "");
    }

    public static bool IsEnabledInEntry(string content)
    {
        foreach (string raw in content.Split('\n'))
        {
            string line = raw.Trim();

            if (line.Equals("Hidden=true", StringComparison.OrdinalIgnoreCase) ||
                line.Equals("X-GNOME-Autostart-enabled=false", StringComparison.OrdinalIgnoreCase))
                return false;
        }

        return true;
    }

    private static ServiceCapability BuildCapability()
    {
        string desktop = Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP") ?? "";

        return desktop.Contains("Hyprland", StringComparison.OrdinalIgnoreCase)
            ? new ServiceCapability(true, "Hyprland doesn't run autostart entries by itself. You need to add it to autostart by yourself.")
            : ServiceCapability.Supported;
    }
}