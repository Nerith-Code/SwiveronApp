using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Swiveron.Core.Hotkeys;
using Swiveron.Core.Models;

namespace Swiveron.ViewModels;

public partial class ProfileViewModel : ViewModelBase
{
    private readonly Func<Profile, Task> _activate;
    private readonly Action<ProfileViewModel> _toggle;
    private readonly Action<Profile> _save;
    private readonly Action _hotkeyChanged;
    private readonly Action<ProfileViewModel> _delete;
    private readonly Func<ProfileViewModel, Task> _captureLayout;
    private readonly Func<ProfileViewModel, string, bool> _isHotkeyTaken;
    
    

    public ProfileViewModel(Profile profile, 
                            Func<Profile, Task> activate, 
                            Action<ProfileViewModel> toggle, 
                            Action<Profile> save, 
                            Action hotkeyChanged,
                            Action<ProfileViewModel> delete,
                            Func<ProfileViewModel, Task> captureLayout,
                            Func<ProfileViewModel, string, bool> isHotkeyTaken)
    {
        Profile = profile;
        _activate = activate;
        _toggle = toggle;
        _save = save;
        _captureLayout = captureLayout;
        _hotkeyChanged = hotkeyChanged;
        _isHotkeyTaken = isHotkeyTaken;
        _delete = delete;
        _outputChoices = BuildAudioChoices(null, Profile.AudioOutput);
        _inputChoices = BuildAudioChoices(null, Profile.AudioInput);
        _monitorChoices = BuildMonitorChoices(null, profile.MonitorLayoutId);
        _rgbChoices = BuildRgbChoices(null, SavedRgb);

        foreach (AppEntry entry in Profile.Apps)
        {
            Apps.Add(new AppEntryViewModel(entry, OnAppsChanged, RemoveApp));
        }

        foreach (string name in Profile.CloseProcesses)
        {
            CloseList.Add(new CloseEntryViewModel(name, OnCloseListChanged, RemoveCloseEntry));
        }
    }

    public ObservableCollection<AppEntryViewModel> Apps { get; } = new();
    public ObservableCollection<CloseEntryViewModel> CloseList { get; } = new();

