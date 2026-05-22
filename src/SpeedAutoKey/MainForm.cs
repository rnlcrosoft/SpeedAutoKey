using Microsoft.Win32;
using SpeedAutoKey.Input;
using SpeedAutoKey.Settings;
using SpeedAutoKey.Ui;

namespace SpeedAutoKey;

internal sealed class MainForm : Form
{
    private const int FieldHeight = 27;
    private static readonly Color ButtonBlue = Color.FromArgb(52, 152, 219);

    private readonly KeyboardHook _keyboardHook = new();
    private readonly KeySender _keySender = new();
    private readonly Label _activationKeyBox = new();
    private readonly Label _targetKeyBox = new();
    private readonly RadioButton _holdRadio = new();
    private readonly RadioButton _toggleRadio = new();
    private readonly NumericUpDown _rateInput = new();
    private readonly CheckBox _unlimitedCheck = new();
    private readonly CheckBox _randomCheck = new();
    private readonly NumericUpDown _dutyInput = new();
    private readonly CheckBox _limitCheck = new();
    private readonly NumericUpDown _maximumInput = new();
    private readonly CheckBox _autostartCheck = new();
    private readonly Label _timingLabel = new();
    private readonly Label _maximumLabel = new();
    private readonly Label _maximumKeysLabel = new();

    private AppSettings _settings;
    private bool _updatingControls;
    private bool _capturingKey;
    private bool _activationActive;
    private bool _activationTriggerHandled;

