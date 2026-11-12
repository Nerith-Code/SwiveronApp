using Swiveron.Core.Models;
namespace Swiveron.Core.Services;

public interface IProcessLauncher
{
    Task LaunchAsync(AppEntry app);
}