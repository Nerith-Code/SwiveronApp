using Swiveron.Platform.Shared;

namespace Swiveron.Platform.Tests;

public class CommandRunnerTests
{
    [Fact]
    public async Task RunAsync_CapturesOutputAndExitCode()
    {
        var result = await CommandRunner.RunAsync("dotnet", new[] { "--version" });

        Assert.True(result.Success);
        Assert.False(string.IsNullOrWhiteSpace(result.StdOut));
    }

    [Fact]
    public async Task RunAsync_WhenProgramMissing_Throws()
    {
        await Assert.ThrowsAnyAsync<Exception>(() =>
            CommandRunner.RunAsync("definitely-not-a-real-program", Array.Empty<string>()));
    }
}