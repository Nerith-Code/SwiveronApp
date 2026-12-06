namespace Swiveron.ViewModels;

public sealed record RgbChoice(string? Name, string Label)
{
    public static readonly RgbChoice DontChange = new(null, "Don't change");
}