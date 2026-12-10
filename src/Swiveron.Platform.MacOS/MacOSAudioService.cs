using System.Text.Json;
using OpenRGB.NET;
using Swiveron.Core.Models;
using Swiveron.Core.Services;
using Swiveron.Platform.Shared;

namespace Swiveron.Platform.MacOS;

public sealed class MacOSAudioService : IAudioService
{
    private static readonly string? Tool = FindTool();

    public ServiceCapability Capability { get; } = Tool is not null
        ? ServiceCapability.Supported
        : ServiceCapability.Unsupported("SwitchAudioService was not found. Install it via homebrew or any other trustworthy soruce");
    
    public Task<IReadOnlyList<AudioDevice>> GetOutputDevicesAsync() => ListAsync("output");
    public Task<IReadOnlyList<AudioDevice>> GetInputDevicesAsync() => ListAsync("input");

    public Task SetDefaultOutputAsync(AudioDevice device) => SetDefaultAsync("output", device);
    public Task SetDefaultInputAsync(AudioDevice device) => SetDefaultAsync("input", device);

    public static IReadOnlyList<AudioDevice> ParseDevices(string output)
    {
        var devices = new List<AudioDevice>();

        foreach (string line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            using var document = JsonDocument.Parse(line);
            string name = document.RootElement.GetProperty("name").ToString() ?? "";
            string uid = document.RootElement.GetProperty("uid").ToString() ?? "";

            if (uid.Length == 0)
            {
                continue;
            }

            devices.Add(new AudioDevice { Id = uid, FriendlyName = name});
        }

        return devices;
    }

    private static async Task<IReadOnlyList<AudioDevice>> ListAsync(string type)
    {
        var result = await CommandRunner.RunAsync(Tool!, new[] { "-a", "-t", type, "-f", "json" });

        if (!result.Success)
        {
            throw new InvalidOperationException($"SwitchAudioSource failed: {result.StdErr.Trim()}");
        }

        return ParseDevices(result.StdOut);
    }

    private static async Task SetDefaultAsync(string type, AudioDevice device)
    {
        var result = await CommandRunner.RunAsync(Tool!, new[] { "-t", type, "-u", device.Id });

        if (!result.Success)
        {
            throw new InvalidOperationException($"Could not switch to '{device.FriendlyName}': {(result.StdErr + " " + result.StdOut).Trim()}");
        }
    }

    private static string? FindTool() => new[]
    {
        "/opt/homebrew/bin/SwitchAudioSource",
        "/usr/local/bin/SwitchAudioSource"
    }.FirstOrDefault(File.Exists);
}