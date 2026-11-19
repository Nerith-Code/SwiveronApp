using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Swiveron.Core.Models;

namespace Swiveron.ViewModels;

public partial class ProfileViewModel : ViewModelBase
{
    private readonly Func<Profile, Task> _activate;
    private readonly Action<ProfileViewModel> _toggle;

    public ProfileViewModel(Profile profile, Func<Profile, Task> activate, Action<ProfileViewModel> toggle)
    {
        Profile = profile;
        _activate = activate;
        _toggle = toggle;
    }

    public Profile Profile { get; }
    public string Name => Profile.Name;
    public string Summary
    {
        get
        {
            var parts = new List<string>();

            if (Profile.Apps.Count > 0)
                parts.Add(Profile.Apps.Count == 1 ? "1 app" : "${Profile.Apps.Count} apps");
            if (Profile.CloseProcesses.Count > 0)
                parts.Add($"Close {Profile.CloseProcesses.Count}");
            if (Profile.MonitorLayoutId is not null)
                parts.Add($"Monitor layout");
            if (Profile.AudioOutput is not null || Profile.AudioInput is not null)
                parts.Add("Audio");
            if (!string.IsNullOrEmpty(Profile.RgbProfileName))
                parts.Add($"RGB: {Profile.RgbProfileName}");
            if (!string.IsNullOrWhiteSpace(Profile.Hotkey))
                parts.Add($"Hotkey: {Profile.Hotkey}");

            return parts.Count > 0 ? string.Join(" · ", parts) : "Empty profile";
        }
    }

    [ObservableProperty]
    private bool _isExpanded;

    [ObservableProperty]
    private bool _canApply = true;

    public void RefreshDisplay()
    {
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(Summary));
    }

    [RelayCommand]
    private Task ActivateAsync() => _activate(Profile);

    [RelayCommand]
    private void ToggleExpanded() => _toggle(this);
}