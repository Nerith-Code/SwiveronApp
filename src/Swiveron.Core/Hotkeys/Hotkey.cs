using System.Diagnostics.CodeAnalysis;

namespace Swiveron.Core.Hotkeys;

[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Alt = 1,
    Control = 2,
    Shift = 4,
    Super = 8
}

public sealed record Hotkey(HotkeyModifiers Modifiers, string Key)
{
    private static readonly HashSet<string> NamedKeys = new(StringComparer.OrdinalIgnoreCase)
    {
       "Space", "Enter", "Tab", "Insert", "Delete", "Home", "End", "PageUp", "PageDown", "Left", "Up", "Right", "Down"
    };

    public static Hotkey Parse(string text) =>
        TryParse(text, out Hotkey? hotkey, out string? error)
            ? hotkey
            : throw new FormatException(error);
    
    public static bool TryParse(string? text, [NotNullWhen(true)] out Hotkey hotkey, [NotNullWhen(false)] out string? error)
    {
        hotkey = null;
        error = null;

        if (string.IsNullOrWhiteSpace(text))
        {
            error = "The hotkey is empty";
            return false;
        }

        string[] parts = text.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return true;
    }
}