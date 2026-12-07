using System.ComponentModel;
using System.Diagnostics;
using Swiveron.Core.Services;

namespace Swiveron.Platform.Shared;

public class ProcessCloser : IProcessCloser
{
    private static readonly TimeSpan GracePeriod = TimeSpan.FromSeconds(3);

    public async Task<int> CloseAsync(string processName)
    {
        string name = processName.Trim();
        if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            name = name[..^4];
        }

        if (name.Length == 0)
        {
            throw new ArgumentException("This process name is empty.", nameof(processName));
        }

        Process[] found = Process.GetProcessesByName(name);
        try
        {
            var targets = found.Where(p => p.Id != Environment.ProcessId).ToList();
            if (targets.Count == 0)
            {
                return 0;
            }

            foreach (Process process in targets)
            {
                await AskToCloseAsync(process);
            }

            using var timeout = new CancellationTokenSource(GracePeriod);
            try
            {
                await Task.WhenAll(targets.Select(p => p.WaitForExitAsync(timeout.Token)));
            }
            catch (OperationCanceledException)
            {
                
            }

            foreach (Process process in targets.Where(p => !p.HasExited))
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch (InvalidOperationException)
                {
                    
                }
            }

            return targets.Count;
        }
        catch (Win32Exception ex)
        {
            throw new InvalidOperationException($"Not allowed to close '{name}'. If it runs as admin/sudo, Swiveron must too.", ex);
        }
        finally
        {
            foreach (Process process in found)
            {
                process.Dispose();
            }
        }
    }

    private async Task AskToCloseAsync(Process process)
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                process.CloseMainWindow();
            }
            else
            {
                await CommandRunner.RunAsync("kill", new[] { "-TERM", process.Id.ToString() });
            }
        }
        catch (Win32Exception)
        {
            
        }
        catch (InvalidOperationException)
        {
            
        }
    }
}