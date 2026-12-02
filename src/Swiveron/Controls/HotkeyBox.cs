using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;

namespace Swiveron.Controls;

public class HotkeyBox : TextBox
{
    protected override Type StyleKeyOverride => typeof(TextBox);

    public static readonly StyledProperty<string?> HotkeyProperty = AvaloniaProperty.Register<HotkeyBox, string?>(nameof(Hotkey), defaultBindingMode: BindingMode.TwoWay);

    public string? Hotkey
    {
        get => GetValue(HotkeyProperty);
        set => SetValue(HotkeyProperty, value);
    }

    static HotkeyBox()
    {
        HotkeyProperty.Changed.AddClassHandler<HotkeyBox>((box, _) => box.Text = HotkeyFormatter.ToDisplay(box.Hotkey));
    }

    public HotkeyBox()
    {
        IsReadOnly = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        

        if (e.Key is Key.Back or Key.Delete)
        {
            Hotkey = null;
            e.Handled = true;
            return;
        }

        if (IsModifierKey(e.Key))
        {
            e.Handled = true;
            return;
        }

        KeyModifiers mods = e.KeyModifiers;
        bool hasRealModifier = mods.HasFlag(KeyModifiers.Alt)
                               || mods.HasFlag(KeyModifiers.Control)
                               || mods.HasFlag(KeyModifiers.Meta);
        if (!hasRealModifier)
        {
            return;
        }

        var parts = new List<string>();
        if (mods.HasFlag(KeyModifiers.Alt)) parts.Add("Alt");
        if (mods.HasFlag(KeyModifiers.Control)) parts.Add("Ctrl");
        if (mods.HasFlag(KeyModifiers.Shift)) parts.Add("Shift");
        if (mods.HasFlag(KeyModifiers.Meta)) parts.Add("Meta");
        parts.Add(e.Key.ToString());

        Hotkey = string.Join("+", parts);
        e.Handled = true;
    }

    private static bool IsModifierKey(Key key) => key is
        Key.LeftShift or Key.RightShift or
        Key.LeftAlt or Key.RightAlt or
        Key.LeftCtrl or Key.RightCtrl or
        Key.LWin or Key.RWin;
}