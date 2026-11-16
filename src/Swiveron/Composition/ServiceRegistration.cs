using System;
using Microsoft.Extensions.DependencyInjection;
using Swiveron.Core;
using Swiveron.Core.Config;
using Swiveron.Core.Models;
using Swiveron.Core.Services;
using Swiveron.Platform.Linux;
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
            // services.AddSingleton<IMonitorService, WindowsMonitorService>();
        }
        else if (OperatingSystem.IsLinux())
        {
            services.AddSingleton<IProcessLauncher, LinuxProcessLauncher>();
            services.AddSingleton<IAudioService, LinuxAudioService>();
            services.AddSingleton<IStartupService, LinuxStartupService>();
            services.AddSingleton<IHotkeyService>(new UnsupportedHotkeyService("Wayland doesn't allow global hotkeys inside apps. You need to bind 'swiveron switch <profile>'."));
            // services.AddSingleton<IMonitorService, LinuxMonitorService>();
        }
        else if (OperatingSystem.IsMacOS())
        {
            // services.AddSingleton<IProcessLauncher, MacOSProcessLauncher>();
            // services.AddSingleton<IAudioService, MacOSAudioService>();
            // services.AddSingleton<IStartupService, MacOSStartupService>();
            // services.AddSingleton<IHotkeyService, MacOSHotkeyService>();
            // services.AddSingleton<IMonitorService, MacOSMonitorService>();
            throw new PlatformNotSupportedException("The macOS process launcher has not been written yet.");
        }

        services.AddSingleton<IRgbService, OpenRgbService>();
        services.AddSingleton<IProcessCloser, ProcessCloser>();

        // Not implemented yet
        services.AddSingleton<IMonitorService>(new UnsupportedMonitorService("Monitor switching is not implemented yet."));
        
        return services.BuildServiceProvider();
    }
}