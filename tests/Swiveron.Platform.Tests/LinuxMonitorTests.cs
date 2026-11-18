using System.Globalization;
using Swiveron.Core.Models;
using Swiveron.Platform.Linux;

namespace Swiveron.Platform.Tests;

public class LinuxMonitorTests
{
    private const string HyprlandJson = """
        [
          { "name": "DP-1", "description": "Dell U2720Q", "width": 2560, "height": 1440,
            "refreshRate": 143.981, "x": 0, "y": 0, "scale": 1.0, "transform": 0, "disabled": false },
          { "name": "HDMI-A-1", "description": "LG", "width": 1920, "height": 1080,
            "refreshRate": 60.0, "x": 2560, "y": 0, "scale": 1.0, "transform": 0, "disabled": true }
        ]
        """;

    private const string KdeJson = """
        { "outputs": [
          { "name": "eDP-1", "enabled": true, "connected": true, "primary": true,
            "pos": { "x": 0, "y": 0 }, "currentModeId": "2",
            "modes": [ { "id": "1", "size": { "width": 1920, "height": 1080 }, "refreshRate": 144.0 },
                       { "id": "2", "size": { "width": 1920, "height": 1080 }, "refreshRate": 60.0 } ] },
          { "name": "HDMI-A-1", "enabled": true, "connected": true, "primary": false,
            "pos": { "x": 1920, "y": 0 }, "currentModeId": "5",
            "modes": [ { "id": "5", "size": { "width": 2560, "height": 1440 }, "refreshRate": 60.0 } ] }
        ] }
        """;

    [Fact]
    public void Hyprland_ParseLayout_ReadsEnabledState()
    {
        var layout = HyprlandMonitorService.ParseLayout(HyprlandJson);

        Assert.Equal(2, layout.Monitors.Count);
        Assert.True(layout.Monitors[0].Enabled);
        Assert.False(layout.Monitors[1].Enabled);
        Assert.Equal(2560, layout.Monitors[0].Width);
    }

    [Fact]
    public void Hyprland_BuildRules_EnablesBeforeDisables()
    {
        var current = HyprlandMonitorService.ParseLayout(HyprlandJson);
        var target = new MonitorLayout
        {
            Monitors =
            {
                new MonitorConfig { MonitorId = "HDMI-A-1", Enabled = false },
                new MonitorConfig { MonitorId = "DP-1", Enabled = true, Width = 2560, Height = 1440, RefreshRate = 143.981, Scale = 1.0 }
            }
        };

        var rules = HyprlandMonitorService.BuildRules(target, current);

        Assert.Equal(new[] { "DP-1,2560x1440@143.98,0x0,1", "HDMI-A-1,disable" }, rules);
    }

    [Fact]
    public void Hyprland_BuildRules_UsesDotDecimalsInCroatianCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("hr-HR");
        try
        {
            var current = HyprlandMonitorService.ParseLayout(HyprlandJson);
            var target = new MonitorLayout
            {
                Monitors = { new MonitorConfig { MonitorId = "DP-1", Enabled = true, Width = 2560, Height = 1440, RefreshRate = 143.981, Scale = 1.25 } }
            };

            string rule = Assert.Single(HyprlandMonitorService.BuildRules(target, current));

            Assert.Contains("@143.98", rule);
            Assert.EndsWith(",1.25", rule);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Hyprland_BuildRules_RefusesToTurnEverythingOff()
    {
        var current = HyprlandMonitorService.ParseLayout(HyprlandJson);
        var target = new MonitorLayout { Monitors = { new MonitorConfig { MonitorId = "DP-1", Enabled = false } } };

        Assert.Throws<InvalidOperationException>(() => HyprlandMonitorService.BuildRules(target, current));
    }

    [Fact]
    public void Kde_BuildArguments_PicksModeIdAndDisablesOthers()
    {
        var current = KdeMonitorService.ParseOutputs(KdeJson);
        var target = new MonitorLayout
        {
            Monitors =
            {
                new MonitorConfig { MonitorId = "eDP-1", Enabled = true, Width = 1920, Height = 1080, RefreshRate = 144, X = 0, Y = 0 },
                new MonitorConfig { MonitorId = "HDMI-A-1", Enabled = false }
            }
        };

        var arguments = KdeMonitorService.BuildArguments(target, current);

        Assert.Equal(
            new[] { "output.eDP-1.enable", "output.eDP-1.mode.1", "output.eDP-1.position.0,0", "output.HDMI-A-1.disable" },
            arguments);
    }
}