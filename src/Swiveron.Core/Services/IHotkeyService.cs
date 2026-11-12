namespace Swiveron.Core.Services;

public interface IHotkeyService
{
    ServiceCapability Capability { get; }

    IDisposable Register(string hotkey, Action onPressed);
}