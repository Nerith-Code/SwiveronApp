using Avalonia;
using System;
using Swiveron.Core.Ipc;

namespace Swiveron;

sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static int Main(string[] args)
    {
        bool trayLaunch = Array.IndexOf(args, "--tray") >= 0;
        
        string? existing = IpcClient
            .TrySendAsync(IpcDefaults.PipeName, new IpcCommand(trayLaunch ? "ping" : "show"))
            .GetAwaiter().GetResult();
        if (existing is not null)
            return 0;
        
        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    private static int RunCommandLine(string[] args)
    {
        var command = IpcCommand.Parse(string.Join(' ', args));
        if (command is null)
            return 2;
        
        string? reply = IpcClient
            .TrySendAsync(IpcDefaults.PipeName, command)
            .GetAwaiter().GetResult();
        
        if (reply is null)
        {
            Console.Error.WriteLine("Swiveron is not running.");
            return 1;
        }

        Console.WriteLine(reply);
        return reply.StartsWith("error") ? 1 : 0;
    }

    // Avalonia configuration, don't remove; also used by visual designer. Some code i dont understand
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}
