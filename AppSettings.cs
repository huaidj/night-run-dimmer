using System.Security;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NightRunDimmer;

internal sealed class AppSettings
{
    private static readonly string DefaultSettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "NightRunDimmer",
        "settings.json");

    private static readonly JsonSerializerOptions SaveOptions = new() { WriteIndented = true };

    private string settingsPath;
    private string uiLanguage = UiPreference.Auto;

    public AppSettings()
        : this(DefaultSettingsPath)
    {
    }

    internal AppSettings(string settingsPath)
    {
        this.settingsPath = settingsPath;
    }

    public int DimPercent { get; set; } = 65;
    public bool VisualDimEnabled { get; set; }
    public bool HardwareBrightnessEnabled { get; set; }
    public bool PreventSleepEnabled { get; set; }

    /// <summary>
    /// Persisted UI language preference: "auto" (default), "zh-CN", or "en".
    /// Invalid values normalize to "auto"; settings files written before this
    /// property existed keep the initial "auto" value.
    /// </summary>
    [JsonConverter(typeof(UiLanguageJsonConverter))]
    public string UiLanguage
    {
        get => uiLanguage;
        set => uiLanguage = UiPreference.Normalize(value);
    }

    /// <summary>Why the most recent save failed, or null when it succeeded.</summary>
    [JsonIgnore]
    public Exception? LastSaveError { get; private set; }

    public static AppSettings Load()
    {
        return Load(DefaultSettingsPath);
    }

    internal static AppSettings Load(string settingsPath)
    {
        try
        {
            if (!File.Exists(settingsPath)) return new AppSettings(settingsPath);
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(settingsPath));
            if (settings is null) return new AppSettings(settingsPath);
            settings.settingsPath = settingsPath;
            return settings;
        }
        catch
        {
            return new AppSettings(settingsPath);
        }
    }

    /// <summary>
    /// Writes the settings file atomically. A save failure (for example, access
    /// denied under a restricted process token, a read-only file, or a full disk)
    /// is recorded in <see cref="LastSaveError"/> instead of escaping into a UI
    /// event handler and terminating the application.
    /// </summary>
    public bool Save()
    {
        try
        {
            SaveCore();
            LastSaveError = null;
            return true;
        }
        catch (Exception ex) when (IsExpectedSaveFailure(ex))
        {
            LastSaveError = ex;
            return false;
        }
    }

    private static bool IsExpectedSaveFailure(Exception ex)
    {
        return ex is UnauthorizedAccessException
            or IOException
            or SecurityException
            or NotSupportedException
            or ArgumentException;
    }

    private void SaveCore()
    {
        var directory = Path.GetDirectoryName(settingsPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(this, SaveOptions);
        var tempPath = settingsPath + "." + Environment.ProcessId + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            // Write beside the destination first, then replace it in one move so
            // a crash or a concurrent launch can never leave a half-written file.
            File.WriteAllText(tempPath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(tempPath, settingsPath, overwrite: true);
        }
        finally
        {
            try
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
            catch
            {
                // Preserve the original save outcome; a stale temp file is harmless.
            }
        }
    }
}

/// <summary>
/// Reads UiLanguage leniently: a non-string JSON value (number, object, ...) must not
/// throw and discard every other setting; it normalizes to "auto" like any other
/// unsupported value. Always writes the canonical string.
/// </summary>
internal sealed class UiLanguageJsonConverter : JsonConverter<string>
{
    public override string Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            return UiPreference.Normalize(reader.GetString());
        }

        reader.Skip();
        return UiPreference.Auto;
    }

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(UiPreference.Normalize(value));
    }
}
