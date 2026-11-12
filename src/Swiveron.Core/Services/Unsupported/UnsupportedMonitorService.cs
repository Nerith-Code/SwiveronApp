using Swiveron.Core.Models;
namespace Swiveron.Core.Services;

public class UnsupportedMonitorService : IMonitorService
{
    private readonly string _reason;

    public UnsupportedMonitorService(string reason) => _reason = reason;

    public ServiceCapability Capability => ServiceCapability.Unsupported(_reason);

    public Task<MonitorLayout> GetCurrentLayoutAsync() =>
        Task.FromResult(new MonitorLayout());

    public Task ApplyAsync(MonitorLayout layout) => Task.CompletedTask;
}