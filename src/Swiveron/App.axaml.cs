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
using Swiveron.ViewModels;
using Swiveron.Views;

namespace Swiveron;

public partial class App : Application
{
    private IClassicDesktopStyleApplicationLifetime? _desktop;
    private MainWindow? _window;
    private bool _isQuitting;
    private IpcServer? _ipc;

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

            var services = ServiceRegistration.Build();
            var viewModel = services.GetRequiredService<MainViewModel>();

            _window = new MainWindow { DataContext = viewModel };
            _window.Closing += OnWindowClosing;
            _window.Show();

            _ipc = new IpcServer(
                IpcDefaults.PipeName,
                command => Dispatcher.UIThread.InvokeAsync(() =>  HandleIpcAsync(viewModel, command)));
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
            
            case "switch":
                if (string.IsNullOrWhiteSpace(command.Argument))
                    return "error: usage: switch <profile>";
                return await viewModel.SwitchByNameAsync(command.Argument);

            default:
                return $"error: unknown command '{command.Name}";
        }
    }

    private void OnWindowClosing(object? sender, WindowClosingEventArgs e)
    {
        if (!_isQuitting && e.CloseReason == WindowCloseReason.WindowClosing)
        {
            e.Cancel = true;
            _window?.Hide();
        }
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
    private void OnQuitClicked(object? sender, EventArgs e)
    {
        _isQuitting = true;
        _ipc?.Dispose();
        _desktop?.Shutdown();
    }
}