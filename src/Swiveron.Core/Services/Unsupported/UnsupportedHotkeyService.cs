namespace Swiveron.Core.Services;

public class UnsupportedHotkeyService : IHotkeyService
{
    private readonly string _reason;

    public UnsupportedHotkeyService(string reason) => _reason = reason;

    public ServiceCapability Capability => ServiceCapability.Unsupported(_reason);

    public IDisposable Register(string hotkey, Action onPressed) => NoOpDisposable.Instance;

    private sealed class NoOpDisposable : IDisposable
    {
        public static readonly NoOpDisposable Instance = new();
        public void Dispose() { }
    }
}