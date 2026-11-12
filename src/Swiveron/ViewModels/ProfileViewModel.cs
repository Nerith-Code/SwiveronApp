using System;
using System.ComponentModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Swiveron.Core.Models;

namespace Swiveron.ViewModels;

public partial class ProfileViewModel : ViewModelBase
{
    private readonly Func<Profile, Task> _activate;

    public ProfileViewModel(Profile profile, Func<Profile, Task> activate)
    {
        Profile = profile;
        _activate = activate;
    }

    public Profile Profile { get; }
    public string Name => Profile.Name;
    public string Summary => $"{Profile.Apps.Count} app(s)";

    [RelayCommand]
    private Task ActivateAsync() => _activate(Profile);
}