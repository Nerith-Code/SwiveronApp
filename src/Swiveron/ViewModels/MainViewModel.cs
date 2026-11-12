using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Swiveron.Core;
using Swiveron.Core.Config;
using Swiveron.Core.Models;

namespace Swiveron.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly ConfigStore _store;
    private readonly ProfileSwitcher _switcher;
    private readonly AppConfig _config;

    public ObservableCollection<ProfileViewModel> Profiles { get; } = new();

    // Observable properties
    
    [ObservableProperty]
    private string _status = "Ready";

    public MainViewModel(ConfigStore store, ProfileSwitcher switcher)
    {
        _store = store;
        _switcher = switcher;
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

    // Temporary: 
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
