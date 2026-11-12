namespace Swiveron.Core.Ipc;

public static class IpcDefaults
{
    // Username inclusion
    public static string PipeName => $"swiveron-{Environment.UserName}";
}

public record IpcCommand(string Name, string? Argument = null)
{
    public string Serialize() => Argument is null ? Name : $"{Name} {Argument}";

    public static IpcCommand? Parse(string? line)
    {
        if (string.IsNullOrWhiteSpace(line))
            return null;
        
        string[] parts = line.Trim().Split(' ', 2, StringSplitOptions.TrimEntries);
        return new IpcCommand(parts[0].ToLowerInvariant(), parts.Length > 1 ? parts[1] : null);
    }
}