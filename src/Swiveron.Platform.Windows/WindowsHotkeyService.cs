using System.Collections.Concurrent;
using System.ComponentModel;
using System.Dynamic;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Swiveron.Core.Hotkeys;
using Swiveron.Core.Services;

namespace Swiveron.Platform.Windows;

[SupportedOSPlatform("windows")]
public sealed partial class WindowsHotkeyService : IHotkeyService, IDisposable
{
    private const uint WM_HOTKEY = 0x0312;
    private const uint WM_APP = 0x8000;
    private const uint WM_QUIT = 0x0012;
    private const uint MOD_NOREPEAT = 0x4000;
    private const uint PM_NOREMOVE = 0x0000;

    private readonly ConcurrentQueue<Action> _work = new();
    private readonly Dictionary<int, Action> _callbacks = new();
    private readonly ManualResetEventSlim _ready = new();
    private uint _threadId;
    private int _nextId;
    private int _disposed;

    public WindowsHotkeyService()
    {
        var thread = new Thread(Loop) { IsBackground = true, Name = "Swiveron hotkeys"};
        thread.Start();
        _ready.Wait();
    }

    public ServiceCapability Capability => ServiceCapability.Supported;

    public IDisposable Register(string hotkey, Action onPressed)
    {
        ObjectDisposedException.ThrowIf(_disposed != 0, this);

        Hotkey parsed = Hotkey.Parse(hotkey);
        uint modifiers = ToWin32Modifiers(parsed.Modifiers) | MOD_NOREPEAT;
        uint virtualKey = (uint)ToVirtualKey(parsed.Key);
        int id = Interlocked.Increment(ref _nextId);

        var result = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        Post(() =>
        {
            if (RegisterHotKey(0, id, modifiers, virtualKey))
            {
                _callbacks[id] = onPressed;
                result.SetResult();
            }
            else
            {
                string reason = new Win32Exception(Marshal.GetLastWin32Error()).Message;
                result.SetException(new InvalidOperationException("$Could not register {parsed}: {reason}"));
            }
        });

        result.Task.GetAwaiter().GetResult();
        return new Registration(this, id);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        PostThreadMessage(_threadId, WM_QUIT, 0, 0);
    }

    private void Post(Action work)
    {
        _work.Enqueue(work);
        PostThreadMessage(_threadId, WM_APP, 0, 0);
    }

    private void Loop()
    {
        _threadId = GetCurrentThreadId();

        PeekMessage(out _, 0, WM_APP, WM_APP, PM_NOREMOVE);
        _ready.Set();

        while (GetMessage(out MSG msg, 0, 0, 0) > 0)
        {
            if (msg.message == WM_HOTKEY)
            {
                if (_callbacks.TryGetValue((int)msg.wParam, out Action? callback))
                {
                    _ = Task.Run(callback);
                }
            }
            else if (msg.message == WM_APP)
            {
                while (_work.TryDequeue(out Action? work))
                {
                    work();
                }
            }
        }

        foreach (int id in _callbacks.Keys)
        {
            UnregisterHotkey(0, id);
        }
    }

    private sealed class Registration(WindowsHotkeyService owner, int id) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
            {
                return;
            }

            owner.Post(() =>
            {
                if (owner._callbacks.Remove(id))
                {
                    UnregisterHotkey(0, id);
                }
            });
        }
    }

    private static uint ToWin32Modifiers(HotkeyModifiers modifiers)
    {
        uint result = 0;
        if (modifiers.HasFlag(HotkeyModifiers.Alt))
        {
            result |= 0x1;
        }
        if (modifiers.HasFlag(HotkeyModifiers.Control))
        {
            result |= 0x2;
        }
        if (modifiers.HasFlag(HotkeyModifiers.Shift))
        {
            result |= 0x4;
        }
        if (modifiers.HasFlag(HotkeyModifiers.Super))
        {
            result |= 0x8;
        }
        return result;
    }

    private static int ToVirtualKey(string key)
    {
        if (key.Length == 1)
        {
            return key[0];
        }

        if (key[0] == 'F' && int.TryParse(key.AsSpan(1), out int n))
        {
            return 0x70 + n - 1;
        }

        return key switch
        {
            "Space" => 0x20, "Enter" => 0x0D, "Tab" => 0x09, "Esc" => 0x1B,
            "Insert" => 0x2D, "Home" => 0x24, "Delete" => 0x2E, "End" => 0x23,
            "PageUp" => 0x21, "PageDown" => 0x22,
            "Left" => 0x25, "Right" => 0x27, "Up" => 0x26, "Down" => 0x28,
            _ => throw new NotSupportedException($"No virtual-key mapping for '{key}'.")
        };
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSG
    {
        public nint hwnd;
        public uint message;
        public nuint wParam;
        public nint lParam;
        public uint time;
        public int ptX;
        public int ptY;
    }

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool RegisterHotKey(nint hWnd, int id, uint fsModifiers, uint vk);

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool UnregisterHotkey(nint hWnd, int id);

    [LibraryImport("user32.dll", EntryPoint = "GetMessageW", SetLastError = true)]
    private static partial int GetMessage(out MSG lpMsg, nint hWnd,uint wMsgFilterMin, uint wMsgFilterMax);

    [LibraryImport("user32.dll", EntryPoint = "PeekMessageW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PeekMessage(out MSG lpMsg, nint hWnd, uint wMsgFilterMin, uint wMsgFilterMax, uint wRemoveMsg);

    [LibraryImport("user32.dll", EntryPoint = "PostThreadMessageW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PostThreadMessage(uint idThread, uint msg, nuint wParam, nint lParam);

    [LibraryImport("kernel32.dll")]
    private static partial uint GetCurrentThreadId();
}