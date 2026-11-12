namespace Swiveron.Platform.Shared;

public static class ConfigPaths
{
    public static string GetConfigFolder()
    {
        if (OperatingSystem.IsMacOS())
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return Path.Combine(home, "Library", "Application Support", "Swiveron");
        }

        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        string folderName = OperatingSystem.IsLinux() ? "swiveron" : "Swiveron";
        return Path.Combine(appData, folderName);
    }
}