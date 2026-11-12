using Swiveron.Platform.Windows;
using Xunit.Abstractions;

namespace Swiveron.Platform.Tests;

public class WindowsAudioTests
{
    private readonly ITestOutputHelper _output;

    public WindowsAudioTests(ITestOutputHelper output) => _output = output;

    [Fact]
    public async Task ListDevices_ReturnsWellFormedDevices()
    {
        if (!OperatingSystem.IsWindows()) return;

        var service = new WindowsAudioService();

        foreach (var list in new[]
        {
            await service.GetOutputDevicesAsync(),
            await service.GetInputDevicesAsync()
        })
        {
            Assert.All(list, d =>
            {
                Assert.False(string.IsNullOrWhiteSpace(d.Id));
                Assert.False(string.IsNullOrWhiteSpace(d.FriendlyName));
                _output.WriteLine($"{d.FriendlyName} -> {d.Id}");
            });
        }
    }
}