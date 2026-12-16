namespace ImeHiraganaGuard.Services;

public sealed class TrayState
{
    private readonly Func<bool, bool> _setStartupRegistered;
    private readonly Action<AppSettings> _saveSettings;

    internal TrayState(
        AppSettings settings,
        Func<bool>? isStartupRegistered = null,
        Func<bool, bool>? setStartupRegistered = null,
        Action<AppSettings>? saveSettings = null)
    {
        var initial = settings ?? new AppSettings();
        IsEnabled = initial.IsEnabled;
        CorrectOnlyOnImeOn = initial.CorrectOnlyOnImeOn;
        StartWithWindows = (isStartupRegistered ?? StartupRegistration.IsRegistered)();
        _setStartupRegistered = setStartupRegistered ?? StartupRegistration.SetRegistered;
        _saveSettings = saveSettings ?? SettingsStore.Save;
    }

    public bool IsEnabled { get; private set; }

    public bool CorrectOnlyOnImeOn { get; private set; }

    public bool CorrectAlways => !CorrectOnlyOnImeOn;

    public bool StartWithWindows { get; private set; }

    public string TooltipText => IsEnabled ? "IMEひらがなガード（有効）" : "IMEひらがなガード（無効）";

    public void ToggleEnabled()
    {
        IsEnabled = !IsEnabled;
        Persist();
    }

    public void UseTransitionMode()
    {
        if (!CorrectOnlyOnImeOn)
        {
            CorrectOnlyOnImeOn = true;
            Persist();
        }
    }

    public void UseAlwaysMode()
    {
        if (CorrectOnlyOnImeOn)
        {
            CorrectOnlyOnImeOn = false;
            Persist();
        }
    }

    public void ToggleStartWithWindows()
    {
        var next = !StartWithWindows;
        if (_setStartupRegistered(next))
        {
            StartWithWindows = next;
        }
    }

    public AppSettings ToSettings() => new()
    {
        IsEnabled = IsEnabled,
        CorrectOnlyOnImeOn = CorrectOnlyOnImeOn
    };

    public void Persist() => _saveSettings(ToSettings());
}
