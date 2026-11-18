using System.Text.Json;
using Swiveron.Core.Models;
using Swiveron.Core.Services;
using Swiveron.Platform.Shared;
using static System.FormattableString;

namespace Swiveron.Platform.Linux;

public class HyprlandMonitorService : IMonitorService
{
    public ServiceCapability Capability { get; } = BuildCapability();

    public async Task<MonitorLayout> GetCurrentLayoutAsync()
    {
        CommandResult result = await CommandRunner.RunAsync("hyprctl", new[] { "monitors", "all", "-j"});

        if (!result.Success)
        {
            throw new InvalidOperationException($"hyprctl failed: {result.StdErr.Trim()}");
        }

        return ParseLayout(result.StdOut);
    }

    public async Task ApplyAsync(MonitorLayout layout)
    {
        MonitorLayout before = await GetCurrentLayoutAsync();
        IReadOnlyList<string> rules = BuildRules(layout, before);

        try
        {
            foreach (string rule in rules)
            {
                await RunRuleAsync(rule);
            }
        }
        catch
        {
            foreach (string rule in BuildRules(before, before))
            {
                try 
                {
                    await RunRuleAsync(rule);
                }
                catch
                {
                    
                }
            }

            throw;
        }
    }

    public static MonitorLayout ParseLayout(string json)
    {
        using var document = JsonDocument.Parse(json);
        var layout = new MonitorLayout { Name = "Current" };

        foreach (JsonElement monitor in document.RootElement.EnumerateArray())
        {
            string name = monitor.TryGetProperty("name", out JsonElement nameValue)
                ? nameValue.GetString() ?? ""
                : "";
            
            if (name.Length == 0)
            {
                continue;
            }

            string description = monitor.TryGetProperty("description", out JsonElement descriptionValue)
                ? descriptionValue.GetString() ?? name
                : name;

            bool disabled = monitor.TryGetProperty("disabled", out JsonElement disabledValue) && disabledValue.ValueKind == JsonValueKind.True;

            double scale = ReadDouble(monitor, "scale");

            layout.Monitors.Add(new MonitorConfig
            {
                MonitorId = name,
                DisplayName = $"{description} ({name})",
                Enabled = !disabled,
                X = ReadInt(monitor, "x"),
                Y = ReadInt(monitor, "Y"),
                Width = ReadInt(monitor, "width"),
                Height = ReadInt(monitor, "height"),
                RefreshRate = ReadDouble(monitor, "refreshRate"),
                Scale = scale > 0 ? scale : 1.0,
                Rotation = ReadInt(monitor, "transform")
            });
        }
        return layout;
    }

    public static IReadOnlyList<string> BuildRules(MonitorLayout target, MonitorLayout current)
    {
        var enable = new List<string>();
        var disable = new List<string>();

        foreach (MonitorConfig config in target.Monitors)
        {
            if (current.Monitors.All(m => m.MonitorId != config.MonitorId))
            {
                continue;
            }

            if (config.Enabled)
            {
                enable.Add(BuildEnableRule(config));
            }
            else
            {
                disable.Add($"{config.MonitorId},disable");
            }
        }

        if (enable.Count == 0)
        {
            throw new InvalidOperationException($"That layout would turn every monitor off, so it was not applied.");
        }

        enable.AddRange(disable);
        return enable;
    }

    private static string BuildEnableRule(MonitorConfig config)
    {
        string mode = config.Width > 0 && config.Height > 0
            ? Invariant($"{config.Width}x{config.Height}") + (config.RefreshRate > 0 ? Invariant($"@{config.RefreshRate:0.##}") : "")
            : "preferred";
        
        double scale = config.Scale > 0 ? config.Scale : 1.0;
        string rule = Invariant($"{config.MonitorId},{mode},{config.X}x{config.Y},{scale:0.##}");

        if (config.Rotation != 0)
        {
            rule += Invariant($",transform,{config.Rotation}");
        }

        return rule;
    }

    private static async Task RunRuleAsync(string rule)
    {
        CommandResult result = await CommandRunner.RunAsync("hyprctl", new[] { "keyword", "monitor", rule });
        string output = result.StdOut.Trim();

        if (!result.Success || (output.Length > 0 && output != "ok"))
        {
            throw new InvalidOperationException($"Hyprland rejected '{rule}': {(output.Length > 0 ? output : result.StdErr.Trim())}");
        }
    }

    private static ServiceCapability BuildCapability()
    {
        if (!ProgramLookup.IsOnPath("hyprctl"))
        {
            return ServiceCapability.Unsupported("hyorctl was not found.");
        }

        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("HYPRLAND_INSTANCE_SIGNATURE")))
        {
            return ServiceCapability.Unsupported("HYPRLAND_INSTANCE_SIGNATURE is not set, so hyprctl can't find the running Hyprland. " +
            "Start Swiveron from inside your Hyprland session.");
        }

        return ServiceCapability.Supported;
    }

    private static int ReadInt(JsonElement element, string name) =>
        element.TryGetProperty(name, out JsonElement value) && value.TryGetInt32(out int result) ? result : 0;
    
    private static double ReadDouble(JsonElement element, string name) =>
        element.TryGetProperty(name, out JsonElement value) && value.TryGetDouble(out double result) ? result : 0;
}