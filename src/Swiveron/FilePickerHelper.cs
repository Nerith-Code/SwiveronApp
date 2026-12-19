using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;

namespace Swiveron;

public static class FilePickerHelper
{
    public static async Task<string?> PickFileAsync(string title)
    {
        Window? window = GetWindow();
        if (window is null)
            return null;
        
        var files = await window.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false
        });

        return files.Count > 0 ? files[0].TryGetLocalPath() : null;
    }

    private static Window? GetWindow() =>
        Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop
            ? desktop.MainWindow ?? desktop.Windows.FirstOrDefault()
            : null;

    public static async Task<string?> PickAppBundleAsync(string title)
    {
        Window? window = GetWindow();
        if (window is null)
            return null;
        
        var folders = await window.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = title,
            AllowMultiple = false
        });

        return folders.Count > 0 ? folders[0].TryGetLocalPath()?.TrimEnd('/') : null;        
    }
}