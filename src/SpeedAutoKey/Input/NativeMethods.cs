using System.Diagnostics;
using System.Runtime.InteropServices;

namespace SpeedAutoKey.Input;

internal static class NativeMethods
{
    public const int WH_KEYBOARD_LL = 13;
    public const int WM_KEYDOWN = 0x0100;
    public const int WM_KEYUP = 0x0101;
    public const int WM_SYSKEYDOWN = 0x0104;
    public const int WM_SYSKEYUP = 0x0105;
    private const uint INPUT_KEYBOARD = 1;
    private const uint MAPVK_VK_TO_VSC = 0;
    private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const uint KEYEVENTF_SCANCODE = 0x0008;

    public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [Flags]
    public enum KeyboardHookFlags : uint
    {
        Injected = 0x10
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct KeyboardHookInfo
    {
        public uint VkCode;
        public uint ScanCode;
        public KeyboardHookFlags Flags;
        public uint Time;
        public UIntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct Input
    {
        [FieldOffset(0)]
        public uint Type;
        [FieldOffset(8)]
        public InputUnion Union;
    }

    [StructLayout(LayoutKind.Explicit, Size = 32)]
    private struct InputUnion
    {
        [FieldOffset(0)]
        public KeyboardInput Keyboard;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput
    {
        public ushort VirtualKey;
        public ushort ScanCode;
        public uint Flags;
        public uint Time;
        public UIntPtr ExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc callback, IntPtr moduleHandle, uint threadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool UnhookWindowsHookEx(IntPtr hookHandle);

    [DllImport("user32.dll")]
    public static extern IntPtr CallNextHookEx(IntPtr hookHandle, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    public static extern IntPtr GetModuleHandle(string? moduleName);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint inputCount, Input[] inputs, int inputSize);

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint code, uint mapType);

    [DllImport("winmm.dll")]
    public static extern uint timeBeginPeriod(uint period);

    [DllImport("winmm.dll")]
    public static extern uint timeEndPeriod(uint period);

    public static IntPtr CurrentModuleHandle()
    {
        using var process = Process.GetCurrentProcess();
        var moduleName = process.MainModule?.ModuleName;
        return GetModuleHandle(moduleName);
    }

    public static void SendKey(Keys key, bool keyUp)
    {
        var keyCode = key & Keys.KeyCode;
        var scanCode = (ushort)MapVirtualKey((uint)keyCode, MAPVK_VK_TO_VSC);
        var useScanCode = scanCode != 0;
        var flags = keyUp ? KEYEVENTF_KEYUP : 0;

        if (useScanCode)
        {
            flags |= KEYEVENTF_SCANCODE;
        }

        if (IsExtendedKey(keyCode))
        {
            flags |= KEYEVENTF_EXTENDEDKEY;
        }

        var input = new Input
        {
            Type = INPUT_KEYBOARD,
            Union = new InputUnion
            {
                Keyboard = new KeyboardInput
                {
                    VirtualKey = useScanCode ? (ushort)0 : (ushort)keyCode,
                    ScanCode = scanCode,
                    Flags = flags
                }
            }
        };

        SendInput(1, [input], Marshal.SizeOf<Input>());
    }

    public static void SendCombinationDown(KeyCombination combination)
    {
        foreach (var modifier in combination.ModifierKeys)
        {
            if (modifier != combination.Key)
            {
                SendKey(modifier, keyUp: false);
            }
        }

        SendKey(combination.Key, keyUp: false);
    }

    public static void SendCombinationUp(KeyCombination combination)
    {
        SendKey(combination.Key, keyUp: true);

        for (var index = combination.ModifierKeys.Count - 1; index >= 0; index--)
        {
            var modifier = combination.ModifierKeys[index];
            if (modifier != combination.Key)
            {
                SendKey(modifier, keyUp: true);
            }
        }
    }

    public static void ReleaseActivationModifiers(KeyCombination activation, KeyCombination target)
    {
        foreach (var modifier in activation.ModifierKeys)
        {
            if (!target.Contains(modifier))
            {
                SendKey(modifier, keyUp: true);
            }
        }
    }

    private static bool IsExtendedKey(Keys key)
    {
        return key is Keys.RMenu
            or Keys.RControlKey
            or Keys.Insert
            or Keys.Delete
            or Keys.Home
            or Keys.End
            or Keys.Prior
            or Keys.Next
            or Keys.Right
            or Keys.Up
            or Keys.Left
            or Keys.Down
            or Keys.NumLock
            or Keys.Divide;
    }
}
