using System.ComponentModel;
using System.Runtime.InteropServices;

namespace SpeedAutoKey.Input;

internal sealed class KeyboardHook : IDisposable
{
    private readonly NativeMethods.LowLevelKeyboardProc _callback;
    private readonly HashSet<Keys> _pressedKeys = [];
    private IntPtr _hookHandle;
    private bool _disposed;

    public KeyboardHook()
    {
        _callback = HookCallback;
    }

    public event EventHandler<KeyboardHookEventArgs>? KeyChanged;

    public void Start()
    {
        if (_hookHandle != IntPtr.Zero)
        {
            return;
        }

        _hookHandle = NativeMethods.SetWindowsHookEx(
            NativeMethods.WH_KEYBOARD_LL,
            _callback,
            NativeMethods.CurrentModuleHandle(),
            0);

        if (_hookHandle == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to install the keyboard hook.");
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        if (_hookHandle != IntPtr.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_hookHandle);
            _hookHandle = IntPtr.Zero;
        }

        _disposed = true;
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var message = wParam.ToInt32();
            var isDown = message is NativeMethods.WM_KEYDOWN or NativeMethods.WM_SYSKEYDOWN;
            var isUp = message is NativeMethods.WM_KEYUP or NativeMethods.WM_SYSKEYUP;

            if (isDown || isUp)
            {
                var info = Marshal.PtrToStructure<NativeMethods.KeyboardHookInfo>(lParam);
                var injected = (info.Flags & NativeMethods.KeyboardHookFlags.Injected) != 0;

                if (!injected)
                {
                    var key = (Keys)info.VkCode;
                    var repeat = false;

                    if (isDown)
                    {
                        repeat = !_pressedKeys.Add(key);
                    }
                    else
                    {
                        _pressedKeys.Remove(key);
                    }

                    var args = new KeyboardHookEventArgs(key, isDown, repeat, _pressedKeys.ToHashSet());
                    KeyChanged?.Invoke(this, args);

                    if (args.Handled)
                    {
                        return (IntPtr)1;
                    }
                }
            }
        }

        return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
    }
}

internal sealed class KeyboardHookEventArgs(Keys key, bool isDown, bool repeat, IReadOnlySet<Keys> pressedKeys) : EventArgs
{
    public Keys Key { get; } = key;
    public bool IsDown { get; } = isDown;
    public bool Repeat { get; } = repeat;
    public IReadOnlySet<Keys> PressedKeys { get; } = pressedKeys;
    public bool Handled { get; set; }
}
