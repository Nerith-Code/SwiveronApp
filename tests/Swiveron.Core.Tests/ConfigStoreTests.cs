using Swiveron.Core.Config;
using Swiveron.Core.Models;

namespace Swiveron.Core.Tests;

public class ConfigStoreTests : IDisposable
{
    private readonly string _folder =
        Path.Combine(Path.GetTempPath(), "swiveron-tests-" + Guid.NewGuid());

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void Load_WhenFileMissing_ReturnsEmptyConfig()
    {
        var store = new ConfigStore(_folder);

        var config = store.Load();

        Assert.Empty(config.Profiles);
    }

    [Fact]
    public void SaveThenLoad_KeepsProfilesAndSettings()
    {
        var store = new ConfigStore(_folder);
        var config = new AppConfig();
        config.Settings.Theme = ThemeMode.Light;
        config.Profiles.Add(new Profile
        {
            Name = "Gaming",
            AudioOutput = new AudioDevice { Id = "dev1", FriendlyName = "Headset" },
            Apps = { new AppEntry { Name = "Discord", Path = "discord.exe" } }
        });

        store.Save(config);
        var loaded = new ConfigStore(_folder).Load();

        Assert.Equal(ThemeMode.Light, loaded.Settings.Theme);
        var profile = Assert.Single(loaded.Profiles);
        Assert.Equal("Gaming", profile.Name);
        Assert.Equal("Headset", profile.AudioOutput?.FriendlyName);
        Assert.Equal("Discord", Assert.Single(profile.Apps).Name);
    }

    [Fact]
    public void Load_WhenJsonIsCorrupt_BacksUpFileAndReturnsEmptyConfig()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "config.json"), "{ this is not json");

        var config = new ConfigStore(_folder).Load();

        Assert.Empty(config.Profiles);
        Assert.True(File.Exists(Path.Combine(_folder, "config.json.bak")));
    }
}