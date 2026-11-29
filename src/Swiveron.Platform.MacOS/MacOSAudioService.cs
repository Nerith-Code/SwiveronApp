using Swiveron.Core.Models;
using Swiveron.Core.Services;

namespace Swiveron.Platform.MacOS;

public sealed class MacOSAudioService : IAudioService
{
    public ServiceCapability Capability { get; } = ServiceCapability.Unsupported("Audio switching isnt implemented yet");

    public Task<IReadOnlyList<AudioDevice>> GetOutputDevicesAsync() => Task.FromResult<IReadOnlyList<AudioDevice>>([]);

    public Task<IReadOnlyList<AudioDevice>> GetInputDevicesAsync() => Task.FromResult<IReadOnlyList<AudioDevice>>([]);

    public Task SetDefaultOutputAsync(AudioDevice device) => Task.CompletedTask;
    public Task SetDefaultInputAsync(AudioDevice device) => Task.CompletedTask;
}