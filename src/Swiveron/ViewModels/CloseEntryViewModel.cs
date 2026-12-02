using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Swiveron.ViewModels;

public partial class CloseEntryViewModel : ViewModelBase
{
    private readonly Action _changed;
    private readonly Action<CloseEntryViewModel> _remove;

    public CloseEntryViewModel(string name, Action changed, Action<CloseEntryViewModel> remove)
    {
        _name = name;
        _changed = changed;
        _remove = remove;
    }

    [ObservableProperty]
    private string _name;

    partial void OnNameChanged(string value) => _changed();

    [RelayCommand]
    private void Remove() => _remove(this);
}