using CommunityToolkit.Mvvm.ComponentModel;

namespace Swiveron.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    // Observable Properties
    [ObservableProperty]
    public partial string Greeting { get; set; } = "This is a test string";
}
