namespace Swiveron.Core.Models;

public class AppEntry
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Path { get; set; } = "";
    public string Arguments { get; set; } = "";
    public string? WorkingDirectory { get; set; }
    public int DelayMs { get; set; } = 0;
    public bool Enabled { get; set; } = true;
    public bool StartMinimized { get; set; } = false;
}