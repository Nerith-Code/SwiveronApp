using Swiveron.Core.Models;
namespace Swiveron.Core.Services;

public class UnsupportedAudioService : IAudioService
{
    private readonly string _reason;

    public UnsupportedAudioService(string reason) => _reason = reason;

    public ServiceCapability Capability => ServiceCapability.Unsupported(_reason);

    public Task<IReadOnlyList<AudioDevice>> GetOutputDevicesAsync() =>
        Task.FromResult<IReadOnlyList<AudioDevice>>(Array.Empty<AudioDevice>());

    public Task<IReadOnlyList<AudioDevice>> GetInputDevicesAsync() =>
        Task.FromResult<IReadOnlyList<AudioDevice>>(Array.Empty<AudioDevice>());

    public Task SetDefaultOutputAsync(AudioDevice device) => Task.CompletedTask;
    public Task SetDefaultInputAsync(AudioDevice device) => Task.CompletedTask;
}