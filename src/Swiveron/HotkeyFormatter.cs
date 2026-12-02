using System;
using System.Linq;

namespace Swiveron;

public static class HotkeyFormatter
{
    public static string ToDisplay(string? hotkey)
    {
        if (string.IsNullOrWhiteSpace(hotkey)) return "";
        return string.Join("+", hotkey.Split('+').Select(DisplayPart));
    }

    private static string DisplayPart(string part) => part switch
    {
        "Ctrl" => OperatingSystem.IsMacOS() ? "Control" : "Ctrl",
        "Alt" => OperatingSystem.IsMacOS() ? "Option" : "Ctrl",
        "Meta" or "Win" => OperatingSystem.IsMacOS() ? "Command"
                        : OperatingSystem.IsWindows() ? "Win"
                        : "Super",
        _ when part.Length == 2 && part[0] == 'D' && char.IsDigit(part[1]) => part[1].ToString(),
        _ => part
    };
}