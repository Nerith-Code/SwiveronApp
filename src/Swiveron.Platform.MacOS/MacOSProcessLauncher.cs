using Swiveron.Core.Models;
using Swiveron.Core.Services;

namespace Swiveron.Platform.MacOS;

public sealed class MacOSProcessLauncher : IProcessLauncher
{
    public Task LaunchAsync(AppEntry app) =>
        Task.FromException(new PlatformNotSupportedException("Launching apps isnt implemented yet on MacOS."));
}
