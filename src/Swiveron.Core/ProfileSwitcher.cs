using Swiveron.Core.Models;
using Swiveron.Core.Services;

namespace Swiveron.Core;

public class SwitchResult
{
    public List<string> Errors { get; } = new();
    public bool Success => Errors.Count == 0;
}

public class ProfileSwitcher
{
    private readonly IProcessLauncher _launcher;
    private readonly IAudioService _audio;
    private readonly IMonitorService _monitors;
    private readonly IRgbService _rgb;
    private readonly IProcessCloser _closer;

    public ProfileSwitcher(
        IProcessLauncher launcher,
        IProcessCloser closer,
        IAudioService audio,
        IMonitorService monitors,
        IRgbService rgb)
    {
        _launcher = launcher;
        _audio = audio;
        _closer = closer;
        _monitors = monitors;
        _rgb = rgb;
    }

    public async Task<SwitchResult> SwitchToAsync(
        Profile profile,
        IReadOnlyList<MonitorLayout> layouts,
        CancellationToken ct = default)
    {
        var result = new SwitchResult();

        await RunStepAsync(result, "Monitors", async () =>
        {
            if (profile.MonitorLayoutId is not Guid layoutId || !_monitors.Capability.IsSupported)
                return;

            var layout = layouts.FirstOrDefault(l => l.Id == layoutId)
                ?? throw new InvalidOperationException("The saved monitor layout no longer exists.");

            await _monitors.ApplyAsync(layout);
        });

        await RunStepAsync(result, "Audio output", async () =>
        {
            if (profile.AudioOutput is { } output && _audio.Capability.IsSupported)
                await _audio.SetDefaultOutputAsync(output);
        });

        await RunStepAsync(result, "Audio input", async () =>
        {
            if (profile.AudioInput is { } input && _audio.Capability.IsSupported)
                await _audio.SetDefaultInputAsync(input);
        });

        await RunStepAsync(result, "RGB", async () =>
        {
            if (!string.IsNullOrEmpty(profile.RgbProfileName) && _rgb.Capability.IsSupported)
                await _rgb.ApplyProfileAsync(profile.RgbProfileName);
        });

        foreach (string name in profile.CloseProcesses.Where(n => !string.IsNullOrWhiteSpace(n)))
        {
            await RunStepAsync(result, $"Close '{name}'", () => _closer.CloseAsync(name));
        }

        foreach (var app in profile.Apps.Where(a => a.Enabled))
        {
            if (app.DelayMs > 0)
                await Task.Delay(app.DelayMs, ct);

            await RunStepAsync(result, $"App '{app.Name}'", () => _launcher.LaunchAsync(app));
        }

        return result;
    }

    private static async Task RunStepAsync(SwitchResult result, string name, Func<Task> step)
    {
        try
        {
            await step();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            result.Errors.Add($"{name}: {ex.Message}");
        }
    }
}