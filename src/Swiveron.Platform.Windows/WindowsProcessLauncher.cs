using System.ComponentModel;
using System.Diagnostics;
using Swiveron.Core.Models;
using Swiveron.Core.Services;

namespace Swiveron.Platform.Windows;

public class WindowsProcessLauncher : IProcessLauncher
{
    private const int ErrorCancelledByUser = 1223;

    public async Task LaunchAsync(AppEntry app)
    {
        if (string.IsNullOrWhiteSpace(app.Path))
            throw new ArgumentException("This app has no path set.", nameof(app));
        
        bool isFilePath = Path.IsPathRooted(app.Path);
        if (isFilePath && !File.Exists(app.Path))
            throw new FileNotFoundException($"'{app.Name}' was not found.", app.Path);
        
        var startInfo = new ProcessStartInfo
        {
            FileName = app.Path,
            Arguments = app.Arguments,
            UseShellExecute = true,
            WindowStyle = app.StartMinimized
                ? ProcessWindowStyle.Minimized
                : ProcessWindowStyle.Normal
        };

        if (!string.IsNullOrWhiteSpace(app.WorkingDirectory))
            startInfo.WorkingDirectory = app.WorkingDirectory;
        else if (isFilePath)
            startInfo.WorkingDirectory = Path.GetDirectoryName(app.Path) ?? "";
        
        await Task.Run(() =>
        {
            try
            {
                using var process = Process.Start(startInfo);
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelledByUser)
            {
                throw new InvalidOperationException(
                $"'{app.Name}' needs admininstrator premission and it was declined.", ex);
            }
        });
    }
}