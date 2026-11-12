using System.IO.Pipes;

namespace Swiveron.Core.Ipc;

public sealed class IpcServer : IDisposable
{
    private readonly string _pipeName;
    private readonly Func<IpcCommand, Task<string>> _handler;
    private readonly CancellationTokenSource _cts = new();

    public IpcServer(string pipeName, Func<IpcCommand, Task<string>> handler)
    {
        _pipeName = pipeName;
        _handler = handler;
    }

    public void Start() => _ = Task.Run(() => ListenAsync(_cts.Token));

    public void Dispose() => _cts.Cancel();

    private async Task ListenAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            var pipe = new NamedPipeServerStream(
                _pipeName,
                PipeDirection.InOut,
                NamedPipeServerStream.MaxAllowedServerInstances,
                PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            
            try
            {
                await pipe.WaitForConnectionAsync(ct);
            }
            catch (OperationCanceledException)
            {
                pipe.Dispose();
                return;
            }

            _ = Task.Run(() => HandleClientAsync(pipe, ct));
        }
    }

    private async Task HandleClientAsync(NamedPipeServerStream pipe, CancellationToken ct)
    {
        using(pipe)
        {
            try
            {
                using var reader = new StreamReader(pipe);
                using var writer = new StreamWriter(pipe) { AutoFlush = true };

                using var readTimeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                readTimeout.CancelAfter(TimeSpan.FromSeconds(5));
                string? line = await reader.ReadLineAsync(readTimeout.Token);

                string reply;
                var command = IpcCommand.Parse(line);
                if (command is null)
                {
                    reply = "error: empty command";
                }
                else
                {
                    try
                    {
                        reply = await _handler(command);
                    }
                    catch(Exception ex)
                    {
                        reply = $"error: {ex.Message}";
                    }
                }

                await writer.WriteLineAsync(reply.ReplaceLineEndings(" | "));
            }

            catch (OperationCanceledException) {}
            catch (IOException) {}
        }
    }
}