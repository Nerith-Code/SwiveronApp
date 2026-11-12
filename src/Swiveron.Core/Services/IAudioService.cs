using Swiveron.Core.Models;
using Swiveron.Core.Services;
namespace Swiveron.Core.Models;

public interface IAudioService
{
    ServiceCapability Capability { get; }

    Task<IReadOnlyList<AudioDevice>> GetOutputDevicesAsync();
    Task<IReadOnlyList<AudioDevice>> GetInputDevicesAsync();
    Task SetDefaultOutputAsync(AudioDevice device);
    Task SetDefaultInputAsync(AudioDevice device);
}