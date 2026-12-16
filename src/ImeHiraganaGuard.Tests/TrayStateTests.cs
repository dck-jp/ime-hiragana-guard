using ImeHiraganaGuard.Services;
using Xunit;

namespace ImeHiraganaGuard.Tests;

public sealed class TrayStateTests
{
    [Fact]
    public void InitialState_Enabled_ReflectsSettingsStartupAndTooltip()
    {
        var saved = new List<AppSettings>();
        var state = CreateState(
            new AppSettings { IsEnabled = true, CorrectOnlyOnImeOn = true },
            isStartupRegistered: () => true,
            saveSettings: saved.Add);

        Assert.True(state.IsEnabled);
        Assert.True(state.CorrectOnlyOnImeOn);
        Assert.False(state.CorrectAlways);
        Assert.True(state.StartWithWindows);
        Assert.Equal("IMEひらがなガード（有効）", state.TooltipText);
        Assert.Empty(saved);
    }

    [Fact]
    public void InitialState_Disabled_ReflectsSettingsStartupAndTooltip()
    {
        var saved = new List<AppSettings>();
        var state = CreateState(
            new AppSettings { IsEnabled = false, CorrectOnlyOnImeOn = false },
            isStartupRegistered: () => false,
            saveSettings: saved.Add);

        Assert.False(state.IsEnabled);
        Assert.False(state.CorrectOnlyOnImeOn);
        Assert.True(state.CorrectAlways);
        Assert.False(state.StartWithWindows);
        Assert.Equal("IMEひらがなガード（無効）", state.TooltipText);
        Assert.Empty(saved);
    }

    [Fact]
    public void ToggleEnabled_FromEnabled_DisablesAndSavesExpectedSettings()
    {
        var saved = new List<AppSettings>();
        var state = CreateState(
            new AppSettings { IsEnabled = true, CorrectOnlyOnImeOn = false },
            saveSettings: saved.Add);

        state.ToggleEnabled();

        Assert.False(state.IsEnabled);
        Assert.Equal("IMEひらがなガード（無効）", state.TooltipText);
        var setting = Assert.Single(saved);
        Assert.False(setting.IsEnabled);
        Assert.False(setting.CorrectOnlyOnImeOn);
    }

    [Fact]
    public void ToggleEnabled_FromDisabled_EnablesAndSavesExpectedSettings()
    {
        var saved = new List<AppSettings>();
        var state = CreateState(
            new AppSettings { IsEnabled = false, CorrectOnlyOnImeOn = true },
            saveSettings: saved.Add);

        state.ToggleEnabled();

        Assert.True(state.IsEnabled);
        Assert.Equal("IMEひらがなガード（有効）", state.TooltipText);
        var setting = Assert.Single(saved);
        Assert.True(setting.IsEnabled);
        Assert.True(setting.CorrectOnlyOnImeOn);
    }

    [Fact]
    public void UseAlwaysMode_FromTransitionMode_SwitchesAndSavesExpectedSettings()
    {
        var saved = new List<AppSettings>();
        var state = CreateState(
            new AppSettings { IsEnabled = true, CorrectOnlyOnImeOn = true },
            saveSettings: saved.Add);

        state.UseAlwaysMode();

        Assert.False(state.CorrectOnlyOnImeOn);
        Assert.True(state.CorrectAlways);
        var setting = Assert.Single(saved);
        Assert.True(setting.IsEnabled);
        Assert.False(setting.CorrectOnlyOnImeOn);
    }

    [Fact]
    public void UseTransitionMode_FromAlwaysMode_SwitchesAndSavesExpectedSettings()
    {
        var saved = new List<AppSettings>();
        var state = CreateState(
            new AppSettings { IsEnabled = false, CorrectOnlyOnImeOn = false },
            saveSettings: saved.Add);

        state.UseTransitionMode();

        Assert.True(state.CorrectOnlyOnImeOn);
        Assert.False(state.CorrectAlways);
        var setting = Assert.Single(saved);
        Assert.False(setting.IsEnabled);
        Assert.True(setting.CorrectOnlyOnImeOn);
    }

    [Fact]
    public void UseAlwaysMode_WhenAlreadyAlways_DoesNotSave()
    {
        var saved = new List<AppSettings>();
        var state = CreateState(
            new AppSettings { IsEnabled = true, CorrectOnlyOnImeOn = false },
            saveSettings: saved.Add);

        state.UseAlwaysMode();

        Assert.False(state.CorrectOnlyOnImeOn);
        Assert.Empty(saved);
    }

    [Fact]
    public void UseTransitionMode_WhenAlreadyTransition_DoesNotSave()
    {
        var saved = new List<AppSettings>();
        var state = CreateState(
            new AppSettings { IsEnabled = true, CorrectOnlyOnImeOn = true },
            saveSettings: saved.Add);

        state.UseTransitionMode();

        Assert.True(state.CorrectOnlyOnImeOn);
        Assert.Empty(saved);
    }

    [Fact]
    public void ToggleStartWithWindows_WhenRegistrationSucceeds_FlipsState()
    {
        bool? requested = null;
        var state = CreateState(
            new AppSettings { IsEnabled = true, CorrectOnlyOnImeOn = true },
            isStartupRegistered: () => false,
            setStartupRegistered: next =>
            {
                requested = next;
                return true;
            });

        state.ToggleStartWithWindows();

        Assert.True(requested);
        Assert.True(state.StartWithWindows);
    }

    [Fact]
    public void ToggleStartWithWindows_WhenRegistrationSucceedsFromRegistered_Unregisters()
    {
        bool? requested = null;
        var state = CreateState(
            new AppSettings { IsEnabled = true, CorrectOnlyOnImeOn = true },
            isStartupRegistered: () => true,
            setStartupRegistered: next =>
            {
                requested = next;
                return true;
            });

        state.ToggleStartWithWindows();

        Assert.False(requested);
        Assert.False(state.StartWithWindows);
    }

    [Fact]
    public void ToggleStartWithWindows_WhenRegistrationFails_DoesNotFlipFromUnregistered()
    {
        bool? requested = null;
        var state = CreateState(
            new AppSettings { IsEnabled = true, CorrectOnlyOnImeOn = true },
            isStartupRegistered: () => false,
            setStartupRegistered: next =>
            {
                requested = next;
                return false;
            });

        state.ToggleStartWithWindows();

        Assert.True(requested);
        Assert.False(state.StartWithWindows);
    }

    [Fact]
    public void ToggleStartWithWindows_WhenRegistrationFails_DoesNotFlipFromRegistered()
    {
        bool? requested = null;
        var state = CreateState(
            new AppSettings { IsEnabled = true, CorrectOnlyOnImeOn = true },
            isStartupRegistered: () => true,
            setStartupRegistered: next =>
            {
                requested = next;
                return false;
            });

        state.ToggleStartWithWindows();

        Assert.False(requested);
        Assert.True(state.StartWithWindows);
    }

    private static TrayState CreateState(
        AppSettings settings,
        Func<bool>? isStartupRegistered = null,
        Func<bool, bool>? setStartupRegistered = null,
        Action<AppSettings>? saveSettings = null)
    {
        // Always inject delegates so tests never touch the real
        // settings.json file or the HKCU Run registry key.
        return new TrayState(
            settings,
            isStartupRegistered ?? (() => false),
            setStartupRegistered ?? (_ => true),
            saveSettings ?? (_ => { }));
    }
}
