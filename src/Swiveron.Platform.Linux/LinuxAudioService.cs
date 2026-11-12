using System.Text.Json;
using Swiveron.Core.Models;
using Swiveron.Core.Services;
using Swiveron.Platform.Shared;

namespace Swiveron.Platform.Linux;

public class LinuxAudioService : IAudioService
{
    public ServiceCapability Capability { get; } = IsOnPath("pactl")
        ? ServiceCapability.Supported
        : ServiceCapability.Unsupported(
            "pactl was not found. Installit (package libpulse on Arch, 'pulseaudio-utils' on Debian/Ubuntu).");

    public Task<IReadOnlyList<AudioDevice>> GetOutputDevicesAsync() => ListAsync("sinks");
    public Task<IReadOnlyList<AudioDevice>> GetInputDevicesAsync() => ListAsync("sources");

    public Task SetDefaultOutputAsync(AudioDevice device) => SetDefaultAsync("set-default-sink", device);
    public Task SetDefaultInputAsync(AudioDevice device) => SetDefaultAsync("set-default-source", device);

    public static IReadOnlyList<AudioDevice> ParseDevices(string json)
    {
        using var document = JsonDocument.Parse(json);
        var devices = new List<AudioDevice>();

        foreach (JsonElement element in document.RootElement.EnumerateArray())
        {
            string name = element.GetProperty("name").GetString() ?? "";

            if (name.Length == 0 || name.EndsWith(".monitor", StringComparison.Ordinal))
                continue;
            
            string description = element.TryGetProperty("description", out JsonElement value)
                ? value.GetString() ?? name
                : name;
            
            devices.Add(new AudioDevice { Id = name, FriendlyName = description});
        }

        return devices;
    }

    private static async Task<IReadOnlyList<AudioDevice>> ListAsync(string kind)
    {
        var result = await CommandRunner.RunAsync("pactl", new[] { "--format=json", "list", kind});

        if (!result.Success)
            throw new InvalidOperationException($"pactl failed: {result.StdErr.Trim()}");
        
        return ParseDevices(result.StdOut);        
    }

    private static async Task SetDefaultAsync(string command, AudioDevice device)
    {
        var result = await CommandRunner.RunAsync("paclt", new[] { command, device.Id});

        if (!result.Success)
            throw new InvalidOperationException(
                $"Could not switch to '{device.FriendlyName}': {result.StdErr.Trim()}");
    }

    private static bool IsOnPath(string program) =>
        (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Any(directory => File.Exists(Path.Combine(directory, program)));
}