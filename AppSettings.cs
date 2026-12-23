using System.Text.Json;
using System.Text.Json.Serialization;

namespace NightRunDimmer;

internal sealed class AppSettings
{
    private static readonly string SettingsDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "NightRunDimmer");

    private static readonly string SettingsPath = Path.Combine(SettingsDirectory, "settings.json");

    private string uiLanguage = UiPreference.Auto;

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

    public static AppSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return new AppSettings();
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath));
            return settings ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public void Save()
    {
        Directory.CreateDirectory(SettingsDirectory);
        var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(SettingsPath, json);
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
