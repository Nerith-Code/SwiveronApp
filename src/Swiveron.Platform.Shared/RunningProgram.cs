namespace Swiveron.Platform.Shared;

public static class RunningProgram
{
    public static string GetPath()
    {
        string? path = Environment.ProcessPath;

        if (string.IsNullOrEmpty(path))
            throw new InvalidOperationException("Could not determine the path of the running program");
        
        if (string.Equals(Path.GetFileNameWithoutExtension(path), "dotnet", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                "Swiveron is running through the dotnet host. Start the Swiveron executable directly to change autostart.");
        return path;
    }
}