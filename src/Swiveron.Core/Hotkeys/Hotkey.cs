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
    
    public static bool TryParse(string? text, [NotNullWhen(true)] out Hotkey? hotkey, [NotNullWhen(false)] out string? error)
    {
        hotkey = null;
        error = null;

        if (string.IsNullOrWhiteSpace(text))
        {
            error = "The hotkey is empty";
            return false;
        }

        string[] parts = text.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        var modifiers = HotkeyModifiers.None;
        for (int i = 0; i < parts.Length - 1; i++)
        {
            HotkeyModifiers modifier = parts[i].ToLowerInvariant() switch
            {
                "ctrl" or "control" => HotkeyModifiers.Control,
                "alt" => HotkeyModifiers.Alt,
                "shift" => HotkeyModifiers.Shift,
                "win" or "super" or "meta" => HotkeyModifiers.Super,
                _ => HotkeyModifiers.None
            };

            if (modifier == HotkeyModifiers.None)
            {
                error = $"'{parts[i]}' is not a modifier (use Ctrl, Alt, Shift or Super/Win).";
                return false;
            }
            if (modifiers.HasFlag(modifier))
            {
                error = $"'{parts[i]}' is listed twice.";
                return false;
            }
            modifiers |= modifier;
        }

        if (modifiers == HotkeyModifiers.None)
        {
            error = "A hotkey needs at least one modifier and a key.";
            return false;
        }

        if (!TryNormalizeKey(parts[^1], out string? key))
        {
            error = $"'{parts[^1]}' is not a supported key.";
            return false;
        }

        hotkey = new Hotkey(modifiers, key);
        return true;
    }

    public override string ToString()
    {
        var parts = new List<string>();
        if (Modifiers.HasFlag(HotkeyModifiers.Control)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(HotkeyModifiers.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(HotkeyModifiers.Shift)) parts.Add("Shift");
        if (Modifiers.HasFlag(HotkeyModifiers.Super)) parts.Add("Win");
        parts.Add(Key);
        return string.Join('+', parts);
    }

    private static bool TryNormalizeKey(string raw, [NotNullWhen(true)] out string? key)
    {
        key = null;

        if (raw.Length == 1 && char.IsAsciiLetterOrDigit(raw[0]))
        {
            key = raw.ToUpperInvariant();
            return true;
        }

        if (raw.Length == 2 && raw[0].ToString() is "D")
        {
            key = raw[1].ToString();
            return true;
        }
        
        if (raw.Length is 2 or 3 && raw[0] is 'f' or 'F' && int.TryParse(raw.AsSpan(1), out int n) && n is >= 1 and <= 24)
        {
            key = "F" + n;
            return true;
        }

        return NamedKeys.TryGetValue(raw, out key);
    }
}