using Swiveron.Core.Models;
using Swiveron.Core.Services;
using Swiveron.Platform.Linux;
using Swiveron.Platform.Windows;

namespace Swiveron.Platform.Tests;

public class ProcessLauncherTests
{
    private static IProcessLauncher[] Launchers() => new IProcessLauncher[]
    {
        new WindowsProcessLauncher(),
        new LinuxProcessLauncher()
    };

    [Fact]
    public async Task Launch_WhenPathEmpty_ThrowsArgumentException()
    {
        foreach (var launcher in Launchers())
        {
            await Assert.ThrowsAsync<ArgumentException>(
                () => launcher.LaunchAsync(new AppEntry { Name = "Empty" }));
        }
    }

    [Fact]
    public async Task Launch_WhenFileDoesNotExist_ThrowsFileNotFound()
    {
        string missing = Path.Combine(Path.GetTempPath(), "nope-" + Guid.NewGuid());

        foreach (var launcher in Launchers())
        {
            await Assert.ThrowsAsync<FileNotFoundException>(
                () => launcher.LaunchAsync(new AppEntry { Name = "Missing", Path = missing }));
        }
    }
}