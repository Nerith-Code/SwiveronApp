using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Swiveron.Core.Models;

namespace Swiveron.ViewModels;

public partial class AppEntryViewModel : ViewModelBase
{
    private readonly Action _changed;
    private readonly Action<AppEntryViewModel> _remove;

    public AppEntryViewModel(AppEntry entry, Action changed, Action<AppEntryViewModel> remove)
    {
        Entry = entry;
        _changed = changed;
        _remove = remove;
    }

    public AppEntry Entry { get; }

    [ObservableProperty]
    private bool _isDetailsOpen;

    public string Name
    {
        get => Entry.Name;
        set { if (SetProperty(Entry.Name, value ?? "", Entry, (e, v) => e.Name = v)) _changed(); }
    }

    public string Path
    {
        get => Entry.Path;
        set { if (SetProperty(Entry.Path, value ?? "", Entry, (e, v) => e.Path = v)) _changed(); }
    }

    public string Arguments
    {
        get => Entry.Arguments;
        set { if (SetProperty(Entry.Arguments, value ?? "", Entry, (e, v) => e.Arguments = v)) _changed(); }
    }

    public string? WorkingDirectory
    {
        get => Entry.WorkingDirectory;
        set
        {
            string? cleaned = string.IsNullOrWhiteSpace(value) ? null : value;
            if (SetProperty(Entry.WorkingDirectory, cleaned, Entry, (e, v) => e.WorkingDirectory = v)) _changed();
        }
    }

    public decimal? DelayMs
    {
        get => Entry.DelayMs;
        set
        {
            int ms = (int)Math.Max(0, value ?? 0);
            if (SetProperty(Entry.DelayMs, ms, Entry, (e, v) => e.DelayMs = v)) _changed();
        }
    }

    public bool Enabled
    {
        get => Entry.Enabled;
        set { if (SetProperty(Entry.Enabled, value, Entry, (e, v) => e.Enabled = v)) _changed(); }
    }

    public bool StartMinimized
    {
        get => Entry.StartMinimized;
        set { if (SetProperty(Entry.StartMinimized, value, Entry, (e, v) => e.StartMinimized = v)) _changed(); }
    }

    [RelayCommand]
    private void ToggleDetails() => IsDetailsOpen = !IsDetailsOpen;

    [RelayCommand]
    private void Remove() => _remove(this);

    [RelayCommand]
    private async Task BrowseAsync()
    {
        string? picked = OperatingSystem.IsMacOS()
            ? await FilePickerHelper.PickAppBundleAsync("Choose an app")
            : await FilePickerHelper.PickFileAsync("Choose a program");
        if (picked is null) return;

        Path = picked;
        if (string.IsNullOrWhiteSpace(Name))
        {
            Name = System.IO.Path.GetFileNameWithoutExtension(picked);
        }
    }
}