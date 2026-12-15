using System.Runtime.InteropServices;
using Vanta.Native;

namespace Vanta.Services;

/// <summary>
/// Watches real (not app-generated) key presses and mouse buttons anywhere in Windows, so the
/// clicker's hotkey and hold-to-click work while Roblox is in front. Runs on its own thread
/// so a busy window never delays the hooks. It only listens; it never blocks or changes input.
/// </summary>
internal sealed class InputHooks : IDisposable
{
    private readonly Win32.LowLevelProc _keyboardProc;
    private readonly Win32.LowLevelProc _mouseProc;
    private readonly HashSet<uint> _keysDown = new();
    private Thread? _thread;
    private uint _threadId;
    private IntPtr _keyboardHook;
    private IntPtr _mouseHook;

    /// <summary>A key was pressed (auto-repeat is ignored). The value is its virtual-key code.</summary>
    public event Action<int>? KeyPressed;

    /// <summary>A mouse button changed: (isRightButton, isDown).</summary>
    public event Action<bool, bool>? MouseButton;

    public InputHooks()
    {
        _keyboardProc = KeyboardProc;
        _mouseProc = MouseProc;
    }

    public void Install()
    {
        if (_thread != null) return;
        var ready = new ManualResetEventSlim(false);

        _thread = new Thread(() =>
        {
            _threadId = Win32.GetCurrentThreadId();
            var module = Win32.GetModuleHandle(null);
            _keyboardHook = Win32.SetWindowsHookEx(Win32.WH_KEYBOARD_LL, _keyboardProc, module, 0);
            _mouseHook = Win32.SetWindowsHookEx(Win32.WH_MOUSE_LL, _mouseProc, module, 0);
            ready.Set();

            while (Win32.GetMessage(out var msg, IntPtr.Zero, 0, 0) > 0)
            {
                Win32.TranslateMessage(ref msg);
                Win32.DispatchMessage(ref msg);
            }

            if (_keyboardHook != IntPtr.Zero) Win32.UnhookWindowsHookEx(_keyboardHook);
            if (_mouseHook != IntPtr.Zero) Win32.UnhookWindowsHookEx(_mouseHook);
        })
        {
            IsBackground = true,
            Name = "Vanta input hooks",
        };
        _thread.Start();
        ready.Wait(2000);
    }

    private IntPtr KeyboardProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            try
            {
                var info = Marshal.PtrToStructure<Win32.KBDLLHOOKSTRUCT>(lParam);
                bool injected = (info.flags & Win32.LLKHF_INJECTED) != 0;
                if (!injected)
                {
                    int msg = (int)wParam;
                    if (msg == Win32.WM_KEYDOWN || msg == Win32.WM_SYSKEYDOWN)
                    {
                        if (_keysDown.Add(info.vkCode)) KeyPressed?.Invoke((int)info.vkCode);
                    }
                    else if (msg == Win32.WM_KEYUP || msg == Win32.WM_SYSKEYUP)
                    {
                        _keysDown.Remove(info.vkCode);
                    }
                }
            }
            catch
            {
                // Never let an error inside the hook break the keyboard.
            }
        }
        return Win32.CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
    }

    private IntPtr MouseProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            try
            {
                var info = Marshal.PtrToStructure<Win32.MSLLHOOKSTRUCT>(lParam);
                bool ours = (info.flags & Win32.LLMHF_INJECTED) != 0 || info.dwExtraInfo == Win32.OurTag;
                if (!ours)
                {
                    switch ((int)wParam)
                    {
                        case Win32.WM_LBUTTONDOWN: MouseButton?.Invoke(false, true); break;
                        case Win32.WM_LBUTTONUP: MouseButton?.Invoke(false, false); break;
                        case Win32.WM_RBUTTONDOWN: MouseButton?.Invoke(true, true); break;
                        case Win32.WM_RBUTTONUP: MouseButton?.Invoke(true, false); break;
                    }
                }
            }
            catch
            {
                // Never let an error inside the hook break the mouse.
            }
        }
        return Win32.CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        if (_thread == null) return;
        Win32.PostThreadMessage(_threadId, Win32.WM_QUIT, IntPtr.Zero, IntPtr.Zero);
        _thread.Join(500);
        _thread = null;
    }
}
