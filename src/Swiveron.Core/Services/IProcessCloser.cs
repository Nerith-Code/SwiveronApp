namespace Swiveron.Core.Services;

public interface IProcessCloser
{
    Task<int> CloseAsync(string processName);
}