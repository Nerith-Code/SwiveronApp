using System.Security;
using Swiveron.Core.Services;
using Swiveron.Platform.Shared;

namespace Swiveron.Platform.MacOS;

public sealed class MacOSStartupService : IStartupService
{
    private const string Label = "com.swiveron.app";

    private readonly string _filePath;
    private readonly string? _executablePath;

    public ServiceCapability Capability => ServiceCapability.Supported;

    public MacOSStartupService(string? agentsFolder = null, string? executablePath = null)
    {
        agentsFolder ??= Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "LaunchAgents");
        _filePath = Path.Combine(agentsFolder, Label + ".plist");
        _executablePath = executablePath;
    }

    public Task<bool> IsEnabledAsync() => Task.FromResult(File.Exists(_filePath));

    public Task SetEnabledAsync(bool enabled) => Task.Run(() =>
    {
        if (enabled)
        {
            string plist = BuildPlist(_executablePath ?? RunningProgram.GetPath());
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
            File.WriteAllText(_filePath, plist);
        }
        else
        {
            File.Delete(_filePath);
        }
    });

    public static string BuildPlist(string executablePath)
    {
        string path = SecurityElement.Escape(executablePath);
        return $"""
            <?xml version="1.0" encoding="UTF-8">
            <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
            <plist version="1.0">
            <dict>
                <key>Label</key>
                <string>{Label}</string>
                <key>ProgramArguments</key>
                <array>
                    <string>{path}</string>
                    <string>--tray</string>
                </array>
                <key>RunAtLoad</key>
                <true/>
            </dict>
            </plist>
        """;
    }
}