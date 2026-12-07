using System.Text.Json.Serialization;

namespace Swiveron.Core.Models;

[JsonConverter(typeof(JsonStringEnumConverter<ThemeMode>))]
public enum ThemeMode
{
    System,
    Light,
    Dark
}

public class AppSettings
{
    public ThemeMode Theme { get; set; } = ThemeMode.Dark;
    public bool StartInTray { get; set; } = false;
    public bool CloseToTray { get; set;} = true;
    public bool CheckForUpdates { get; set; } = true;
    public bool HasCompletedSetup { get; set; } = false;
}