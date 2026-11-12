namespace Swiveron.Core.Services;

public interface IStartupService
{
    ServiceCapability Capability { get; }

    Task<bool> IsEnabledAsync();
    Task SetEnabledAsync(bool enabled);
}