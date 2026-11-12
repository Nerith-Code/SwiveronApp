namespace Swiveron.Core.Models;

public class AppConfig
{
    public int SchemaVersion { get; set; } = 1;
    public AppSettings Settings { get; set; } = new();
    public List<Profile> Profiles { get; set; } = new();
    public List<MonitorLayout> MonitorLayouts { get; set; } = new();
}