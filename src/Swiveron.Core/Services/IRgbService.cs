namespace Swiveron.Core.Services;

public interface IRgbService
{
    ServiceCapability Capability { get; }

    Task<IReadOnlyList<string>> GetProfileNamesAsync();
    Task ApplyProfileAsync(string profileName);
}