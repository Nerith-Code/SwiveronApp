namespace Swiveron.Core.Services;

public record ServiceCapability(bool IsSupported, string? Reason = null)
{
    public static ServiceCapability Supported { get; } = new(true);

    public static ServiceCapability Unsupported(string reason) => new(false, reason);
}