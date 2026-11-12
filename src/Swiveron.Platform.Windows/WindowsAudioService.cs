using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using NAudio.CoreAudioApi;
using Swiveron.Core.Models;
using Swiveron.Core.Services;
using Swiveron.Platform.Windows.Interop;

namespace Swiveron.Platform.Windows;

[SupportedOSPlatform("windows")]
public class WindowsAudioService : IAudioService
{
    public ServiceCapability Capability => ServiceCapability.Supported;

    public Task<IReadOnlyList<AudioDevice>> GetOutputDevicesAsync() =>
        Task.Run(() => ListDevices(DataFlow.Render));
    
    public Task<IReadOnlyList<AudioDevice>> GetInputDevicesAsync() =>
        Task.Run(() => ListDevices(DataFlow.Capture));
    
    public Task SetDefaultOutputAsync(AudioDevice device) =>
        Task.Run(() => SetDefault(device, DataFlow.Render));
    
    public Task SetDefaultInputAsync(AudioDevice device) =>
        Task.Run(() => SetDefault(device, DataFlow.Capture));
    
    public static IReadOnlyList<AudioDevice> ListDevices(DataFlow flow)
    {
        var devices = new List<AudioDevice>();
        using var enumerator = new MMDeviceEnumerator();

        foreach (MMDevice device in enumerator.EnumerateAudioEndPoints(flow, DeviceState.Active))
        {
            devices.Add(new AudioDevice { Id = device.ID, FriendlyName = device.FriendlyName });
            device.Dispose();
        }

        return devices;
    }

    public static void SetDefault(AudioDevice device, DataFlow flow)
    {
        if (!ListDevices(flow).Any(d => d.Id == device.Id))
            throw new InvalidOperationException($"'{device.FriendlyName}' is not connected");
        
        var policy = (IPolicyConfig)new PolicyConfigClient();
        try
        {
            Marshal.ThrowExceptionForHR(policy.SetDefaultEndpoint(device.Id, AudioRole.Console));
            Marshal.ThrowExceptionForHR(policy.SetDefaultEndpoint(device.Id, AudioRole.Multimedia));
        }
        finally
        {
            Marshal.ReleaseComObject(policy);
        }
    }
}