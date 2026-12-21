using System.Runtime.Versioning;
using OpenRGB.NET;
using Swiveron.Core.Services;

namespace Swiveron.Platform.Shared;

public partial class OpenRgbService : IRgbService
{
    public ServiceCapability Capability => ServiceCapability.Supported;

    public Task<IReadOnlyList<string>> GetProfileNamesAsync() => Task.Run(GetProfileNames);
    public Task ApplyProfileAsync(string profileName) => Task.Run(() => ApplyProfile(profileName));

    private static IReadOnlyList<string> GetProfileNames()
    {
        using var client = new OpenRgbClient();
        client.Connect();
        return client.GetProfiles().ToList();
    }

    private static void ApplyProfile(string profileName)
    {
        using var client = new OpenRgbClient();
        try
        {
            client.Connect();    
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Couldn't reach OpenRGB. Is it running with the SDK server on?", ex);
        }
        client.LoadProfile(profileName);
    }
}