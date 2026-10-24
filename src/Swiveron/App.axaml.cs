using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using Swiveron.Composition;
using Swiveron.ViewModels;
using Swiveron.Views;

namespace Swiveron;

public partial class App : Application
{
    private IClassicDesktopStyleApplicationLifetime? _desktop;
    private MainWindow? _window;
    private bool _isQuitting;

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

            _window = new MainWindow
            {
                DataContext = services.GetRequiredService<MainViewModel>()
            };
            _window.Closing += OnWindowClosing;
            _window.Show();
        }

        base.OnFrameworkInitializationCompleted();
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
        _desktop?.Shutdown();
    }
}