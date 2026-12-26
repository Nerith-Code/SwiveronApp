using Swiveron.Core.Models;

namespace Swiveron.ViewModels;

public sealed record AudioChoice(AudioDevice? Device, string Label)
{
    public static readonly AudioChoice DontChange = new(null, "Don't change");

    public string Key => Device?.Id ?? "";
}