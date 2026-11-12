using Swiveron.Core.Models;
namespace Swiveron.Core.Services;

public class UnsupportedRgbService : IRgbService
{
    private readonly string _reason;

    public UnsupportedRgbService(string reason) => _reason = reason;

    public ServiceCapability Capability => ServiceCapability.Unsupported(_reason);

    public Task<IReadOnlyList<string>> GetProfileNamesAsync() =>
        Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());

    public Task ApplyProfileAsync(string profileName) => Task.CompletedTask;
}