    public string? SelectedOutputKey
    {
        get => Profile.AudioOutput?.Id ?? "";
        set
        {
            if (value is null) return;
            AudioChoice? choice = OutputChoices.FirstOrDefault(c => c.Key == value);
            if (choice == null) return;
            if (choice.Key == (Profile.AudioOutput?.Id ?? "")) return;

            Profile.AudioOutput = choice.Device;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Summary));
            _save(Profile);
        }
    }

    public string? SelectedInputKey
    {
        get => Profile.AudioOutput?.Id ?? "";
        set
        {
            if (value is null) return;
            AudioChoice? choice = OutputChoices.FirstOrDefault(c => c.Key == value);
            if (choice == null) return;
            if (choice.Key == (Profile.AudioOutput?.Id ?? "")) return;

            Profile.AudioOutput = choice.Device;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Summary));
            _save(Profile);
        }
    }

    public MonitorChoice? SelectedMonitorLayout
    {
        get => MonitorChoices.FirstOrDefault(c => c.Id == Profile.MonitorLayoutId);
        set
        {
            if (value is null) return;
            if (value.Id == Profile.MonitorLayoutId) return;
            Profile.MonitorLayoutId = value.Id;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Summary));
            _save(Profile);
        }
    }

    public RgbChoice? SelectedRgb
    {
        get => RgbChoices.FirstOrDefault(c => string.Equals(c.Name, SavedRgb, StringComparison.OrdinalIgnoreCase));
        set
        {
            if (value is null) return;
            if (string.Equals(value.Name, SavedRgb, StringComparison.OrdinalIgnoreCase)) return;

            Profile.RgbProfileName = value.Name;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Summary));
            _save(Profile);
        }
    }

    public string? Hotkey
    {
        get => Profile.Hotkey;
        set
        {
            Profile.Hotkey = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Summary));
            _save(Profile);
            _hotkeyChanged();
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

    public string? SavedRgb => string.IsNullOrEmpty(Profile.RgbProfileName) ? null : Profile.RgbProfileName;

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
                parts.Add($"Hotkey: {HotkeyFormatter.ToDisplay(Profile.Hotkey)}");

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

    [ObservableProperty]
    private IReadOnlyList<MonitorChoice> _monitorChoices;

    [ObservableProperty]
    private bool _monitorsSupported = true;

    [ObservableProperty]
    private string? _monitorNote;

    [ObservableProperty]
    private bool _hotkeysSupported = true;

    [ObservableProperty]
    private string? _hotkeyNote;

    [ObservableProperty]
    private string? _hotkeyError;

    [ObservableProperty]
    private IReadOnlyList<RgbChoice> _rgbChoices;

    [ObservableProperty]
    private bool _rgbSupported = true;

    [ObservableProperty]
    private string? _rgbNote;

    [ObservableProperty]
    private bool _isConfirmingDelete;

    public void RefreshDisplay()
    {
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(Summary));
    }

    public void SetMonitorLayouts(IReadOnlyList<MonitorLayout> layouts)
    {
        MonitorChoices = BuildMonitorChoices(layouts, Profile.MonitorLayoutId);
        OnPropertyChanged(nameof(SelectedMonitorLayout));
    }

    public void SetMonitorsUnavailable(string? reason)
    {
        MonitorsSupported = false;
        MonitorNote = reason;
    }

    public void SetAudioDevices(IReadOnlyList<AudioDevice> outputs, IReadOnlyList<AudioDevice> inputs)
    {
        OutputChoices = BuildAudioChoices(outputs, Profile.AudioOutput);
        InputChoices = BuildAudioChoices(inputs, Profile.AudioInput);

        Dispatcher.UIThread.Post(() =>
        {
            OnPropertyChanged(nameof(SelectedOutputKey));
            OnPropertyChanged(nameof(SelectedInputKey));            
        });

    }

    public void SetAudioUnavailable(string? note)
    {
        AudioSupported = false;
        AudioNote = note;
    }

    private void RemoveApp(AppEntryViewModel vm)
    {
        Profile.Apps.Remove(vm.Entry);
        Apps.Remove(vm);
        OnAppsChanged();
    }

    private void RemoveCloseEntry(CloseEntryViewModel vm)
    {
        CloseList.Remove(vm);
        OnCloseListChanged();
    }

    private void OnAppsChanged()
    {
        OnPropertyChanged(nameof(Summary));
        _save(Profile);
    }

    private void OnCloseListChanged()
    {
        Profile.CloseProcesses = CloseList
            .Select(c => CleanProcessName(c.Name))
            .Where(n => n.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        
        OnPropertyChanged(nameof(Summary));
        _save(Profile);
    }

    public void SetRgbProfiles(IReadOnlyList<string> names)
    {
        RgbChoices = BuildRgbChoices(names, SavedRgb);
        RgbNote = names.Count == 0 ?"OpenRGB has no saved profiles. You need to save one there first" : null;
        OnPropertyChanged(nameof(SelectedRgb));
    }

    public void SetRgbUnreachable(string note)
    {
        RgbChoices = BuildRgbChoices(null, SavedRgb);
        RgbNote = note;
        OnPropertyChanged(nameof(SelectedRgb));
    }

    public void SetRgbUnavailable(string? reason)
    {
        RgbSupported = false;
        RgbNote = reason;
    }

    private static string CleanProcessName(string name)
    {
        name = name.Trim();
        if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            name = name[..^4];
        return name;
    }

    public static List<AudioChoice> BuildAudioChoices(IReadOnlyList<AudioDevice>? live, AudioDevice? saved)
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

    public static List<MonitorChoice> BuildMonitorChoices(IReadOnlyList<MonitorLayout>? layouts, Guid? saveId)
    {
        var list = new List<MonitorChoice> { MonitorChoice.DontChange };

        if (layouts is not null)
        {
            list.AddRange(layouts.Select(l => new MonitorChoice(l.Id, l.Name)));
        }

        if (saveId is not null && (layouts is null || !layouts.Any(l => l.Id == saveId)))
        {
            list.Insert(1, new MonitorChoice(saveId, "(missing layout)"));
        }

        return list;
    }

    public static List<RgbChoice> BuildRgbChoices(IReadOnlyList<string>? live, string? saved)
    {
        var list = new List<RgbChoice> { RgbChoice.DontChange };
        if (live is not null)
        {
            list.AddRange(live.Select(n => new RgbChoice(n, n)));
        }

        if (saved is not null &&
            (live is null || !live.Any(n => string.Equals(n, saved, StringComparison.OrdinalIgnoreCase))))
        {
            string label = live is null ? $"{saved} (OpenRGB not reachable)" : $"{saved} (not found)";
            list.Insert(1, new RgbChoice(saved, label));
        }

        return list;
    }

    [RelayCommand]
    private Task ActivateAsync() => _activate(Profile);

    [RelayCommand]
    private void ToggleExpanded() => _toggle(this);

    [RelayCommand]
    private Task CaptureLayoutAsync() => _captureLayout(this);

    [RelayCommand]
    private void ClearHotkey() => Hotkey = null;

    [RelayCommand]
    private void AddApp()
    {
        var entry = new AppEntry();
        Profile.Apps.Add(entry);
        Apps.Add(new AppEntryViewModel(entry, OnAppsChanged, RemoveApp) { IsDetailsOpen = true});
        OnAppsChanged();
    }

    [RelayCommand]
    private void AddCloseEntry() =>
        CloseList.Add(new CloseEntryViewModel("", OnCloseListChanged, RemoveCloseEntry));

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task DeleteAsync()
    {
        if (!IsConfirmingDelete)
        {
            IsConfirmingDelete = true;
            await Task.Delay(3000);
            IsConfirmingDelete = false;
            return;
        }

        IsConfirmingDelete = false;
        _delete(this);
    }
}