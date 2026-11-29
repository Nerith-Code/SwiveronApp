using Swiveron.Core.Services;

namespace Swiveron.Platform.MacOS;

public sealed class MacOSStartupService : IStartupService
{
    public ServiceCapability Capability { get; } = ServiceCapability.Unsupported("Launch at login isnt supported yet on macos.");

    public Task<bool> IsEnabledAsync() => Task.FromResult(false);
    public Task SetEnabledAsync(bool enabled) => Task.CompletedTask;
}