namespace Swiveron.Core.Models;

public class MonitorConfig
{
    public string MonitorId { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public bool Enabled { get; set; } = true;
    public bool IsPrimary { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public double RefreshRate { get; set; }
    public double Scale { get; set; } = 1.0;
    public int Rotation { get; set; }
}