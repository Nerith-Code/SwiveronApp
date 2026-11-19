using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Swiveron.Core.Models;
using Swiveron.Core.Services;
using Swiveron.Platform.Windows.Interop;
using static Swiveron.Platform.Windows.Interop.DisplayNative;

namespace Swiveron.Platform.Windows;

[SupportedOSPlatform("windows")]
public partial class WindowsMonitorService : IMonitorService
{
    public ServiceCapability Capability => ServiceCapability.Supported;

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

        return layout;
    }

    private static void Apply(MonitorLayout layout)
    {
        MonitorLayout before = ReadLayout();

        try
        {
            Stage(layout);
            Commit();
        }
        catch
        {
            try
            {
                Stage(before);
                Commit();
            }
            catch
            {
                
            }

            throw;
        }
    }

    private static void Stage(MonitorLayout layout)
    {
        IReadOnlyList<Display> displays = ReadDisplays();
        var enable = new List<Target>();
        var disable = new List<Display>();

        foreach (MonitorConfig config in layout.Monitors)
        {
            Display? display = displays.FirstOrDefault(d => d.Id == config.MonitorId);
            if (display is null)
            {
                continue;
            }

            if (config.Enabled)
            {
                enable.Add(new Target(display, config));
            }
            else if (display.Attached)
            {
                disable.Add(display);
            }
        }

        if (enable.Count == 0)
        {
            throw new InvalidOperationException("That layout would turn every monitor off, so it was not applied.");
        }

        Target primary = enable.FirstOrDefault(t => t.Config.IsPrimary) ?? enable[0];

        foreach (Target target in enable)
        {
            if (!TryReadMode(target.Display, out DEVMODE mode))
            {
                throw new InvalidOperationException($"Could not read the settings of '{target.Display.Name}'.");
            }

            mode.dmPositionX = target.Config.X - primary.Config.X;
            mode.dmPositionY = target.Config.Y - primary.Config.Y;
            mode.dmFields |= DM_POSITION;

            if (mode.dmBitsPerPel == 0)
                mode.dmBitsPerPel = 32;
            mode.dmFields |= DM_BITSPERPEL;

            if (target.Config.Width > 0 && target.Config.Height > 0)
            {
                mode.dmPelsWidth = (uint)target.Config.Width;
                mode.dmPelsHeight = (uint)target.Config.Height;
                mode.dmFields |= DM_PELSWIDTH | DM_PELSHEIGHT;
            }

            if (target.Config.RefreshRate > 0)
            {
                mode.dmDisplayFrequency = (uint)target.Config.RefreshRate;
                mode.dmFields |= DM_DISPLAYFREQUENCY;
            }

            uint flags = CDS_UPDATEREGISTRY | CDS_NORESET;
            if (ReferenceEquals(target, primary))
            {
                flags |= CDS_SET_PRIMARY;
            }

            Console.Error.WriteLine(
                $"{target.Display.AdapterName}: {mode.dmPelsWidth}x{mode.dmPelsHeight} @{mode.dmDisplayFrequency}Hz " +
                $"bpp={mode.dmBitsPerPel} pos={mode.dmPositionX},{mode.dmPositionY} fields=0x{mode.dmFields:X}");

            Check(ChangeDisplaySettingsEx(target.Display.AdapterName, ref mode, IntPtr.Zero, flags, IntPtr.Zero), target.Display.Name);
        }

        foreach (Display display in disable)
        {
            var off = new DEVMODE
            {
                dmSize = (ushort)Marshal.SizeOf<DEVMODE>(),
                dmFields = DM_POSITION | DM_PELSWIDTH |DM_PELSHEIGHT
            };

            Check(ChangeDisplaySettingsEx(display.AdapterName, ref off, IntPtr.Zero, CDS_UPDATEREGISTRY | CDS_NORESET, IntPtr.Zero), display.Name);
        }
    }

    private static void Commit() =>
        Check(ChangeDisplaySettingsExApply(null, IntPtr.Zero, IntPtr.Zero, 0, IntPtr.Zero), "Apply");

    private static List<Display> ReadDisplays()
    {
        var displays = new List<Display>();

        for (uint i = 0; ; i++)
        {
            DISPLAY_DEVICE adapter = NewDevice();
            if (!EnumDisplayDevices(null, i, ref adapter, 0))
            {
                break;
            }

            if ((adapter.StateFlags & DISPLAY_DEVICE_MIRRORING_DRIVER) != 0)
            {
                continue;
            }

            DISPLAY_DEVICE monitor = NewDevice();
            if(!EnumDisplayDevices(adapter.DeviceName, 0, ref monitor, 0))
            {
                continue;
            }

            displays.Add(new Display(
                AdapterName: adapter.DeviceName,
                Id: string.IsNullOrEmpty(monitor.DeviceID) ? adapter.DeviceName : monitor.DeviceID,
                Name: $"{monitor.DeviceString} ({adapter.DeviceName})",
                Attached: (adapter.StateFlags & DISPLAY_DEVICE_ATTACHED_TO_DESKTOP) != 0,
                Primary: (adapter.StateFlags & DISPLAY_DEVICE_PRIMARY_DEVICE) != 0
            ));
        }

        return displays;
    }

    private static bool TryReadMode(Display display, out DEVMODE mode)
    {
        mode = new DEVMODE { dmSize = (ushort)Marshal.SizeOf<DEVMODE>() };

        int which = display.Attached ? ENUM_CURRENT_SETTINGS : ENUM_REGISTRY_SETTINGS;
        return EnumDisplaySettingsEx(display.AdapterName, which, ref mode, 0);
    }

    private static DISPLAY_DEVICE NewDevice() =>
        new() { cb = Marshal.SizeOf<DISPLAY_DEVICE>() };

    private static void Check(int code, string what)
    {
        if (code == DISP_CHANGE_SUCCESSFUL)
        {
            return;
        }
        
        string reason = code switch
        {
            1 => "a restart is required",
            -1 => "failed",
            -2 => "that mode isn't supported",
            -3 => "the settings couldn't be saved",
            -4 => "bad flags",
            -5 => "bad parameters",
            _ => $"error code {code}"
        };

        throw new InvalidOperationException($"Windows refused the display change for '{what}': {reason}.");
    }
}