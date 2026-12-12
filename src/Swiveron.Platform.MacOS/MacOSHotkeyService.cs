using System.Diagnostics;
using System.Runtime.InteropServices;
using Swiveron.Core.Hotkeys;
using Swiveron.Core.Services;

public sealed class MacOSHotkeyService : IHotkeyService, IDisposable
{
    private const string Carbon = "/System/Library/Frameworks/Carbon.framework/Carbon";

    private const uint Signature = 0x53575652;
    private const uint EventClassKeyboard = 0x6B657962;
    private const uint EventHotkeyPressed = 5;
    private const uint EventParamDirectObject = 0x2D2D2D2D;
    private const uint TypeEventHotkeyId = 0x686B6964;

    private const uint CmdKey = 0x100;
    private const uint ShiftKey = 0x200;
    private const uint OptionKey = 0x800;
    private const uint ControlKey = 0x1000;

    private readonly Dictionary<int, (Action Callback, IntPtr Ref)> _hotkeys = new();
    private readonly EventHandlerProc _handler;
    private int _nextId;

    public ServiceCapability Capability => ServiceCapability.Supported;

    public MacOSHotkeyService()
    {
        _handler = OnHotkeyEvent;

        var type = new EventTypeSpec { EventClass = EventClassKeyboard, EventKind = EventHotkeyPressed };
        IntPtr function = Marshal.GetFunctionPointerForDelegate(_handler);

        int status = InstallEventHandler(GetApplicationEventTarget(), function, 1, ref type, IntPtr.Zero, out _);
        if (status != 0)
        {
            throw new InvalidOperationException($"Could not install the hotkey handler (error {status})");
        }
    }

    public IDisposable Register(string hotkey, Action onPressed)
    {
        Hotkey parsed = Hotkey.Parse(hotkey);
        uint keyCode = ToKeyCode(parsed.Key);
        uint modifiers = ToCarbonModifiers(parsed.Modifiers);
        int id = ++_nextId;

        int status = RegisterEventHotKey(keyCode, modifiers, new EventHotKeyId { Signature = Signature, Id = (uint)id }, GetApplicationEventTarget(), 0, out IntPtr reference);
        if (status != 0)
        {
            throw new InvalidOperationException($"Could not register {parsed}: error {status}. Another app or macOS itself may already use it.");
        }

        _hotkeys[id] = (onPressed, reference);

        return new Registration(() =>
        {
            if (_hotkeys.Remove(id, out var entry))
            {
                UnregisterEventHotKey(entry.Ref);
            }
        });
    }

    public void Dispose()
    {
        foreach (var entry in _hotkeys.Values)
        {
            UnregisterEventHotKey(entry.Ref);
        }
        _hotkeys.Clear();
    }

    private int OnHotkeyEvent(IntPtr nextHandler, IntPtr hotkeyEvent, IntPtr userData)
    {
        try
        {
            int status = GetEventParameter(hotkeyEvent, EventParamDirectObject, TypeEventHotkeyId, IntPtr.Zero, (nuint)Marshal.SizeOf<EventHotKeyId>(), IntPtr.Zero, out EventHotKeyId id);
            if (status == 0 && id.Signature == Signature && _hotkeys.TryGetValue((int)id.Id, out var entry))
            {
                entry.Callback();
            }
        }
        catch
        {
            
        }

        return 0;
    }

    private static uint ToCarbonModifiers(HotkeyModifiers modifiers)
    {
        uint result = 0;
        if (modifiers.HasFlag(HotkeyModifiers.Super)) result |= CmdKey;
        if (modifiers.HasFlag(HotkeyModifiers.Shift)) result |= ShiftKey;
        if (modifiers.HasFlag(HotkeyModifiers.Alt)) result |= OptionKey;
        if (modifiers.HasFlag(HotkeyModifiers.Control)) result |= ControlKey;
        return result;
    }

    private static uint ToKeyCode(string key) =>
        KeyCodes.TryGetValue(key, out uint code)
            ? code
            : throw new NotSupportedException($"'{key}' is not available as a hotkey on macOS");
    
    private static readonly Dictionary<string, uint> KeyCodes = new()
    {
        ["A"] = 0x00, ["S"] = 0x01, ["D"] = 0x02, ["F"] = 0x03, ["H"] = 0x04, ["G"] = 0x05,
        ["Z"] = 0x06, ["X"] = 0x07, ["C"] = 0x08, ["V"] = 0x09, ["B"] = 0x0B, ["Q"] = 0x0C,
        ["W"] = 0x0D, ["E"] = 0x0E, ["R"] = 0x0F, ["Y"] = 0x10, ["T"] = 0x11, ["O"] = 0x1F,
        ["U"] = 0x20, ["I"] = 0x22, ["P"] = 0x23, ["L"] = 0x25, ["J"] = 0x26, ["K"] = 0x28,
        ["N"] = 0x2D, ["M"] = 0x2E,

        ["1"] = 0x12, ["2"] = 0x13, ["3"] = 0x14, ["4"] = 0x15, ["5"] = 0x17,
        ["6"] = 0x16, ["7"] = 0x1A, ["8"] = 0x1C, ["9"] = 0x19, ["0"] = 0x1D,

        ["F1"] = 0x7A, ["F2"] = 0x78, ["F3"] = 0x63, ["F4"] = 0x76, ["F5"] = 0x60, ["F6"] = 0x61,
        ["F7"] = 0x62, ["F8"] = 0x64, ["F9"] = 0x65, ["F10"] = 0x6D, ["F11"] = 0x67, ["F12"] = 0x6F,
        ["F13"] = 0x69, ["F14"] = 0x6B, ["F15"] = 0x71, ["F16"] = 0x6A, ["F17"] = 0x40,
        ["F18"] = 0x4F, ["F19"] = 0x50, ["F20"] = 0x5A,

        ["Enter"] = 0x24, ["Tab"] = 0x30, ["Space"] = 0x31,
        ["Home"] = 0x73, ["End"] = 0x77, ["PageUp"] = 0x74, ["PageDown"] = 0x79,
        ["Left"] = 0x7B, ["Right"] = 0x7C, ["Down"] = 0x7D, ["Up"] = 0x7E
    };

    private sealed class Registration(Action unregister) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
            {
                unregister();
            }
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct EventHotKeyId { public uint Signature; public uint Id; }

    [StructLayout(LayoutKind.Sequential)]
    private struct EventTypeSpec { public uint EventClass; public uint EventKind; }

    private delegate int EventHandlerProc(IntPtr nextHandler, IntPtr hotkeyEvent, IntPtr userData);

    [DllImport(Carbon)]
    private static extern IntPtr GetApplicationEventTarget();

    [DllImport(Carbon)]
    private static extern int InstallEventHandler(
        IntPtr target, IntPtr handler, nuint numTypes, ref EventTypeSpec typeList,
        IntPtr userData, out IntPtr handlerRef);

    [DllImport(Carbon)]
    private static extern int RegisterEventHotKey(
        uint keyCode, uint modifiers, EventHotKeyId hotkeyId,
        IntPtr target, uint options, out IntPtr hotkeyRef);
    
    [DllImport(Carbon)]
    private static extern int UnregisterEventHotKey(IntPtr hotkeyRef);

    [DllImport(Carbon)]
    private static extern int GetEventParameter(
        IntPtr hotkeyEvent, uint name, uint desiredType, IntPtr actualType,
        nuint bufferSize, IntPtr actualSize, out EventHotKeyId data);
}