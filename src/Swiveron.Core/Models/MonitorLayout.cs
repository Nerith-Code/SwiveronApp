namespace Swiveron.Core.Models;

public class MonitorLayout
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public List<MonitorConfig> Monitors { get; set; } = new();
}