    public MainForm()
    {
        _settings = SettingsService.Load();

        Text = "SpeedAutoKey";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        ClientSize = new Size(518, 402);
        BackColor = Color.FromArgb(250, 250, 250);
        Font = new Font("Microsoft Sans Serif", 8.25F);
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;

        BuildUi();
        ApplySettingsToUi();
        WireEvents();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        try
        {
            _keyboardHook.Start();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Keyboard Hook", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        SaveSettingsFromUi();
        SettingsService.Save(_settings);
        ApplyAutostart(_settings.Autostart);
        _keySender.Stop();
        _keyboardHook.Dispose();
        _keySender.Dispose();
        base.OnFormClosing(e);
    }

    private void BuildUi()
    {
        SuspendLayout();

        var activationGroup = new GroupBox
        {
            Text = "Activation",
            Location = new Point(8, 8),
            Size = new Size(502, 82)
        };
        ConfigureLabel(_maximumLabel, "Maximum", 11, 47, 62, color: SystemColors.GrayText);
        ConfigureLabel(_maximumKeysLabel, "Keys", 179, 47, 42, color: SystemColors.GrayText);

        activationGroup.Controls.AddRange(
        [
            LabelAt("Activation Key:", 11, 24, 120),
            _activationKeyBox,
            BlueButton("SELECT", 349, 15, 143, FieldHeight, (_, _) => SelectActivationKey()),
            LabelAt("Activation Mode:", 11, 55, 120),
            _holdRadio,
            _toggleRadio
        ]);

        ConfigureDisplayBox(_activationKeyBox, 168, 15, 172, FieldHeight);
        _holdRadio.Text = "hold";
        _holdRadio.Location = new Point(169, 53);
        _holdRadio.AutoSize = true;
        _toggleRadio.Text = "toggle";
        _toggleRadio.Location = new Point(234, 53);
        _toggleRadio.AutoSize = true;

        var keysGroup = new GroupBox
        {
            Text = "Keys",
            Location = new Point(8, 96),
            Size = new Size(502, 62)
        };

        ConfigureDisplayBox(_targetKeyBox, 168, 19, 172, FieldHeight);

        keysGroup.Controls.AddRange(
        [
            LabelAt("Target Key:", 11, 28, 120),
            _targetKeyBox,
            BlueButton("SELECT", 349, 19, 143, FieldHeight, (_, _) => SelectTargetKey())
        ]);

        var rateGroup = new GroupBox
        {
            Text = "Key rate",
            Location = new Point(8, 166),
            Size = new Size(266, 107)
        };
        _rateInput.Location = new Point(10, 16);
        _rateInput.Size = new Size(82, FieldHeight);
        _rateInput.DecimalPlaces = 1;
        _rateInput.Minimum = 0.1m;
        _rateInput.Maximum = 100000m;
        _rateInput.Increment = 1m;
        _rateInput.TextAlign = HorizontalAlignment.Right;
        _unlimitedCheck.Text = "unlimited";
        _unlimitedCheck.Location = new Point(10, 48);
        _unlimitedCheck.AutoSize = true;
        _randomCheck.Text = "random";
        _randomCheck.Location = new Point(122, 48);
        _randomCheck.AutoSize = true;
        _dutyInput.Location = new Point(112, 75);
        _dutyInput.Size = new Size(92, FieldHeight);
        _dutyInput.DecimalPlaces = 1;
        _dutyInput.Minimum = 1m;
        _dutyInput.Maximum = 99m;
        _dutyInput.Increment = 1m;
        _dutyInput.TextAlign = HorizontalAlignment.Right;
        rateGroup.Controls.AddRange(
        [
            _rateInput,
            LabelAt("Keys per second", 98, 19, 130),
            _unlimitedCheck,
            _randomCheck,
            LabelAt("Key duty cycle:", 11, 78, 100),
            _dutyInput,
            LabelAt("%", 210, 78, 20)
        ]);

        var limitGroup = new GroupBox
        {
            Text = "Key limit",
            Location = new Point(282, 166),
            Size = new Size(228, 76)
        };
        _limitCheck.Text = "Enable Key Limit";
        _limitCheck.Location = new Point(9, 20);
        _limitCheck.AutoSize = true;
        _maximumInput.Location = new Point(78, 42);
        _maximumInput.Size = new Size(95, FieldHeight);
        _maximumInput.Minimum = 0;
        _maximumInput.Maximum = int.MaxValue;
        _maximumInput.TextAlign = HorizontalAlignment.Right;
        _timingLabel.Location = new Point(318, 249);
        _timingLabel.Size = new Size(166, 20);
        _timingLabel.TextAlign = ContentAlignment.MiddleCenter;
        limitGroup.Controls.AddRange(
        [
            _limitCheck,
            _maximumLabel,
            _maximumInput,
            _maximumKeysLabel
        ]);

        var miscGroup = new GroupBox
        {
            Text = "Misc",
            Location = new Point(8, 280),
            Size = new Size(502, 62)
        };
        _autostartCheck.Text = "Autostart with Windows";
        _autostartCheck.Location = new Point(12, 25);
        _autostartCheck.AutoSize = true;
        miscGroup.Controls.AddRange(
        [
            _autostartCheck,
            BlueButton("RESET SETTINGS", 286, 20, 206, FieldHeight, (_, _) => ResetSettings())
        ]);

        Controls.AddRange(
        [
            activationGroup,
            keysGroup,
            rateGroup,
            limitGroup,
            _timingLabel,
            miscGroup,
            BlueButton("OK", 292, 360, 100, FieldHeight, (_, _) => SaveAndMinimize()),
            BlueButton("EXIT", 400, 360, 100, FieldHeight, (_, _) => Close())
        ]);

        ResumeLayout(false);
    }

    private void WireEvents()
    {
        _keyboardHook.KeyChanged += OnGlobalKeyChanged;

        _holdRadio.CheckedChanged += (_, _) => SaveSettingsFromUi();
        _toggleRadio.CheckedChanged += (_, _) => SaveSettingsFromUi();
        _rateInput.ValueChanged += (_, _) => UpdateRateState();
        _unlimitedCheck.CheckedChanged += (_, _) => UpdateRateState();
        _randomCheck.CheckedChanged += (_, _) => SaveSettingsFromUi();
        _dutyInput.ValueChanged += (_, _) => UpdateRateState();
        _limitCheck.CheckedChanged += (_, _) => UpdateLimitState();
        _maximumInput.ValueChanged += (_, _) => SaveSettingsFromUi();
        _autostartCheck.CheckedChanged += (_, _) =>
        {
            if (_updatingControls)
            {
                return;
            }

            SaveSettingsFromUi();
            ApplyAutostart(_settings.Autostart);
        };
    }

    private void OnGlobalKeyChanged(object? sender, KeyboardHookEventArgs e)
    {
        if (_capturingKey || !IsHandleCreated)
        {
            return;
        }

        var activationKeys = _settings.ActivationCombination;
        var isTriggerKey = KeyCombination.NormalizeKey(e.Key) == activationKeys.Key;
        if (!isTriggerKey)
        {
            return;
        }

        if (!e.IsDown && _activationTriggerHandled)
        {
            e.Handled = true;
            _activationTriggerHandled = false;
            if (_settings.HoldMode && _activationActive)
            {
                _activationActive = false;
                _keySender.Stop();
            }

            return;
        }

        if (e.IsDown && _activationTriggerHandled)
        {
            e.Handled = true;
            return;
        }

        if (_settings.HoldMode)
        {
            if (e.IsDown && !_activationActive && activationKeys.Matches(e.PressedKeys))
            {
                e.Handled = true;
                _activationTriggerHandled = true;
                _activationActive = true;
                _keySender.Start(CreateSenderOptions());
            }

            return;
        }

        if (e.IsDown && !e.Repeat && activationKeys.Matches(e.PressedKeys))
        {
            e.Handled = true;
            _activationTriggerHandled = true;
            if (_keySender.IsRunning)
            {
                _keySender.Stop();
            }
            else
            {
                _keySender.Start(CreateSenderOptions());
            }
        }
    }

    private void SelectActivationKey()
    {
        _capturingKey = true;
        try
        {
            if (KeyCaptureDialog.TryCapture(this, "Select Activation Key", _settings.ActivationCombination, out var key))
            {
                _settings.ActivationKeys = key.ToString();
                ApplySettingsToUi();
                SettingsService.Save(_settings);
            }
        }
        finally
        {
            _capturingKey = false;
        }
    }

    private void SelectTargetKey()
    {
        _capturingKey = true;
        try
        {
            if (KeyCaptureDialog.TryCapture(this, "Select Target Key", _settings.TargetCombination, out var key))
            {
                _settings.TargetKeys = key.ToString();
                ApplySettingsToUi();
                SettingsService.Save(_settings);
            }
        }
        finally
        {
            _capturingKey = false;
        }
    }

    private SenderOptions CreateSenderOptions()
    {
        return new SenderOptions(
            _settings.TargetCombination,
            _settings.ActivationCombination,
            _settings.KeysPerSecond,
            _settings.Unlimited,
            _settings.Random,
            _settings.DutyCycle,
            _settings.EnableLimit,
            _settings.MaximumCount);
    }

    private void SaveAndMinimize()
    {
        SaveSettingsFromUi();
        SettingsService.Save(_settings);
        ApplyAutostart(_settings.Autostart);
        WindowState = FormWindowState.Minimized;
    }

    private void ResetSettings()
    {
        _keySender.Stop();
        _activationActive = false;
        _activationTriggerHandled = false;
        _settings = AppSettings.CreateDefault();
        ApplySettingsToUi();
        SettingsService.Save(_settings);
        ApplyAutostart(false);
    }

    private void ApplySettingsToUi()
    {
        _updatingControls = true;

        _activationKeyBox.Text = _settings.ActivationCombination.ToString();
        _targetKeyBox.Text = _settings.TargetCombination.ToString();
        _holdRadio.Checked = _settings.HoldMode;
        _toggleRadio.Checked = !_settings.HoldMode;
        _rateInput.Value = Clamp(_settings.KeysPerSecond, _rateInput.Minimum, _rateInput.Maximum);
        _unlimitedCheck.Checked = _settings.Unlimited;
        _randomCheck.Checked = _settings.Random;
        _dutyInput.Value = Clamp(_settings.DutyCycle, _dutyInput.Minimum, _dutyInput.Maximum);
        _limitCheck.Checked = _settings.EnableLimit;
        _maximumInput.Value = Math.Clamp(_settings.MaximumCount, (int)_maximumInput.Minimum, (int)_maximumInput.Maximum);
        _autostartCheck.Checked = _settings.Autostart;

        _updatingControls = false;
        UpdateRateState();
        UpdateLimitState();
    }

    private void SaveSettingsFromUi()
    {
        if (_updatingControls)
        {
            return;
        }

        _settings.HoldMode = _holdRadio.Checked;
        _settings.KeysPerSecond = _rateInput.Value;
        _settings.Unlimited = _unlimitedCheck.Checked;
        _settings.Random = _randomCheck.Checked;
        _settings.DutyCycle = _dutyInput.Value;
        _settings.EnableLimit = _limitCheck.Checked;
        _settings.MaximumCount = (int)_maximumInput.Value;
        _settings.Autostart = _autostartCheck.Checked;
    }

    private void UpdateRateState()
    {
        _rateInput.Enabled = !_unlimitedCheck.Checked;
        _randomCheck.Enabled = !_unlimitedCheck.Checked;
        _dutyInput.Enabled = !_unlimitedCheck.Checked;
        SaveSettingsFromUi();
        UpdateTimingLabel();
    }

    private void UpdateLimitState()
    {
        _maximumInput.Enabled = _limitCheck.Checked;
        var color = _limitCheck.Checked ? SystemColors.ControlText : SystemColors.GrayText;
        _maximumLabel.ForeColor = color;
        _maximumKeysLabel.ForeColor = color;
        SaveSettingsFromUi();
    }

    private void UpdateTimingLabel()
    {
        if (_unlimitedCheck.Checked)
        {
            _timingLabel.Text = "Key / Wait: 0 ms / 0 ms";
            return;
        }

        var period = 1000.0 / Math.Max(0.1, (double)_rateInput.Value);
        var key = period * ((double)_dutyInput.Value / 100.0);
        var wait = period - key;
        _timingLabel.Text = $"Key / Wait: {key:0.0} ms / {wait:0.0} ms";
    }

    private static void ApplyAutostart(bool enabled)
    {
        try
        {
            using var runKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", writable: true);
            if (runKey is null)
            {
                return;
            }

            const string valueName = "SpeedAutoKey";
            if (enabled)
            {
                runKey.SetValue(valueName, $"\"{Application.ExecutablePath}\"");
            }
            else
            {
                runKey.DeleteValue(valueName, throwOnMissingValue: false);
            }
        }
        catch
        {
        }
    }

    private static Button BlueButton(string text, int x, int y, int width, int height, EventHandler click)
    {
        var button = new Button
        {
            Text = text,
            Location = new Point(x, y),
            Size = new Size(width, height),
            BackColor = ButtonBlue,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderSize = 0;
        button.Click += click;
        return button;
    }

    private static Label LabelAt(
        string text,
        int x,
        int y,
        int width,
        ContentAlignment align = ContentAlignment.MiddleLeft,
        bool bold = false,
        Color? color = null)
    {
        var label = new Label();
        ConfigureLabel(label, text, x, y, width, align, bold, color);
        return label;
    }

    private static void ConfigureLabel(
        Label label,
        string text,
        int x,
        int y,
        int width,
        ContentAlignment align = ContentAlignment.MiddleLeft,
        bool bold = false,
        Color? color = null)
    {
        label.Text = text;
        label.Location = new Point(x, y);
        label.Size = new Size(width, 18);
        label.TextAlign = align;
        label.Font = bold ? new Font("Microsoft Sans Serif", 8.25F, FontStyle.Bold) : new Font("Microsoft Sans Serif", 8.25F);
        label.ForeColor = color ?? SystemColors.ControlText;
    }

    private static void ConfigureDisplayBox(Label label, int x, int y, int width, int height)
    {
        label.Location = new Point(x, y);
        label.Size = new Size(width, height);
        label.TextAlign = ContentAlignment.MiddleCenter;
        label.BorderStyle = BorderStyle.FixedSingle;
        label.BackColor = Color.FromArgb(232, 236, 237);
        label.Font = new Font("Microsoft Sans Serif", 8.25F, FontStyle.Bold);
    }

    private static decimal Clamp(decimal value, decimal minimum, decimal maximum)
    {
        return Math.Min(Math.Max(value, minimum), maximum);
    }

}
