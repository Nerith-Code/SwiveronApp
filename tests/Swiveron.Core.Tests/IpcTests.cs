using Swiveron.Core.Ipc;

namespace Swiveron.Core.Tests;

public class IpcTests
{
    [Fact]
    public void Parse_SplitsNameAndArgument()
    {
        var command = IpcCommand.Parse("SWITCH  My Profile");

        Assert.Equal("switch", command!.Name);
        Assert.Equal("My Profile", command.Argument);
    }

    [Fact]
    public void Parse_EmptyLine_ReturnsNull() => Assert.Null(IpcCommand.Parse("   "));

    [Fact]
    public async Task Client_ReceivesServerReply()
    {
        string pipe = "swiveron-test-" + Guid.NewGuid();
        using var server = new IpcServer(pipe, cmd => Task.FromResult($"got {cmd.Name}/{cmd.Argument}"));
        server.Start();

        string? reply = await IpcClient.TrySendAsync(pipe, new IpcCommand("switch", "Gaming"), 3000);

        Assert.Equal("got switch/Gaming", reply);
    }

    [Fact]
    public async Task Client_WhenNoServer_ReturnsNull()
    {
        string? reply = await IpcClient.TrySendAsync(
            "swiveron-test-" + Guid.NewGuid(), new IpcCommand("show"), 200);

        Assert.Null(reply);
    }
}