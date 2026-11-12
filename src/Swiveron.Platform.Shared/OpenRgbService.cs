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
        try
        {
            using var client = new OpenRgbClient();
            client.Connect();
            return client.GetProfiles().ToList();
        }
        catch (Exception)
        {
            return Array.Empty<string>();
        }
    }

    private static void ApplyProfile(string profileName)
    {
        try
        {
            using var client = new OpenRgbClient();
            client.Connect();
            client.LoadProfile(profileName);
        }
        catch (Exception)
        {
            
        }
    }
}