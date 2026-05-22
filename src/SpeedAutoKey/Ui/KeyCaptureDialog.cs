using SpeedAutoKey.Input;

namespace SpeedAutoKey.Ui;

internal sealed class KeyCaptureDialog : Form
{
    private readonly HashSet<Keys> _pressedKeys = [];
    private readonly Label _keyLabel = new();
    private Keys? _lastMainKey;

    public KeyCombination SelectedKey { get; private set; }

    private KeyCaptureDialog(string title, KeyCombination currentKey)
    {
        SelectedKey = currentKey;

        Text = title;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        KeyPreview = true;
        ClientSize = new Size(320, 145);
        Font = new Font("Microsoft Sans Serif", 8.25F);

        var prompt = new Label
        {
            Text = "Press the key combination, then click OK.",
            AutoSize = true,
            Location = new Point(16, 18)
        };

        _keyLabel.BorderStyle = BorderStyle.FixedSingle;
        _keyLabel.BackColor = Color.FromArgb(232, 236, 237);
        _keyLabel.Font = new Font(Font, FontStyle.Bold);
        _keyLabel.TextAlign = ContentAlignment.MiddleCenter;
        _keyLabel.Location = new Point(16, 48);
        _keyLabel.Size = new Size(288, 28);
        _keyLabel.Text = currentKey.ToString();

        var okButton = new Button
        {
            Text = "OK",
            Location = new Point(106, 100),
            Size = new Size(96, 27)
        };
        okButton.Click += (_, _) =>
        {
            DialogResult = DialogResult.OK;
            Close();
        };

        var cancelButton = new Button
        {
            Text = "CANCEL",
            Location = new Point(208, 100),
            Size = new Size(96, 27)
        };
        cancelButton.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        Controls.AddRange([prompt, _keyLabel, okButton, cancelButton]);
        PreviewKeyDown += (_, e) => e.IsInputKey = true;
        KeyDown += OnDialogKeyDown;
        KeyUp += OnDialogKeyUp;
    }

    public static bool TryCapture(IWin32Window owner, string title, KeyCombination currentKey, out KeyCombination selectedKey)
    {
        using var dialog = new KeyCaptureDialog(title, currentKey);
        var result = dialog.ShowDialog(owner);
        selectedKey = dialog.SelectedKey;
        return result == DialogResult.OK;
    }

    private void OnDialogKeyDown(object? sender, KeyEventArgs e)
    {
        var key = KeyCombination.NormalizeKey(e.KeyCode);
        _pressedKeys.Add(key);

        if (!KeyCombination.IsModifierKey(key))
        {
            _lastMainKey = key;
        }

        UpdateSelection(key);
        e.SuppressKeyPress = true;
        e.Handled = true;
    }

    private void OnDialogKeyUp(object? sender, KeyEventArgs e)
    {
        var key = KeyCombination.NormalizeKey(e.KeyCode);
        _pressedKeys.Remove(key);

        if (_pressedKeys.Count > 0 && _lastMainKey is { } lastMainKey && _pressedKeys.Contains(lastMainKey))
        {
            UpdateSelection(lastMainKey);
        }

        e.SuppressKeyPress = true;
        e.Handled = true;
    }

    private void UpdateSelection(Keys currentKey)
    {
        var key = _lastMainKey is { } lastMainKey ? lastMainKey : currentKey;
        SelectedKey = KeyCombination.FromPressedKeys(key, _pressedKeys);
        _keyLabel.Text = SelectedKey.ToString();
    }
}
