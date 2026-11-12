using Swiveron.Platform.Linux;
using Swiveron.Platform.Windows;

namespace Swiveron.Platform.Tests;

public class StartupTests : IDisposable
{
    private readonly string _folder =
        Path.Combine(Path.GetTempPath(), "swiveron-startup-" + Guid.NewGuid());

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void BuildRunCommand_QuotesPathAndAddsTrayFlag() =>
        Assert.Equal(
            "\"C:\\Program Files\\Swiveron\\Swiveron.exe\" --tray",
            WindowsStartupEntry.BuildRunCommand(@"C:\Program Files\Swiveron\Swiveron.exe"));

    [Fact]
    public void IsApproved_MissingValue_CountsAsEnabled() =>
        Assert.True(WindowsStartupEntry.IsApproved(null));

    [Fact]
    public void IsApproved_RecognisesTaskManagerFlags()
    {
        Assert.True(WindowsStartupEntry.IsApproved(WindowsStartupEntry.EnabledMarker));

        var alsoEnabled = new byte[12];
        alsoEnabled[0] = 0x06;
        Assert.True(WindowsStartupEntry.IsApproved(alsoEnabled));

        var disabled = new byte[12];
        disabled[0] = 0x03;
        Assert.False(WindowsStartupEntry.IsApproved(disabled));
    }

    [Fact]
    public async Task Linux_SetEnabled_WritesEntryAndReadsItBack()
    {
        var service = new LinuxStartupService(_folder, "/opt/swiveron/Swiveron");
        Assert.False(await service.IsEnabledAsync());

        await service.SetEnabledAsync(true);

        Assert.True(await service.IsEnabledAsync());
        string content = await File.ReadAllTextAsync(Path.Combine(_folder, "swiveron.desktop"));
        Assert.Contains("Exec=\"/opt/swiveron/Swiveron\" --tray", content);

        await service.SetEnabledAsync(false);
        Assert.False(await service.IsEnabledAsync());
    }

    [Theory]
    [InlineData("Hidden=true")]
    [InlineData("X-GNOME-Autostart-enabled=false")]
    public void Linux_IsEnabledInEntry_FalseWhenDisabledByDesktop(string line) =>
        Assert.False(LinuxStartupService.IsEnabledInEntry("[Desktop Entry]\nName=Swiveron\n" + line + "\n"));

    [Fact]
    public void Linux_BuildDesktopEntry_RejectsRiskyPaths() =>
        Assert.Throws<NotSupportedException>(() => LinuxStartupService.BuildDesktopEntry("/opt/my$app/Swiveron"));
}