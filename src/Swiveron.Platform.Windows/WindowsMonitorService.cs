using System.Runtime.Versioning;
using Swiveron.Core.Models;
using Swiveron.Core.Services;
using Swiveron.Platform.Windows.Interop;

namespace Swiveron.Platform.Windows;

[SupportedOSPlatform("windows")]
public partial class WindowsMonitorService : IMonitorService
{
    public ServiceCapability Capability = ServiceCapability.Supported;

    public Task<MonitorLayout> GetCurrentLayoutAsync() => Task.Run(ReadLayout);

    public Task ApplyAsync(MonitorLayout layout) => Task.Run(() => Apply(layout));

    private sealed record Display(string AdapterName, string Id, string Name, bool Attached, bool Primary);
    private sealed record Target(Display Display, MonitorConfig Config);

    private static MonitorLayout ReadLayout()
    {
        var layout = new MonitorLayout { Name = "Current"};

        foreach (Display display in ReadDisplays())
        {
            TryReadMode(display, out DEVMODE mode);

            layout.Monitors.Add(new MonitorConfig
            {
                MonitorId = display.Id,
                DisplayName = display.Name,
                Enabled = display.Attached,
                IsPrimary = display.Primary,
                X = mode.dmPositionX,
                Y = mode.dmPositionY,
                Width = (int)mode.dmPelsWidth,
                Height = (int)mode.dmPelsHeight,
                RefreshRate = mode.dmDisplayFrequency
            });
        }
    }
}