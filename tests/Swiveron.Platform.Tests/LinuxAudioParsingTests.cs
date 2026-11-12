using Swiveron.Platform.Linux;

namespace Swiveron.Platform.Tests;

public class LinuxAudioParsingTests
{
    private const string Json = """
        [
          { "name": "alsa_output.pci-0000_00_1f.3.analog-stereo", "description": "Built-in Audio Analog Stereo" },
          { "name": "alsa_output.pci-0000_00_1f.3.analog-stereo.monitor", "description": "Monitor of Built-in Audio" },
          { "name": "bluez_output.AA_BB_CC", "description": "Headset" }
        ]
        """;

    [Fact]
    public void ParseDevices_SkipsMonitorSources()
    {
        var devices = LinuxAudioService.ParseDevices(Json);

        Assert.Equal(2, devices.Count);
        Assert.DoesNotContain(devices, d => d.Id.EndsWith(".monitor"));
    }

    [Fact]
    public void ParseDevices_UsesDescriptionAsFriendlyName()
    {
        var devices = LinuxAudioService.ParseDevices(Json);

        Assert.Equal("Headset", devices[1].FriendlyName);
        Assert.Equal("bluez_output.AA_BB_CC", devices[1].Id);
    }

    [Fact]
    public void ParseDevices_EmptyArray_ReturnsNoDevices() =>
        Assert.Empty(LinuxAudioService.ParseDevices("[]"));
}