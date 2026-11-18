using System.Text.Json;
using Swiveron.Core.Models;
using Swiveron.Core.Services;
using Swiveron.Platform.Shared;
using static System.FormattableString;

namespace Swiveron.Platform.Linux;

public sealed record KdeMode(string Id, int Width, int Height, double refreshRate);

public sealed record KdeOutput(string Name, bool Enabled, bool Primary, int X, int Y, int Width, int Height, double RefreshRate, IReadOnlyList<KdeMode> Modes);

public class KdeMonitorService : IMonitorService
{
    public ServiceCapability Capability { get; } = ProgramLookup.IsOnPath("kscreen-doctor")
        ? ServiceCapability.Supported
        : ServiceCapability.Unsupported("kscreen-doctor was not found. It ships with KDe's kscreen / libkscreen package.");

    public async Task<MonitorLayout> GetCurrentLayoutAsync()
    {
        IReadOnlyList<KdeOutput> outputs = await ReadOutputAsync();
        var layout = new MonitorLayout { Name = "Current"};

        foreach (KdeOutput output in outputs)
        {
            layout.Monitors.Add(new MonitorConfig
            {
                MonitorId = output.Name,
                DisplayName = output.Name,
                Enabled = output.Enabled,
                IsPrimary = output.Primary,
                X = output.X,
                Y = output.Y,
                Width = output.Width,
                Height = output.Height,
                RefreshRate = output.RefreshRate
            });
        }

        return layout;
    }

    public async Task ApplyAsync(MonitorLayout layout)
    {
        IReadOnlyList<KdeOutput> current = await ReadOutputAsync();
        IReadOnlyList<string> arguments = BuildArguments(layout, current);

        CommandResult result = await CommandRunner.RunAsync("kscreen-doctor", arguments);

        if (!result.Success)
        {
            throw new InvalidOperationException($"kscreen-doctor failed: {(result.StdErr + " " + result.StdOut).Trim()}");
        }
    }

    public static IReadOnlyList<string> BuildArguments(MonitorLayout target, IReadOnlyList<KdeOutput> current)
    {
        var arguments = new List<string>();
        int enabledCount = 0;

        foreach (MonitorConfig config in target.Monitors)
        {
            KdeOutput? output = current.FirstOrDefault(o => o.Name == config.MonitorId);
            if (output is null)
            {
                continue;
            }

            string prefix = $"output.{output.Name}";

            if (!config.Enabled)
            {
                arguments.Add($"{prefix}.disable");
                continue;
            }

            enabledCount++;
            arguments.Add($"{prefix}.enable");

            KdeMode? mode = FindMode(output, config);
            if (mode is not null)
            {
                arguments.Add($"{prefix}.mode.{mode.Id}");
            }

            arguments.Add(Invariant($"{prefix}.position.{config.X},{config.Y}"));
        }

        if (enabledCount == 0)
        {
            throw new InvalidOperationException("That layout would turn every monitor off, so it was not applied.");
        }

        return arguments;
    }

    public static IReadOnlyList<KdeOutput> ParseOutputs(string json)
    {
        using var document = JsonDocument.Parse(json);
        var outputs = new List<KdeOutput>();

        if (!document.RootElement.TryGetProperty("outputs", out JsonElement outputArray))
        {
            return outputs;
        }

        foreach (JsonElement element in outputArray.EnumerateArray())
        {
            if (element.TryGetProperty("connected", out JsonElement connected) && connected.ValueKind == JsonValueKind.False)
            {
                continue;
            }

            string name = element.TryGetProperty("name", out JsonElement nameValue)
                ? nameValue.GetString() ?? ""
                : "";
            if (name.Length == 0)
            {
                continue;
            }

            var modes = new List<KdeMode>();
            if (element.TryGetProperty("modes", out JsonElement modeArray))
            {
                foreach (JsonElement mode in modeArray.EnumerateArray())
                {
                    (int modewidth, int modeHeight) = ReadSize(mode);
                    modes.Add(new KdeMode(ReadId(mode, "id"), modewidth, modeHeight, ReadDouble(mode, "refreshRate")));
                }
            }

            string currentId = ReadId(element, "currentModeId");
            KdeMode? currentMode = modes.FirstOrDefault(m => m.Id == currentId);
            (int width, int height) = currentMode is not null
                ? (currentMode.Width, currentMode.Height)
                : ReadSize(element);
            
            int x = 0, y = 0;
            if (element.TryGetProperty("pos", out JsonElement pos))
            {
                x = ReadInt(pos, "x");
                y = ReadInt(pos, "y");
            }

            outputs.Add(new KdeOutput(
                Name: name,
                Enabled: element.TryGetProperty("enabled", out JsonElement enabled) && enabled.ValueKind == JsonValueKind.True,
                Primary: element.TryGetProperty("primary", out JsonElement primary) && primary.ValueKind == JsonValueKind.True, 
                X: x, Y: y, Width: width, Height: height,
                RefreshRate: currentMode?.refreshRate ?? 0,
                Modes: modes));
        }

        return outputs;
    }

    private async Task<IReadOnlyList<KdeOutput>> ReadOutputAsync()
    {
        CommandResult result = await CommandRunner.RunAsync("kscreen-doctor", new[] { "-j"});
        if (!result.Success)
        {
            throw new InvalidOperationException($"kscreen-doctor failed: {result.StdErr.Trim()}");
        }

        return ParseOutputs(result.StdOut);
    }

    private static KdeMode? FindMode(KdeOutput output, MonitorConfig config)
    {
        if (config.Width <= 0 || config.Height <= 0)
        {
            return null;
        }

        return output.Modes
            .Where(m => m.Width == config.Width && m.Height == config.Height)
            .OrderBy(m => config.RefreshRate > 0
                ? Math.Abs(m.refreshRate - config.RefreshRate)
                : -m.refreshRate)
            .FirstOrDefault();
    }

    private static (int Width, int Height) ReadSize(JsonElement element) =>
        element.TryGetProperty("size", out JsonElement size)
            ? (ReadInt(size, "width"), ReadInt(size, "height"))
            : (0, 0);
    
    private static string ReadId(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out JsonElement value))
        {
            return "";
        }

        return value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : value.GetRawText();
    }

    private static int ReadInt(JsonElement element, string name) =>
        element.TryGetProperty(name, out JsonElement value) && value.TryGetInt32(out int result) ? result : 0;
    
    private static double ReadDouble(JsonElement element, string name) =>
        element.TryGetProperty(name, out JsonElement value) && value.TryGetDouble(out double result) ? result : 0;
}