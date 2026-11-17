using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Swiveron.Core;
using Swiveron.Core.Config;
using Swiveron.Core.Hotkeys;
using Swiveron.Core.Models;
using Swiveron.Core.Services;

namespace Swiveron.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly ConfigStore _store;
    private readonly ProfileSwitcher _switcher;
    private readonly AppConfig _config;
    private readonly IHotkeyService _hotkeys;
    private readonly IMonitorService _monitors;
    private readonly List<IDisposable> _hotkeyRegistrations = new();

    public ObservableCollection<ProfileViewModel> Profiles { get; } = new();

    // Observable properties
    
    [ObservableProperty]
    private string _status = "Ready";

    public MainViewModel(ConfigStore store, ProfileSwitcher switcher, IHotkeyService hotkeys, IMonitorService monitors)
    {
        _store = store;
        _switcher = switcher;
        _hotkeys = hotkeys;
        _monitors = monitors;
        _config = _store.Load();

        foreach (var profile in _config.Profiles)
            Profiles.Add(new ProfileViewModel(profile, ActivateProfileAsync));
    }

    private async Task ActivateProfileAsync(Profile profile) => await RunSwitchAsync(profile);

    private async Task<SwitchResult> RunSwitchAsync(Profile profile)
    {
        Status = $"Switching to {profile.Name}...";

        var result = await _switcher.SwitchToAsync(profile, _config.MonitorLayouts);

        Status = result.Success
            ? $"Switched to {profile.Name}"
            : string.Join(Environment.NewLine, result.Errors);

        return result;
    }

    public async Task<string> SwitchByNameAsync(string name)
    {
        var match = Profiles.FirstOrDefault(p =>
            string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));

        if (match is null)
            return $"error: no profile named '{name}'";

        var result = await RunSwitchAsync(match.Profile);
        return result.Success ? "ok" : "error: " + string.Join("; ", result.Errors);
    }

    public AppSettings Settings => _config.Settings;

    public void RegisterHotkeys()
    {
        foreach (var registration in _hotkeyRegistrations)
        {
            registration.Dispose();
        }
        _hotkeyRegistrations.Clear();

        if (!_hotkeys.Capability.IsSupported)
        {
            return;
        }

        var errors = new List<string>();
        foreach (var vm in Profiles.Where(p => !string.IsNullOrWhiteSpace(p.Profile.Hotkey)))
        {
            try
            {
                _hotkeyRegistrations.Add(_hotkeys.Register(vm.Profile.Hotkey!, () =>
                    _ = Dispatcher.UIThread.InvokeAsync(() => ActivateProfileAsync(vm.Profile))));
            }
            catch (Exception ex)
            {
                errors.Add($"{vm.Name}: {ex.Message}");
            }
        }

        if (errors.Count > 0)
        {
            Status = string.Join(Environment.NewLine, errors);
        }
    }

    // Temporary:
    public async Task<string> CaptureMonitorLayoutAsync(string name)
    {
        MonitorLayout layout = await _monitors.GetCurrentLayoutAsync();
        layout.Name = name;
        _config.MonitorLayouts.Add(layout);
        _store.Save(_config);

        string message = $"saved '{name}' ({layout.Monitors.Count} monitor(s)), id {layout.Id}";
        Status = message;
        return "ok: " + message;
    }

    [RelayCommand]
    private void AddTestProfile()
    {
        var profile = new Profile { Name = $"Test {Profiles.Count + 1}" };
        profile.Apps.Add(new AppEntry
        {
            Name = "Test app",
            Path = OperatingSystem.IsWindows() ? "notepad.exe" : "dolphin"
        });

        _config.Profiles.Add(profile);
        _store.Save(_config);
        Profiles.Add(new ProfileViewModel(profile, ActivateProfileAsync));
    }
}
