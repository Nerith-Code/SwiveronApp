using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Swiveron.Core.Models;
using Swiveron.Core.Services;

namespace Swiveron.ViewModels;

public partial class SettingsViewModel : ViewModelBase
{
    private readonly AppSettings _settings;
    private readonly IStartupService _startup;
    private readonly Action _save;
    private bool _loadingStartup;

    public SettingsViewModel(AppSettings settings, IStartupService startup, Action save)
    {
        _settings = settings;
        _startup = startup;
        _save = save;
    }

    public IReadOnlyList<ThemeMode> ThemeModes { get; } = Enum.GetValues<ThemeMode>();

    public ThemeMode Theme
    {
        get => _settings.Theme;
        set
        {
            if (!SetProperty(_settings.Theme, value, _settings, (s, v) => s.Theme = v)) return;
            ThemeHelper.Apply(value);
            _save();
        }
    }

    public bool StartInTray
    {
        get => _settings.StartInTray;
        set { if (SetProperty(_settings.StartInTray, value, _settings, (s, v) => s.StartInTray = v)) _save(); }
    }

    public bool CloseToTray
    {
        get => _settings.CloseToTray;
        set { if (SetProperty(_settings.CloseToTray, value, _settings, (s, v) => s.CloseToTray = v)) _save(); }
    }

    [ObservableProperty]
    private bool _runAtStartup;

    [ObservableProperty]
    private bool _startupSupported = true;

    [ObservableProperty]
    private string? _startupNote;

    public async Task LoadAsync()
    {
        var capability = _startup.Capability;
        StartupSupported = capability.IsSupported;
        StartupNote = capability.Reason;
        if (!capability.IsSupported) return;

        _loadingStartup = true;
        try { RunAtStartup = await _startup.IsEnabledAsync(); }
        catch (Exception ex) { StartupNote = $"Couldn't read startup setting: {ex.Message}"; }
        finally { _loadingStartup = false; }
    }

    partial void OnRunAtStartupChanged(bool value)
    {
        if (_loadingStartup) return;
        _ = ApplyStartupAsync(value);
    }

    private async Task ApplyStartupAsync(bool value)
    {
        try
        {
            await _startup.SetEnabledAsync(value);
            StartupNote = null;
        }
        catch (Exception ex)
        {
            _loadingStartup = true;
            RunAtStartup = !value;
            _loadingStartup = false;
            StartupNote = $"Couldn't change startup setting: {ex.Message}";
        }
    }
}