using ImeHiraganaGuard.Services;
using Xunit;

namespace ImeHiraganaGuard.Tests;

public sealed class SettingsStoreTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void SerializeThenParse_RestoresAllCombinations(bool isEnabled, bool correctOnlyOnImeOn)
    {
        var settings = new AppSettings
        {
            IsEnabled = isEnabled,
            CorrectOnlyOnImeOn = correctOnlyOnImeOn,
        };

        var parsed = SettingsStore.Parse(SettingsStore.Serialize(settings));

        Assert.Equal(isEnabled, parsed.IsEnabled);
        Assert.Equal(correctOnlyOnImeOn, parsed.CorrectOnlyOnImeOn);
    }

    [Fact]
    public void Parse_SystemTextJsonCamelCaseJson_ParsesCorrectly()
    {
        // Shape produced by System.Text.Json with camelCase naming.
        var parsed = SettingsStore.Parse("{\"isEnabled\":false,\"correctOnlyOnImeOn\":true}");

        Assert.False(parsed.IsEnabled);
        Assert.True(parsed.CorrectOnlyOnImeOn);
    }

    [Fact]
    public void Parse_MixedCaseKeysAndValues_ParsesCorrectly()
    {
        var parsed = SettingsStore.Parse("{\"IsEnabled\": FALSE, \"CorrectOnlyOnImeOn\": True}");

        Assert.False(parsed.IsEnabled);
        Assert.True(parsed.CorrectOnlyOnImeOn);
    }

    [Fact]
    public void Parse_UpperCaseKeysAndValues_ParsesCorrectly()
    {
        var parsed = SettingsStore.Parse("{\"ISENABLED\": False, \"CORRECTONLYONIMEON\": false}");

        Assert.False(parsed.IsEnabled);
        Assert.False(parsed.CorrectOnlyOnImeOn);
    }

    [Fact]
    public void Parse_SingleLineJsonWithoutNewlines_ParsesCorrectly()
    {
        var parsed = SettingsStore.Parse("{\"isEnabled\":false,\"correctOnlyOnImeOn\":false}");

        Assert.False(parsed.IsEnabled);
        Assert.False(parsed.CorrectOnlyOnImeOn);
    }

    [Fact]
    public void Parse_JsonWithUnknownProperties_ParsesKnownProperties()
    {
        var parsed = SettingsStore.Parse(
            "{\"unknownProperty\":123,\"isEnabled\":false,\"extra\":\"x\",\"correctOnlyOnImeOn\":false,\"another\":true}");

        Assert.False(parsed.IsEnabled);
        Assert.False(parsed.CorrectOnlyOnImeOn);
    }

    [Fact]
    public void Parse_EmptyString_ReturnsDefaultsWithoutThrowing()
    {
        var parsed = SettingsStore.Parse("");

        Assert.True(parsed.IsEnabled);
        Assert.True(parsed.CorrectOnlyOnImeOn);
    }

    [Fact]
    public void Parse_BrokenString_ReturnsDefaultsWithoutThrowing()
    {
        var parsed = SettingsStore.Parse("{");

        Assert.True(parsed.IsEnabled);
        Assert.True(parsed.CorrectOnlyOnImeOn);
    }

    [Fact]
    public void Parse_OnlyIsEnabledPresent_UsesDefaultForMissingKey()
    {
        var parsed = SettingsStore.Parse("{\"isEnabled\":false}");

        Assert.False(parsed.IsEnabled);
        Assert.True(parsed.CorrectOnlyOnImeOn);
    }

    [Fact]
    public void Parse_OnlyCorrectOnlyOnImeOnPresent_UsesDefaultForMissingKey()
    {
        var parsed = SettingsStore.Parse("{\"correctOnlyOnImeOn\":false}");

        Assert.True(parsed.IsEnabled);
        Assert.False(parsed.CorrectOnlyOnImeOn);
    }

    [Fact]
    public void Serialize_ContainsCamelCaseKeys()
    {
        var json = SettingsStore.Serialize(new AppSettings { IsEnabled = false, CorrectOnlyOnImeOn = false });

        Assert.Contains("\"isEnabled\": false", json);
        Assert.Contains("\"correctOnlyOnImeOn\": false", json);
    }
}
