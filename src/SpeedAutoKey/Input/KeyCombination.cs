namespace SpeedAutoKey.Input;

internal readonly record struct KeyCombination(Keys Key, bool Control, bool Shift, bool Alt)
{
    public static KeyCombination DefaultActivation => new(Keys.D1, Control: false, Shift: false, Alt: false);
    public static KeyCombination DefaultTarget => new(Keys.Space, Control: false, Shift: false, Alt: false);

    public IReadOnlyList<Keys> ModifierKeys
    {
        get
        {
            var keys = new List<Keys>(3);
            if (Control)
            {
                keys.Add(Keys.ControlKey);
            }

            if (Shift)
            {
                keys.Add(Keys.ShiftKey);
            }

            if (Alt)
            {
                keys.Add(Keys.Menu);
            }

            return keys;
        }
    }

    public bool Contains(Keys key)
    {
        var keyCode = key & Keys.KeyCode;
        return keyCode == Key
            || (Control && keyCode is Keys.ControlKey or Keys.LControlKey or Keys.RControlKey)
            || (Shift && keyCode is Keys.ShiftKey or Keys.LShiftKey or Keys.RShiftKey)
            || (Alt && keyCode is Keys.Menu or Keys.LMenu or Keys.RMenu);
    }

    public bool Matches(IReadOnlySet<Keys> pressedKeys)
    {
        return ContainsKey(pressedKeys, Key)
            && (!Control || ContainsAny(pressedKeys, Keys.ControlKey, Keys.LControlKey, Keys.RControlKey))
            && (!Shift || ContainsAny(pressedKeys, Keys.ShiftKey, Keys.LShiftKey, Keys.RShiftKey))
            && (!Alt || ContainsAny(pressedKeys, Keys.Menu, Keys.LMenu, Keys.RMenu));
    }

    public override string ToString()
    {
        var parts = new List<string>(4);
        if (Control)
        {
            parts.Add("Ctrl");
        }

        if (Shift)
        {
            parts.Add("Shift");
        }

        if (Alt)
        {
            parts.Add("Alt");
        }

        parts.Add(FormatKey(Key));
        return string.Join("+", parts);
    }

    public static KeyCombination FromPressedKeys(Keys key, IReadOnlySet<Keys> pressedKeys)
    {
        var normalizedKey = NormalizeKey(key);
        if (IsModifierKey(normalizedKey))
        {
            return new KeyCombination(normalizedKey, Control: false, Shift: false, Alt: false);
        }

        return new KeyCombination(
            normalizedKey,
            ContainsAny(pressedKeys, Keys.ControlKey, Keys.LControlKey, Keys.RControlKey),
            ContainsAny(pressedKeys, Keys.ShiftKey, Keys.LShiftKey, Keys.RShiftKey),
            ContainsAny(pressedKeys, Keys.Menu, Keys.LMenu, Keys.RMenu));
    }

    public static KeyCombination ParseOrDefault(string? value, KeyCombination fallback)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return fallback;
        }

        var control = false;
        var shift = false;
        var alt = false;
        Keys? key = null;

        foreach (var rawPart in value.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (rawPart.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) ||
                rawPart.Equals("Control", StringComparison.OrdinalIgnoreCase))
            {
                control = true;
                continue;
            }

            if (rawPart.Equals("Shift", StringComparison.OrdinalIgnoreCase))
            {
                shift = true;
                continue;
            }

            if (rawPart.Equals("Alt", StringComparison.OrdinalIgnoreCase))
            {
                alt = true;
                continue;
            }

            if (TryParseKey(rawPart, out var parsedKey))
            {
                key = parsedKey;
            }
        }

        return key is { } finalKey
            ? new KeyCombination(finalKey, control, shift, alt)
            : fallback;
    }

    public static bool IsModifierKey(Keys key)
    {
        return (key & Keys.KeyCode) is Keys.ControlKey
            or Keys.LControlKey
            or Keys.RControlKey
            or Keys.ShiftKey
            or Keys.LShiftKey
            or Keys.RShiftKey
            or Keys.Menu
            or Keys.LMenu
            or Keys.RMenu;
    }

    public static string FormatKey(Keys key)
    {
        return NormalizeKey(key) switch
        {
            Keys.D0 => "D0",
            Keys.D1 => "D1",
            Keys.D2 => "D2",
            Keys.D3 => "D3",
            Keys.D4 => "D4",
            Keys.D5 => "D5",
            Keys.D6 => "D6",
            Keys.D7 => "D7",
            Keys.D8 => "D8",
            Keys.D9 => "D9",
            Keys.Space => "Space",
            Keys.Escape => "Esc",
            Keys.Return => "Enter",
            Keys.Back => "Backspace",
            Keys.ControlKey => "Ctrl",
            Keys.Menu => "Alt",
            Keys.ShiftKey => "Shift",
            Keys.Capital => "Caps Lock",
            Keys.Prior => "Page Up",
            Keys.Next => "Page Down",
            _ => NormalizeKey(key).ToString()
        };
    }

    private static bool ContainsAny(IReadOnlySet<Keys> pressedKeys, params Keys[] keys)
    {
        foreach (var key in keys)
        {
            if (ContainsKey(pressedKeys, key))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ContainsKey(IReadOnlySet<Keys> pressedKeys, Keys key)
    {
        var normalizedKey = NormalizeKey(key);
        foreach (var pressedKey in pressedKeys)
        {
            if (NormalizeKey(pressedKey) == normalizedKey)
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryParseKey(string value, out Keys key)
    {
        key = value switch
        {
            "Esc" => Keys.Escape,
            "Enter" => Keys.Return,
            "Backspace" => Keys.Back,
            "Page Up" => Keys.Prior,
            "Page Down" => Keys.Next,
            "Caps Lock" => Keys.Capital,
            _ => 0
        };

        if (key != 0)
        {
            return true;
        }

        return Enum.TryParse(value, ignoreCase: true, out key);
    }

    public static Keys NormalizeKey(Keys key)
    {
        return (key & Keys.KeyCode) switch
        {
            Keys.LControlKey or Keys.RControlKey => Keys.ControlKey,
            Keys.LShiftKey or Keys.RShiftKey => Keys.ShiftKey,
            Keys.LMenu or Keys.RMenu => Keys.Menu,
            var normalized => normalized
        };
    }
}
