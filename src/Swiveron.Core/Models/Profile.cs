namespace Swiveron.Core.Models;

public class Profile
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string? Color { get; set; }          // hex like "#00E5FF", for the profile chip
    public string? Hotkey { get; set; }         // e.g. "Ctrl+Alt+1"

    public List<AppEntry> Apps { get; set; } = new();
    public List<string> CloseProcesses { get; set; } = new();

    public AudioDevice? AudioOutput { get; set; }
    public AudioDevice? AudioInput { get; set; }
    public Guid? MonitorLayoutId { get; set; }
    public string? RgbProfileName { get; set; }
}