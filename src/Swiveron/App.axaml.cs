using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using Swiveron.Composition;
using Swiveron.Core.Ipc;
using Swiveron.Core.Services;
using Swiveron.ViewModels;
using Swiveron.Views;

namespace Swiveron;

public partial class App : Application
{
    private IClassicDesktopStyleApplicationLifetime? _desktop;
    private MainWindow? _window;
    private bool _isQuitting;
    private IpcServer? _ipc;
    private IServiceProvider? _services;
    private MainViewModel? _viewModel;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            _desktop = desktop;
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            _services = ServiceRegistration.Build();
            var viewModel = _services.GetRequiredService<MainViewModel>();

            viewModel.RegisterHotkeys();

            ThemeHelper.Apply(viewModel.Settings.Theme);

            _window = new MainWindow { DataContext = viewModel };
            _window.Closing += OnWindowClosing;

            _viewModel = viewModel;
            
            bool trayLaunch = desktop.Args is { } args && Array.IndexOf(args, "--tray") >= 0;
            if (!(trayLaunch && viewModel.Settings.StartInTray))
                _window.Show();

            _ipc = new IpcServer(
                IpcDefaults.PipeName,
                command => Dispatcher.UIThread.InvokeAsync(() =>  HandleIpcAsync(viewModel, command)));
            _ipc.Start();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private async Task<string> HandleIpcAsync(MainViewModel viewModel, IpcCommand command)
    {
        switch (command.Name)
        {
            case "show":
                ShowWindow();
                return "ok";
            
            case "list":
                return string.Join(", ", viewModel.Profiles.Select(p => p.Name));
            case "capture-monitors":
                if (string.IsNullOrWhiteSpace(command.Argument))
                    return "error: usage: capture-monitors <name>";
                return await viewModel.CaptureMonitorLayoutAsync(command.Argument);
            case "rgb-profiles":
            {
                var rgb = _services!.GetRequiredService<IRgbService>();
                return string.Join(", ", await rgb.GetProfileNamesAsync());
            }
            case "switch":
                if (string.IsNullOrWhiteSpace(command.Argument))
                    return "error: usage: switch <profile>";
                return await viewModel.SwitchByNameAsync(command.Argument);
            case "ping":
                return "ok";
            case "startup":
            {
                var startup = _services!.GetRequiredService<IStartupService>();
                switch (command.Argument)
                {
                    case "on":
                        await startup.SetEnabledAsync(true);
                        return "ok";
                    case "off":
                        await startup.SetEnabledAsync(false);
                        return "ok";
                    default:
                        return await startup.IsEnabledAsync() ? "enabled" : "disabled";  
                }
            }

            default:
                return $"error: unknown command '{command.Name}'";
        }
    }

    private void OnWindowClosing(object? sender, WindowClosingEventArgs e)
    {
        if (!_isQuitting && e.CloseReason == WindowCloseReason.WindowClosing)
        {
            if (_viewModel?.Settings.CloseToTray != false)
            {
                e.Cancel = true;
                _viewModel?.SaveNow();
                _window?.Hide();
                return;
            }

            Quit();
            return;
        }
        _viewModel?.SaveNow();
    }

    private void Quit()
    {
        if (_isQuitting) return;
        _isQuitting = true;
        _viewModel?.SaveNow();
        _ipc?.Dispose();
        _desktop?.Shutdown();
    }

    private void ShowWindow()
    {
        if (_window is null) return;

        _window.Show();
        if (_window.WindowState == WindowState.Minimized)
            _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    private void OnTrayClicked(object? sender, EventArgs e) => ShowWindow();
    private void OnOpenClicked(object? sender, EventArgs e) => ShowWindow();
    private void OnQuitClicked(object? sender, EventArgs e) => Quit();
}