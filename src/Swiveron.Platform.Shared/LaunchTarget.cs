namespace Swiveron.Platform.Shared;

public static class LaunchTarget
{
    public static bool IsUrl(string path) =>
        path.Contains("://", StringComparison.Ordinal)
        && Uri.TryCreate(path, UriKind.Absolute, out Uri? uri)
        && uri.Scheme != Uri.UriSchemeFile;
}