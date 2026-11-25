using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Swiveron.Core.Models;

namespace Swiveron.ViewModels;

public partial class ProfileViewModel : ViewModelBase
{
    private readonly Func<Profile, Task> _activate;
    private readonly Action<ProfileViewModel> _toggle;
    private readonly Action<Profile> _save;

    public ProfileViewModel(Profile profile, Func<Profile, Task> activate, Action<ProfileViewModel> toggle, Action<Profile> save)
    {
        Profile = profile;
        _activate = activate;
        _toggle = toggle;
        _save = save;
        _outputChoices = BuildChoices(null, Profile.AudioOutput);
        _inputChoices = BuildChoices(null, Profile.AudioInput);
    }

    public AudioChoice? SelectedOutput
    {
        get => OutputChoices.FirstOrDefault(c => c.Device?.Id == Profile.AudioOutput?.Id);
        set
        {
            if (value is null) return;
            if (value.Device?.Id == Profile.AudioOutput?.Id) return;
            Profile.AudioOutput = value.Device;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Summary));
            _save(Profile);
        }
    }

    public AudioChoice? SelectedInput
    {
        get => InputChoices.FirstOrDefault(c => c.Device?.Id == Profile.AudioInput?.Id);
        set
        {
            if (value is null) return;
            if (value.Device?.Id == Profile.AudioInput?.Id) return;
            Profile.AudioInput = value.Device;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Summary));
            _save(Profile);
        }
    }

    public Profile Profile { get; }

    public string Name
    {
        get => Profile.Name;
        set
        {
            if (Profile.Name == value) return;
            Profile.Name = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Summary));
            _save(Profile);
        }
    }

    public string Summary
    {
        get
        {
            var parts = new List<string>();

            if (Profile.Apps.Count > 0)
                parts.Add(Profile.Apps.Count == 1 ? "1 app" : $"{Profile.Apps.Count} apps");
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

    [ObservableProperty]
    private IReadOnlyList<AudioChoice> _outputChoices;

    [ObservableProperty]
    private IReadOnlyList<AudioChoice> _inputChoices;

    [ObservableProperty]
    private bool _audioSupported = true;

    [ObservableProperty]
    private string?  _audioNote;

    public void RefreshDisplay()
    {
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(Summary));
    }

    public void SetAudioDevices(IReadOnlyList<AudioDevice> outputs, IReadOnlyList<AudioDevice> inputs)
    {
        OutputChoices = BuildChoices(outputs, Profile.AudioOutput);
        InputChoices = BuildChoices(inputs, Profile.AudioInput);
        OnPropertyChanged(nameof(SelectedOutput));
        OnPropertyChanged(nameof(SelectedInput));
    }

    public void SetAudioUnavailable(string? note)
    {
        AudioSupported = false;
        AudioNote = note;
    }

    public static List<AudioChoice> BuildChoices(IReadOnlyList<AudioDevice>? live, AudioDevice? saved)
    {
        var list = new List<AudioChoice> { AudioChoice.DontChange };
        if (live is not null)
        {
            list.AddRange(live.Select(d => new AudioChoice(d, d.FriendlyName)));
        }

        if (saved is not null && (live is null || !live.Any(d => d.Id == saved.Id)))
        {
            string label = live is null ? saved.FriendlyName : $"{saved.FriendlyName} (Not connected)";
            list.Insert(1, new AudioChoice(saved, label));
        }

        return list;
    }

    [RelayCommand]
    private Task ActivateAsync() => _activate(Profile);

    [RelayCommand]
    private void ToggleExpanded() => _toggle(this);
}