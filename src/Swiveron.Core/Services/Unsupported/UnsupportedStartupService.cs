namespace Swiveron.Core.Services;

public class UnsupportedStartupService : IStartupService
{
    private readonly string _reason;

    public UnsupportedStartupService(string reason) => _reason = reason;

    public ServiceCapability Capability => ServiceCapability.Unsupported(_reason);

    public Task<bool> IsEnabledAsync() =>
        Task.FromResult(false);

    public Task SetEnabledAsync(bool enabled) => Task.CompletedTask;
}