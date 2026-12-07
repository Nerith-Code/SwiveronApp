using System.Diagnostics;
using Swiveron.Core.Models;
using Swiveron.Core.Services;
using Swiveron.Platform.Shared;

namespace Swiveron.Platform.MacOS;

public sealed class MacOSProcessLauncher : IProcessLauncher
{
    public async Task LaunchAsync(AppEntry app)
    {
        if (string.IsNullOrWhiteSpace(app.Path))
        {
            throw new ArgumentException("This app has no path set.", nameof(app));
        }
        if (LaunchTarget.IsUrl(app.Path))
        {
            await OpenAsync(app.Name, Quote(app.Path));
            return;
        }

        string path = app.Path.TrimEnd('/');

        if (path.EndsWith(".app", StringComparison.OrdinalIgnoreCase))
        {
            if (!Directory.Exists(path))
            {
                throw new FileNotFoundException($"'{app.Name}' was not found.", path);
            }

            string arguments = Quote(path);
            if (app.StartMinimized)
            {
                arguments = "-g -j" + arguments;
            }
            if (!string.IsNullOrWhiteSpace(app.Arguments))
            {
                arguments += " --args" + app.Arguments;
            }

            await OpenAsync(app.Name, arguments);
            return;
        }

        bool isFilePath = Path.IsPathRooted(path);
        if (isFilePath && !File.Exists(path))
        {
            throw new FileNotFoundException($"'{app.Name}' was not found.", path);
        }

        var startInfo = new ProcessStartInfo
        {
            Arguments = app.Arguments,
            UseShellExecute = false
        };

        if (!string.IsNullOrWhiteSpace(app.WorkingDirectory))
        {
            startInfo.WorkingDirectory = app.WorkingDirectory;
        }
        else if (isFilePath)
        {
            startInfo.WorkingDirectory = Path.GetDirectoryName(path) ?? "";
        }

        using var process = Process.Start(startInfo);
    }

    private static string Quote(string value) => "\"" + value.Replace("\"", "\\\"") + "\"";

    private static async Task OpenAsync(string name, string arguments)
    {
        var startInfo = new ProcessStartInfo("/usr/bin/open")
        {
            Arguments = arguments,
            UseShellExecute = false,
            RedirectStandardError = true
        };

        using var process = Process.Start(startInfo)!;
        string error = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"Could not open '{name}': {error.Trim()}");
        }
    }
}