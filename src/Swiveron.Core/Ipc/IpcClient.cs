using System.Diagnostics.CodeAnalysis;
using System.IO.Pipes;

namespace Swiveron.Core.Ipc;

public static class IpcClient
{
    // Returns the reply, null if no one is listening
    public static async Task<string?> TrySendAsync(
        string pipeName, IpcCommand command, int connectTimeoutMs = 500)
    {
        var pipe = new NamedPipeClientStream(
            ".", pipeName, PipeDirection.InOut,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        
        try
        {
            await pipe.ConnectAsync(connectTimeoutMs);
        }
        catch (TimeoutException)
        {
            pipe.Dispose();
            return null;
        }

        using (pipe)
        using (var reader = new StreamReader(pipe))
        using (var writer = new StreamWriter(pipe) { AutoFlush = true})
        {
            await writer.WriteLineAsync(command.Serialize());
            return await reader.ReadLineAsync();
        }
    }
}