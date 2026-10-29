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
            services.AddSingleton<IAudioService>(
                new UnsupportedAudioService("Windows audio switching is not implemented yet."));
        }
        else if (OperatingSystem.IsLinux())
        {
            services.AddSingleton<IProcessLauncher, LinuxProcessLauncher>();
            services.AddSingleton<IAudioService, LinuxAudioService>();
        }
        else
        {
            throw new PlatformNotSupportedException(
                "The macOS process launcher has not been written yet.");
        }

        // Not implemented yet
        services.AddSingleton<IMonitorService>(new UnsupportedMonitorService("Monitor switching is not implemented yet."));
        services.AddSingleton<IRgbService>(new UnsupportedRgbService("RGB support is not implemented yet."));
        services.AddSingleton<IStartupService>(new UnsupportedStartupService("Start with system is not implemented yet."));
        services.AddSingleton<IHotkeyService>(new UnsupportedHotkeyService("Hotkeys are not implemented yet."));

        return services.BuildServiceProvider();
    }
}