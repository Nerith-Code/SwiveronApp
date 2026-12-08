using System.Runtime.Versioning;
using Microsoft.Win32;
using Swiveron.Core.Services;
using Swiveron.Platform.Shared;

namespace Swiveron.Platform.Windows;

[SupportedOSPlatform("windows")]
public class WindowsStartupService : IStartupService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ApprovedKeyPath =
        @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    private const string ValueName = "Swiveron";

    public ServiceCapability Capability => ServiceCapability.Supported;

    public Task<bool> IsEnabledAsync() => Task.Run(IsEnabled);

    public Task SetEnabledAsync(bool enabled) => Task.Run(() => SetEnabled(enabled));

    private static bool IsEnabled()
    {
        using RegistryKey? run = Registry.CurrentUser.OpenSubKey(RunKeyPath);
        if (run?.GetValue(ValueName) is not string)
            return false;
        
        using RegistryKey? approved = Registry.CurrentUser.OpenSubKey(ApprovedKeyPath);
        return WindowsStartupEntry.IsApproved(approved?.GetValue(ValueName) as byte[]);
    }

    public static void SetEnabled(bool enabled)
    {
        if (enabled)
        {
            string command = WindowsStartupEntry.BuildRunCommand(RunningProgram.GetPath());

            using RegistryKey run = Registry.CurrentUser.CreateSubKey(RunKeyPath);
            run.SetValue(ValueName, command, RegistryValueKind.String);

            using RegistryKey approved = Registry.CurrentUser.CreateSubKey(ApprovedKeyPath);
            approved.SetValue(ValueName, WindowsStartupEntry.EnabledMarker, RegistryValueKind.Binary);
        }
        else
        {
            using RegistryKey? run = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
            run?.DeleteValue(ValueName, throwOnMissingValue: false);

            using RegistryKey? approved = Registry.CurrentUser.OpenSubKey(ApprovedKeyPath, writable: true);
            approved?.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }
}