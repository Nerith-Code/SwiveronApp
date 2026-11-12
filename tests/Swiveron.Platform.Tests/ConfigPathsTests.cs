using Swiveron.Platform.Shared;

namespace Swiveron.Platform.Tests;

public class ConfigPathsTests
{
    [Fact]
    public void GetConfigFolder_EndsWithSwiveron()
    {
        string folder = ConfigPaths.GetConfigFolder();

        string lastSegment = Path.GetFileName(folder);

        Assert.Equal("swiveron", lastSegment, ignoreCase: true);
    }

    [Fact]
    public void GetConfigFolder_IsAbsolutePath()
    {
        string folder = ConfigPaths.GetConfigFolder();

        Assert.True(Path.IsPathRooted(folder));
    }
}