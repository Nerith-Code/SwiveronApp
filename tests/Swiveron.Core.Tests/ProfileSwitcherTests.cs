using Swiveron.Core;
using Swiveron.Core.Models;
using Swiveron.Core.Services;

namespace Swiveron.Core.Tests;

public class ProfileSwitcherTests
{
    private class FakeLauncher : IProcessLauncher
    {
        public List<string> Launched { get; } = new();
        public string? FailOn { get; set; }

        public Task LaunchAsync(AppEntry app)
        {
            if (app.Name == FailOn)
                throw new IOException("boom");

            Launched.Add(app.Name);
            return Task.CompletedTask;
        }
    }

    private class FakeCloser : IProcessCloser
    {
        public List<string> Closed { get; } = new();

        public Task<int> CloseAsync(string processName)
        {
            Closed.Add(processName);
            return Task.FromResult(1);
        }
    }

    private static ProfileSwitcher CreateSwitcher(FakeLauncher launcher, FakeCloser? closer = null) => new(
        launcher,
        closer ?? new FakeCloser(),
        new UnsupportedAudioService("test"),
        new UnsupportedMonitorService("test"),
        new UnsupportedRgbService("test"));

    [Fact]
    public async Task SwitchTo_ClosesListedProcesses_SkippingBlankNames()
    {
        var closer = new FakeCloser();
        var profile = new Profile { CloseProcesses = { "Discord", "  ", "Spotify" } };

        var result = await CreateSwitcher(new FakeLauncher(), closer)
            .SwitchToAsync(profile, new List<MonitorLayout>());

        Assert.True(result.Success);
        Assert.Equal(new[] { "Discord", "Spotify" }, closer.Closed);
    }

    [Fact]
    public async Task SwitchTo_LaunchesOnlyEnabledApps()
    {
        var launcher = new FakeLauncher();
        var profile = new Profile
        {
            Apps =
            {
                new AppEntry { Name = "A" },
                new AppEntry { Name = "B", Enabled = false },
                new AppEntry { Name = "C" }
            }
        };

        var result = await CreateSwitcher(launcher).SwitchToAsync(profile, new List<MonitorLayout>());

        Assert.True(result.Success);
        Assert.Equal(new[] { "A", "C" }, launcher.Launched);
    }

    [Fact]
    public async Task SwitchTo_WhenOneAppFails_StillLaunchesTheRest()
    {
        var launcher = new FakeLauncher { FailOn = "A" };
        var profile = new Profile
        {
            Apps = { new AppEntry { Name = "A" }, new AppEntry { Name = "B" } }
        };

        var result = await CreateSwitcher(launcher).SwitchToAsync(profile, new List<MonitorLayout>());

        Assert.False(result.Success);
        Assert.Single(result.Errors);
        Assert.Equal(new[] { "B" }, launcher.Launched);
    }
}