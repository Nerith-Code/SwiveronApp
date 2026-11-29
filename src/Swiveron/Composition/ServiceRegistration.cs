using System;
using Microsoft.Extensions.DependencyInjection;
using Swiveron.Core;
using Swiveron.Core.Config;
using Swiveron.Core.Models;
using Swiveron.Core.Services;
using Swiveron.Platform.Linux;
using Swiveron.Platform.MacOS;
using Swiveron.Platform.Shared;
using Swiveron.Platform.Windows;
using Swiveron.ViewModels;

namespace Swiveron.Composition;

public static class ServiceRegistration
{
    public static IServiceProvider Build()
    {
        var services = new ServiceCollection();

        services.AddSingleton(new ConfigStore(ConfigPaths.GetConfigFolder()));
        services.AddSingleton<ProfileSwitcher>();
        services.AddSingleton<MainViewModel>();

        if (OperatingSystem.IsWindows())
        {
            services.AddSingleton<IProcessLauncher, WindowsProcessLauncher>();
            services.AddSingleton<IAudioService, WindowsAudioService>();
            services.AddSingleton<IStartupService, WindowsStartupService>();
            services.AddSingleton<IHotkeyService, WindowsHotkeyService>();
            services.AddSingleton<IMonitorService, WindowsMonitorService>();
        }
        else if (OperatingSystem.IsLinux())
        {
            services.AddSingleton<IProcessLauncher, LinuxProcessLauncher>();
            services.AddSingleton<IAudioService, LinuxAudioService>();
            services.AddSingleton<IStartupService, LinuxStartupService>();
            services.AddSingleton<IHotkeyService>(new UnsupportedHotkeyService("Wayland doesn't allow global hotkeys inside apps. You need to bind 'swiveron switch <profile>'."));
            services.AddSingleton(CreateLinuxMonitorService());
        }
        else if (OperatingSystem.IsMacOS())
        {
            services.AddSingleton<IProcessLauncher, MacOSProcessLauncher>();
            services.AddSingleton<IAudioService, MacOSAudioService>();
            services.AddSingleton<IStartupService, MacOSStartupService>();
            // services.AddSingleton<IHotkeyService, MacOSHotkeyService>();
            // services.AddSingleton<IMonitorService, MacOSMonitorService>();
            services.AddSingleton<IHotkeyService>(new UnsupportedHotkeyService(
                "Global hotkeys aren't implemented on macOS yet. Bind 'swiveron switch <profile>' from Shortcuts or Hammerspoon."));
            services.AddSingleton<IMonitorService>(new UnsupportedMonitorService(
                "Monitor switching isn't implemented on macOS yet."));
            // throw new PlatformNotSupportedException("The macOS process launcher has not been written yet.");
        }

        services.AddSingleton<IRgbService, OpenRgbService>();
        services.AddSingleton<IProcessCloser, ProcessCloser>();
        
        return services.BuildServiceProvider();
    }

    private static IMonitorService CreateLinuxMonitorService()
    {
        string desktop = Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP") ?? "";

        if (desktop.Contains("Hyprland", StringComparison.OrdinalIgnoreCase))
        {
            return new HyprlandMonitorService();
        }

        if (desktop.Contains("KDE", StringComparison.OrdinalIgnoreCase))
        {
            return new KdeMonitorService();
        }

        return new UnsupportedMonitorService(
            $"Monitor switching isn't supported on '{(desktop.Length > 0 ? desktop : "this desktop")}' yet " +
            "(supported: Hyprland, KDE Plasma).");
    }
}