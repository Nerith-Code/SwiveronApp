using Swiveron.Core.Hotkeys;

namespace Swiveron.Core.Tests;

public class HotkeyTests
{
    [Fact]
    public void Parse_IsCaseAndSpaceTolerant()
    {
        var hotkey = Hotkey.Parse(" ctrl + ALT + g ");

        Assert.Equal(HotkeyModifiers.Control | HotkeyModifiers.Alt, hotkey.Modifiers);
        Assert.Equal("G", hotkey.Key);
        Assert.Equal("Ctrl+Alt+G", hotkey.ToString());
    }

    [Theory]
    [InlineData("G")]               // no modifier
    [InlineData("Ctrl")]            // no key
    [InlineData("Ctrl+Ctrl+G")]     // duplicate modifier
    [InlineData("Banana+G")]        // unknown modifier
    [InlineData("Ctrl+Hyper")]      // unknown key
    [InlineData("Ctrl+F25")]        // out of range
    [InlineData("")]
    public void TryParse_RejectsBadInput(string text) =>
        Assert.False(Hotkey.TryParse(text, out _, out string? error) || error is null);

    [Theory]
    [InlineData("shift+f12", "Shift+F12")]
    [InlineData("win+pageup", "Win+PageUp")]
    public void Parse_NormalizesKeyNames(string input, string expected) =>
        Assert.Equal(expected, Hotkey.Parse(input).ToString());
}