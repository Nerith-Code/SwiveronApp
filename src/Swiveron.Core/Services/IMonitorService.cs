using Swiveron.Core.Models;
namespace Swiveron.Core.Services;

public interface IMonitorService
{
    ServiceCapability Capability { get; }

    Task<MonitorLayout> GetCurrentLayoutAsync();
    Task ApplyAsync(MonitorLayout layout);
}