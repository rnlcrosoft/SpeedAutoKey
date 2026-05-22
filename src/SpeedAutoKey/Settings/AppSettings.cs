using SpeedAutoKey.Input;

namespace SpeedAutoKey.Settings;

internal sealed class AppSettings
{
    public string ActivationKeys { get; set; } = KeyCombination.DefaultActivation.ToString();
    public string TargetKeys { get; set; } = KeyCombination.DefaultTarget.ToString();
    public bool HoldMode { get; set; } = true;
    public decimal KeysPerSecond { get; set; } = 30.0m;
    public bool Unlimited { get; set; }
    public bool Random { get; set; }
    public decimal DutyCycle { get; set; } = 50.0m;
    public bool EnableLimit { get; set; }
    public int MaximumCount { get; set; }
    public bool Autostart { get; set; }

    public KeyCombination ActivationCombination =>
        KeyCombination.ParseOrDefault(ActivationKeys, KeyCombination.DefaultActivation);

    public KeyCombination TargetCombination =>
        KeyCombination.ParseOrDefault(TargetKeys, KeyCombination.DefaultTarget);

    public static AppSettings CreateDefault() => new();
}
