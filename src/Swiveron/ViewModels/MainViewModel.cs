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
    private readonly IAudioService _audio;
    private readonly IHotkeyService _hotkey;
    private readonly IRgbService _rgb;
    private readonly List<IDisposable> _hotkeyRegistrations = new();
    private CancellationTokenSource? _saveCts;

    public ObservableCollection<ProfileViewModel> Profiles { get; } = new();
    public SettingsViewModel SettingsPage { get; }

    public bool HasProfiles => Profiles.Count > 0;

    public AppSettings Settings => _config.Settings;

    // Observable properties
    
    [ObservableProperty]
    private string _status = "Ready";

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _isSettingsOpen;

    [ObservableProperty]
    private bool _isWelcomeOpen;

    public MainViewModel(
        ConfigStore store, 
        ProfileSwitcher switcher, 
        IHotkeyService hotkeys, 
        IMonitorService monitors, 
        IAudioService audio,
        IStartupService startup,
        IHotkeyService hotkey,
        IRgbService rgb)
    {
        _store = store;
        _switcher = switcher;
        _hotkeys = hotkeys;
        _monitors = monitors;
        _audio = audio;
        _hotkey = hotkey;
        _rgb = rgb;
        _config = _store.Load();

        SettingsPage = new SettingsViewModel(_config.Settings, startup, RequestSave);
        Profiles.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasProfiles));

        foreach (var profile in _config.Profiles)
            Profiles.Add(CreateViewModel(profile));
        
        IsWelcomeOpen = !_config.Settings.HasCompletedSetup && _config.Profiles.Count == 0;
        if (IsWelcomeOpen)
        {
            _ = SettingsPage.LoadAsync();
        }
    }

    partial void OnIsBusyChanged(bool value)
    {
        foreach (var profile in Profiles)
        {
            profile.CanApply = !value;
        }
    }

    private async void RequestSave()
    {
        _saveCts?.Cancel();
        _saveCts = new CancellationTokenSource();
        var token = _saveCts.Token;

        try
        {
            await Task.Delay(500, token);
            _store.Save(_config);
        }
        catch (OperationCanceledException)
        {
            
        }
        catch (Exception ex)
        {
            Status = $"Could not save profiles: {ex.Message}";
        }
    }

    public void SaveNow()
    {
        _saveCts?.Cancel();
        _store.Save(_config);
    }

    private ProfileViewModel CreateViewModel(Profile profile)
    {
        var vm = new ProfileViewModel(
            profile, 
            ActivateProfileAsync, 
            ToggleExpanded, 
            QueueSave,
            RegisterHotkeys,
            DeleteProfile,
            CaptureLayoutForAsync,
            IsHotkeyTaken)
        {
            CanApply = !IsBusy
        };

        vm.SetMonitorLayouts(_config.MonitorLayouts);

        var capability = _monitors.Capability;
        if (!capability.IsSupported)
        {
            vm.SetMonitorsUnavailable(capability.Reason);
        }

        return vm;
    }

    private void ToggleExpanded(ProfileViewModel target)
    {
        bool open = !target.IsExpanded;

        target.IsExpanded = open;
        if (open)
        {
            _ = RefreshAudioAsync();
            _ = RefreshRgbAsync();
        }

        foreach (var profile in Profiles)
        {
            profile.IsExpanded = false;
        }

        target.IsExpanded = open;
    }

    public async Task RefreshAudioAsync()
    {
        try
        {
            var capability = _audio.Capability;
            if (!capability.IsSupported)
            {
                foreach (var p in Profiles) p.SetAudioUnavailable(capability.Reason);
                return;
            }

            var outputs = await _audio.GetOutputDevicesAsync();
            var inputs = await _audio.GetInputDevicesAsync();
            foreach (var p in Profiles) p.SetAudioDevices(outputs, inputs);
        }
        catch (Exception ex)
        {
            Status = $"Couldn't list audio devices: {ex.Message}";
        }
    }

    public async Task RefreshRgbAsync()
    {
        var capability = _rgb.Capability;
        if (!capability.IsSupported)
        {
            foreach (var p in Profiles) p.SetRgbUnavailable(capability.Reason);
            return;
        }

        try
        {
            var names = (await _rgb.GetProfileNamesAsync()).ToList();
            foreach (var p in Profiles) p.SetRgbProfiles(names);
        }
        catch (Exception)
        {
            foreach (var p in Profiles)
            {
                p.SetRgbUnreachable("Couldn't reach OpenRGB. Start it and turn its SDK on for it to work.");
            }
        }
    }

    private async Task CaptureLayoutForAsync(ProfileViewModel target)
    {
        try
        {
            MonitorLayout layout = await _monitors.GetCurrentLayoutAsync();

            string baseName = $"{target.Name} layout";
            string name = baseName;
            int number = 2;
            while (_config.MonitorLayouts.Any(l => string.Equals(l.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                name = $"{baseName} {number++}";
            }

            layout.Name = name;
            _config.MonitorLayouts.Add(layout);

            foreach (var p in Profiles)
            {
                p.SetMonitorLayouts(_config.MonitorLayouts);
            }

            target.SelectedMonitorLayout = target.MonitorChoices.First(c => c.Id == layout.Id);
            Status = $"Captured '{name}' ({layout.Monitors.Count} monitor(s))";
        }
        catch (Exception ex)
        {
            Status = $"Couldn't capture monitor layout: {ex.Message}";
        }
    }

    private bool IsHotkeyTaken(ProfileViewModel asker, string hotkey) =>
        Profiles.Any(p => p != asker && string.Equals(p.Profile.Hotkey, hotkey, StringComparison.OrdinalIgnoreCase));

    private async Task ActivateProfileAsync(Profile profile) => await RunSwitchAsync(profile);

    private void QueueSave(Profile _) => RequestSave(); 

    public bool ShowProfiles => !IsSettingsOpen && !IsWelcomeOpen;

    partial void OnIsWelcomeOpenChanged(bool value) => OnPropertyChanged(nameof(ShowProfiles));
    partial void OnIsSettingsOpenChanged(bool value) => OnPropertyChanged(nameof(ShowProfiles));

    private async Task<SwitchResult> RunSwitchAsync(Profile profile)
    {
        if (IsBusy)
        {
            var busy = new SwitchResult();
            busy.Errors.Add("A switch is already in progress!");
            return busy;
        }

        IsBusy = true;
        Status = $"Switching to {profile.Name}...";
        
        try
        {
            var result = await _switcher.SwitchToAsync(profile, _config.MonitorLayouts);

            Status = result.Success
                ? $"Switched to {profile.Name}"
                : string.Join(Environment.NewLine, result.Errors);

            return result;
        }
        finally
        {
            IsBusy = false;
        }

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

    [RelayCommand]
    private void NewProfile()
    {
        string name = "New Profile";
        int number = 2;
        while (Profiles.Any(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            name = $"New profile {number++}";
        }

        var profile = new Profile { Name = name };
        _config.Profiles.Add(profile);
        _store.Save(_config);

        var viewModel = CreateViewModel(profile);
        Profiles.Add(viewModel);
        ToggleExpanded(viewModel);
    }

    [RelayCommand]
    private async Task OpenSettings()
    {
        IsSettingsOpen = !IsSettingsOpen;
        if (IsSettingsOpen) await SettingsPage.LoadAsync();
    }

    [RelayCommand]
    private void CloseSettings() => IsSettingsOpen = false;

    [RelayCommand]
    private async Task CreateFirstProfileAsync()
    {
        var profile = new Profile { Name = "My first profile" };

        try
        {
            if (_monitors.Capability.IsSupported)
            {
                MonitorLayout layout = await _monitors.GetCurrentLayoutAsync();
                layout.Name = "My first profile layout";
                _config.MonitorLayouts.Add(layout);
                profile.MonitorLayoutId = layout.Id;
            }
        }
        catch (Exception ex)
        {
            Status = $"Couldn't capture your monitor layout: {ex.Message}";
        }

        _config.Profiles.Add(profile);
        var viewModel = CreateViewModel(profile);
        Profiles.Add(viewModel);

        FinishWelcome();
        ToggleExpanded(viewModel);
    }

    [RelayCommand]
    private void SkipWelcome() => FinishWelcome();

    private void FinishWelcome()
    {
        _config.Settings.HasCompletedSetup = true;
        IsWelcomeOpen = false;
        SaveNow();
    }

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

    private void DeleteProfile(ProfileViewModel target)
    {
        if (IsBusy)
        {
            Status = "Can't delete a profile while a switch is running!";
            return;
        }

        string name = target.Name;
        _config.Profiles.Remove(target.Profile);
        Profiles.Remove(target);
        RegisterHotkeys();
        SaveNow();
        Status = $"Deleted '{name}'";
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
}
