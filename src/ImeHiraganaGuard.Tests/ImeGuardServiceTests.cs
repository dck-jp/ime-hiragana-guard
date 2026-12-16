using System.Reflection;
using ImeHiraganaGuard.Native;
using ImeHiraganaGuard.Services;
using Xunit;

namespace ImeHiraganaGuard.Tests;

public sealed class ImeGuardServiceTests
{
    [Fact]
    public void TryGetCorrectedMode_HalfWidthAlphanumeric_ReturnsTrueAndHiragana()
    {
        // 0x0000 (half-width alphanumeric) -> IME_CMODE_NATIVE | IME_CMODE_FULLSHAPE (0x0009)
        var result = ImeGuardService.TryGetCorrectedMode(0x0000u, out var newMode);

        Assert.True(result);
        Assert.Equal(0x0009u, newMode);
        Assert.Equal(NativeMethods.IME_CMODE_NATIVE | NativeMethods.IME_CMODE_FULLSHAPE, newMode);
    }

    [Fact]
    public void TryGetCorrectedMode_FullWidthAlphanumeric_ReturnsTrueAndHiragana()
    {
        // IME_CMODE_FULLSHAPE (0x0008) -> 0x0009
        var result = ImeGuardService.TryGetCorrectedMode(NativeMethods.IME_CMODE_FULLSHAPE, out var newMode);

        Assert.True(result);
        Assert.Equal(0x0009u, newMode);
    }

    [Fact]
    public void TryGetCorrectedMode_WithAdditionalBits_PreservesThemAndReturns0x0019()
    {
        // 0x0010 (e.g. ROMAN) -> additional bits preserved, 0x0019
        var result = ImeGuardService.TryGetCorrectedMode(0x0010u, out var newMode);

        Assert.True(result);
        Assert.Equal(0x0019u, newMode);
    }

    [Fact]
    public void TryGetCorrectedMode_AlreadyHiragana_ReturnsFalseAndDoesNotChangeMode()
    {
        // 0x0009 (IME_CMODE_NATIVE | IME_CMODE_FULLSHAPE)
        var result = ImeGuardService.TryGetCorrectedMode(0x0009u, out var newMode);

        Assert.False(result);
        Assert.Equal(0x0009u, newMode);
    }

    [Fact]
    public void TryGetCorrectedMode_AlreadyFullWidthKatakana_ReturnsFalseAndDoesNotChangeMode()
    {
        // IME_CMODE_NATIVE | IME_CMODE_KATAKANA | IME_CMODE_FULLSHAPE = 0x000B
        var katakana = NativeMethods.IME_CMODE_NATIVE
                         | NativeMethods.IME_CMODE_KATAKANA
                         | NativeMethods.IME_CMODE_FULLSHAPE;
        Assert.Equal(0x000Bu, katakana);

        var result = ImeGuardService.TryGetCorrectedMode(katakana, out var newMode);

        Assert.False(result);
        Assert.Equal(0x000Bu, newMode);
    }

    [Theory]
    [InlineData(0x0009u)]
    [InlineData(0x000Bu)]
    public void TryGetCorrectedMode_NativeModes_ReturnFalseAndKeepMode(uint currentMode)
    {
        var result = ImeGuardService.TryGetCorrectedMode(currentMode, out var newMode);

        Assert.False(result);
        Assert.Equal(currentMode, newMode);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Tick_WhenDisabled_ResetsStateAndDoesNotProgressToCorrection(bool correctOnlyOnImeOn)
    {
        // Tick(false, ...) returns at the guard before any Win32 correction
        // path, and clears the remembered transition state.
        var service = new ImeGuardService();
        SetPrivateBool(service, "_initialized", true);
        SetPrivateBool(service, "_wasOpen", true);

        var exception = Record.Exception(() => service.Tick(enabled: false, correctOnlyOnImeOn));

        Assert.Null(exception);
        Assert.False(GetPrivateBool(service, "_initialized"));
        Assert.False(GetPrivateBool(service, "_wasOpen"));
    }

    [Fact]
    public void Tick_WhenDisabled_RepeatedCallsDoNotThrow()
    {
        var service = new ImeGuardService();

        var exception = Record.Exception(() =>
        {
            service.Tick(enabled: false, correctOnlyOnImeOn: true);
            service.Tick(enabled: false, correctOnlyOnImeOn: false);
            service.Tick(enabled: false, correctOnlyOnImeOn: true);
        });

        Assert.Null(exception);
        Assert.False(GetPrivateBool(service, "_initialized"));
        Assert.False(GetPrivateBool(service, "_wasOpen"));
    }

    private static void SetPrivateBool(object instance, string fieldName, bool value)
    {
        var field = typeof(ImeGuardService).GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.NotNull(field);
        field!.SetValue(instance, value);
    }

    private static bool GetPrivateBool(object instance, string fieldName)
    {
        var field = typeof(ImeGuardService).GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.NotNull(field);
        return Assert.IsType<bool>(field!.GetValue(instance));
    }
}
