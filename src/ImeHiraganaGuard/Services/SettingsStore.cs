namespace ImeHiraganaGuard.Services;

public sealed class AppSettings
{
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// When true (default), correct only on the IME off→on transition.
    /// When false, keep correcting whenever IME is on and the mode is alphanumeric.
    /// </summary>
    public bool CorrectOnlyOnImeOn { get; set; } = true;
}

internal static class SettingsStore
{
    internal static string FilePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ImeHiraganaGuard",
        "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var json = File.ReadAllText(FilePath);
                return Parse(json);
            }
        }
        catch
        {
            // Keep defaults if the file is missing or unreadable.
        }

        return new AppSettings();
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            var dir = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllText(FilePath, Serialize(settings));
        }
        catch
        {
            // Settings are convenience only; a write failure must not crash the tray app.
        }
    }

    internal static string Serialize(AppSettings settings)
    {
        var isEnabled = settings?.IsEnabled ?? true;
        var correctOnlyOnImeOn = settings?.CorrectOnlyOnImeOn ?? true;
        var nl = Environment.NewLine;
        return $"{{{nl}  \"isEnabled\": {(isEnabled ? "true" : "false")},{nl}  \"correctOnlyOnImeOn\": {(correctOnlyOnImeOn ? "true" : "false")}{nl}}}";
    }

    internal static AppSettings Parse(string json)
    {
        var settings = new AppSettings();
        if (string.IsNullOrEmpty(json))
        {
            return settings;
        }

        if (TryReadBool(json, "\"isEnabled\"", out var isEnabled))
        {
            settings.IsEnabled = isEnabled;
        }

        if (TryReadBool(json, "\"correctOnlyOnImeOn\"", out var correctOnlyOnImeOn))
        {
            settings.CorrectOnlyOnImeOn = correctOnlyOnImeOn;
        }

        return settings;
    }

    private static bool TryReadBool(string json, string quotedKey, out bool value)
    {
        value = false;

        var keyIndex = json.IndexOf(quotedKey, StringComparison.OrdinalIgnoreCase);
        if (keyIndex < 0)
        {
            return false;
        }

        var colonIndex = json.IndexOf(':', keyIndex + quotedKey.Length);
        if (colonIndex < 0)
        {
            return false;
        }

        var pos = colonIndex + 1;
        var span = json.AsSpan();
        while (pos < span.Length && char.IsWhiteSpace(span[pos]))
        {
            pos++;
        }

        var rest = span[pos..];
        if (rest.StartsWith("true", StringComparison.OrdinalIgnoreCase)
            && IsTokenBoundary(rest, "true".Length))
        {
            value = true;
            return true;
        }

        if (rest.StartsWith("false", StringComparison.OrdinalIgnoreCase)
            && IsTokenBoundary(rest, "false".Length))
        {
            value = false;
            return true;
        }

        return false;
    }

    private static bool IsTokenBoundary(ReadOnlySpan<char> rest, int tokenLength)
    {
        if (tokenLength >= rest.Length)
        {
            return true;
        }

        var next = rest[tokenLength];
        return !char.IsLetterOrDigit(next) && next != '_';
    }
}
