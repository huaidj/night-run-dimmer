using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using NightRunDimmer;

namespace NightRunDimmer.Checks;

/// <summary>
/// Zero-NuGet pure-logic checks for the UI language catalogue, preference resolution,
/// AppSettings compatibility, and a few source guards on MainForm.cs.
/// This project never instantiates a Form and never calls any hardware or overlay API.
/// </summary>
internal static class Program
{
    private static readonly Regex PlaceholderPattern =
        new(@"\{(\d+)(?:[^}]*)\}", RegexOptions.CultureInvariant);

    private static readonly Regex CjkPattern =
        new(@"[\u3400-\u4dbf\u4e00-\u9fff]", RegexOptions.CultureInvariant);

    private static int passed;
    private static int failed;

    private static int Main()
    {
        Check("catalogue: every enum key has non-empty en and zh-CN text and count matches", () =>
        {
            var keys = Enum.GetValues<UiTextKey>();
            Equal(keys.Length, keys.Distinct().Count(), "distinct enum keys");
            Equal(keys.Length, UiStrings.Catalog.Count, "catalogue count");
            foreach (var key in keys)
            {
                True(UiStrings.Catalog.TryGetValue(key, out var text), $"missing catalogue entry {key}");
                True(!string.IsNullOrWhiteSpace(text.En), $"{key} has empty en text");
                True(!string.IsNullOrWhiteSpace(text.ZhCn), $"{key} has empty zh-CN text");
            }
        });

        Check("catalogue: placeholders match between languages and format with sample arguments", () =>
        {
            var sampleArgs = new object?[] { 1, 2, 3, 4, 5 };
            foreach (var (key, text) in UiStrings.Catalog)
            {
                var enPlaceholders = PlaceholderIndices(text.En);
                var zhPlaceholders = PlaceholderIndices(text.ZhCn);
                True(enPlaceholders.SequenceEqual(zhPlaceholders),
                    $"{key}: en placeholders [{string.Join(",", enPlaceholders)}] != zh-CN [{string.Join(",", zhPlaceholders)}]");
                True(enPlaceholders.All(i => i < sampleArgs.Length),
                    $"{key}: placeholder index {enPlaceholders.DefaultIfEmpty(-1).Max()} is outside the sample-argument range");

                foreach (var language in new[] { UiLanguage.English, UiLanguage.SimplifiedChinese })
                {
                    string formatted;
                    try
                    {
                        formatted = UiStrings.Get(language, key, sampleArgs);
                    }
                    catch (Exception ex)
                    {
                        throw new CheckException($"{key} ({language}) threw {ex.GetType().Name}: {ex.Message}");
                    }

                    True(!formatted.Contains('{') && !formatted.Contains('}'),
                        $"{key} ({language}) left an unformatted brace: {formatted}");
                }
            }
        });

        Check("catalogue: English entries contain no Chinese except the 简体中文 language option", () =>
        {
            foreach (var (key, text) in UiStrings.Catalog)
            {
                if (key == UiTextKey.LanguageZhCn) continue;
                True(!CjkPattern.IsMatch(text.En), $"{key} English text contains CJK characters: {text.En}");
            }
        });

        Check("catalogue: zh-CN entries actually differ from English for translatable keys", () =>
        {
            var brandKeys = new[]
            {
                UiTextKey.AppTitle, UiTextKey.HeaderTitle, UiTextKey.TrayTitle, UiTextKey.TrayBalloonTitle,
                UiTextKey.LanguageZhCn, UiTextKey.LanguageEnglish,
            };
            foreach (var (key, text) in UiStrings.Catalog)
            {
                if (brandKeys.Contains(key) || key == UiTextKey.HardwareOption) continue;
                True(!string.Equals(text.En, text.ZhCn, StringComparison.Ordinal),
                    $"{key} zh-CN text is identical to English");
            }
        });

        Check("catalogue: formatting substitutes numbers with invariant culture", () =>
        {
            Equal("Dim 65%", UiStrings.Get(UiLanguage.English, UiTextKey.DimValue, 65), "en DimValue");
            Equal("调暗 65%", UiStrings.Get(UiLanguage.SimplifiedChinese, UiTextKey.DimValue, 65), "zh DimValue");
            Equal("Hardware target 25%: 1/2 changed, 1 failed.",
                UiStrings.Get(UiLanguage.English, UiTextKey.HardwareTarget, 25, 1, 2, 1), "en HardwareTarget");
            Equal("硬件目标 25%：已更改 1/2，失败 1。",
                UiStrings.Get(UiLanguage.SimplifiedChinese, UiTextKey.HardwareTarget, 25, 1, 2, 1), "zh HardwareTarget");
            Equal("Hardware failed: boom",
                UiStrings.Get(UiLanguage.English, UiTextKey.HardwareFailed, "boom"), "en HardwareFailed detail");
            Equal("硬件操作失败：boom",
                UiStrings.Get(UiLanguage.SimplifiedChinese, UiTextKey.HardwareFailed, "boom"), "zh HardwareFailed detail");
        });

        Check("catalogue: unknown key throws ArgumentOutOfRangeException", () =>
        {
            Throws<ArgumentOutOfRangeException>(
                () => UiStrings.Get(UiLanguage.English, (UiTextKey)(-1)), "Get with unknown key");
        });

        Check("resolve: Auto maps Simplified Chinese cultures to SimplifiedChinese", () =>
        {
            foreach (var culture in new[] { "zh-CN", "zh-Hans-CN", "zh-Hans", "zh-SG", "zh" })
            {
                ExpectAuto(culture, UiLanguage.SimplifiedChinese);
            }
        });

        Check("resolve: Auto maps English cultures to English", () =>
        {
            foreach (var culture in new[] { "en", "en-US", "en-GB" })
            {
                ExpectAuto(culture, UiLanguage.English);
            }
        });

        Check("resolve: Auto falls back to English for Traditional Chinese and all other languages", () =>
        {
            foreach (var culture in new[] { "zh-TW", "zh-Hant-TW", "zh-Hant", "zh-HK", "zh-MO", "fr-FR", "de-DE", "ja-JP" })
            {
                ExpectAuto(culture, UiLanguage.English);
            }

            ExpectAuto("", UiLanguage.English); // invariant culture, supplied explicitly
        });

        Check("resolve: explicit preference wins over the Windows UI culture", () =>
        {
            Expect(UiPreference.ZhCn, "zh-CN", UiLanguage.SimplifiedChinese);
            Expect(UiPreference.ZhCn, "en-US", UiLanguage.SimplifiedChinese);
            Expect(UiPreference.ZhCn, "zh-TW", UiLanguage.SimplifiedChinese);
            Expect(UiPreference.En, "en", UiLanguage.English);
            Expect(UiPreference.En, "zh-CN", UiLanguage.English);
            Expect(UiPreference.En, "zh-Hans-CN", UiLanguage.English);
            Expect("EN ", "en-GB", UiLanguage.English);
            Expect(" zh-cn ", "en-US", UiLanguage.SimplifiedChinese);
            Expect("bogus", "zh-CN", UiLanguage.SimplifiedChinese); // invalid -> auto
        });

        Check("resolve: Auto with no culture argument follows the process UI culture rule", () =>
        {
            var current = CultureInfo.CurrentUICulture;
            var expected = string.IsNullOrEmpty(current.Name)
                ? UiPreference.Resolve(UiPreference.Auto, CultureInfo.InstalledUICulture)
                : UiPreference.Resolve(UiPreference.Auto, current);
            Equal(expected, UiPreference.Resolve(UiPreference.Auto), "Auto(null)");
            Equal(expected, UiPreference.Resolve(null), "Auto(null preference)");
            Equal(expected, UiPreference.Resolve("  "), "Auto(whitespace preference)");
        });

        Check("normalize: canonicalizes, trims, and maps unknown values to auto", () =>
        {
            foreach (var raw in new[] { null, "", "   ", "bogus", "zh", "zh-Hans", "zh-TW", "zh-Hant-TW", "en-US", "简体中文", "English" })
            {
                Equal(UiPreference.Auto, UiPreference.Normalize(raw), $"Normalize({Describe(raw)})");
            }

            foreach (var raw in new[] { "auto", "AUTO", " auto ", "Auto" })
            {
                Equal(UiPreference.Auto, UiPreference.Normalize(raw), $"Normalize({Describe(raw)})");
            }

            foreach (var raw in new[] { "zh-CN", " zh-cn ", "ZH-CN", "Zh-Cn" })
            {
                Equal(UiPreference.ZhCn, UiPreference.Normalize(raw), $"Normalize({Describe(raw)})");
            }

            foreach (var raw in new[] { "en", " EN ", "En" })
            {
                Equal(UiPreference.En, UiPreference.Normalize(raw), $"Normalize({Describe(raw)})");
            }

            foreach (var canonical in new[] { UiPreference.Auto, UiPreference.ZhCn, UiPreference.En })
            {
                Equal(canonical, UiPreference.Normalize(canonical), $"round-trip {canonical}");
            }
        });

        Check("AppSettings: defaults and UiLanguage setter normalization", () =>
        {
            var fresh = new AppSettings();
            Equal(UiPreference.Auto, fresh.UiLanguage, "fresh UiLanguage");
            Equal(65, fresh.DimPercent, "fresh DimPercent");
            Equal(false, fresh.VisualDimEnabled, "fresh VisualDimEnabled");
            Equal(false, fresh.HardwareBrightnessEnabled, "fresh HardwareBrightnessEnabled");
            Equal(false, fresh.PreventSleepEnabled, "fresh PreventSleepEnabled");

            fresh.UiLanguage = " EN ";
            Equal("en", fresh.UiLanguage, "setter ' EN '");
            fresh.UiLanguage = "zh-cn";
            Equal("zh-CN", fresh.UiLanguage, "setter 'zh-cn'");
            fresh.UiLanguage = "xx";
            Equal("auto", fresh.UiLanguage, "setter 'xx'");
            fresh.UiLanguage = null!;
            Equal("auto", fresh.UiLanguage, "setter null");
        });

        Check("settings JSON: legacy 4-field file without UiLanguage loads as auto and keeps values", () =>
        {
            const string legacyJson = """
                {
                  "DimPercent": 42,
                  "VisualDimEnabled": true,
                  "HardwareBrightnessEnabled": false,
                  "PreventSleepEnabled": true
                }
                """;
            var loaded = JsonSerializer.Deserialize<AppSettings>(legacyJson);
            True(loaded is not null, "legacy JSON deserialized to null");
            Equal("auto", loaded!.UiLanguage, "legacy UiLanguage");
            Equal(42, loaded.DimPercent, "legacy DimPercent");
            Equal(true, loaded.VisualDimEnabled, "legacy VisualDimEnabled");
            Equal(false, loaded.HardwareBrightnessEnabled, "legacy HardwareBrightnessEnabled");
            Equal(true, loaded.PreventSleepEnabled, "legacy PreventSleepEnabled");

            var reserialized = JsonSerializer.Serialize(loaded);
            using var doc = JsonDocument.Parse(reserialized);
            Equal("auto", doc.RootElement.GetProperty("UiLanguage").GetString(), "reserialized UiLanguage");
            Equal(42, doc.RootElement.GetProperty("DimPercent").GetInt32(), "reserialized DimPercent");
        });

        Check("settings JSON: UiLanguage round-trips as canonical strings", () =>
        {
            foreach (var (written, expected) in new[]
                     {
                         ("zh-CN", "zh-CN"), (" zh-cn ", "zh-CN"), ("ZH-CN", "zh-CN"),
                         ("en", "en"), (" EN ", "en"), ("auto", "auto"), ("AUTO", "auto"),
                     })
            {
                var json = $$"""{"DimPercent":77,"VisualDimEnabled":true,"HardwareBrightnessEnabled":false,"PreventSleepEnabled":false,"UiLanguage":"{{written}}"}""";
                var loaded = JsonSerializer.Deserialize<AppSettings>(json)!;
                Equal(expected, loaded.UiLanguage, $"JSON UiLanguage {Describe(written)}");
                Equal(77, loaded.DimPercent, $"DimPercent with {Describe(written)}");
                Equal(true, loaded.VisualDimEnabled, $"VisualDimEnabled with {Describe(written)}");

                var roundTripped = JsonSerializer.Deserialize<AppSettings>(JsonSerializer.Serialize(loaded))!;
                Equal(expected, roundTripped.UiLanguage, $"round-trip UiLanguage {Describe(written)}");
            }
        });

        Check("settings JSON: invalid UiLanguage values become auto without touching other fields", () =>
        {
            foreach (var raw in new[] { "xx", "", "   ", "zh", "zh-TW", "en-US", "null" })
            {
                var value = raw == "null" ? "null" : $"\"{raw}\"";
                var json = $$"""{"DimPercent":31,"VisualDimEnabled":false,"HardwareBrightnessEnabled":true,"PreventSleepEnabled":true,"UiLanguage":{{value}}}""";
                var loaded = JsonSerializer.Deserialize<AppSettings>(json)!;
                Equal("auto", loaded.UiLanguage, $"invalid JSON UiLanguage {raw}");
                Equal(31, loaded.DimPercent, $"DimPercent with invalid {raw}");
                Equal(true, loaded.HardwareBrightnessEnabled, $"HardwareBrightnessEnabled with invalid {raw}");
                Equal(true, loaded.PreventSleepEnabled, $"PreventSleepEnabled with invalid {raw}");
            }

            // Non-string JSON values must not throw and discard the other settings.
            foreach (var raw in new[] { "123", "true", "[\"en\"]", "{\"value\":\"en\"}" })
            {
                var json = $$"""{"DimPercent":29,"VisualDimEnabled":true,"HardwareBrightnessEnabled":false,"PreventSleepEnabled":true,"UiLanguage":{{raw}}}""";
                var loaded = JsonSerializer.Deserialize<AppSettings>(json)!;
                Equal("auto", loaded.UiLanguage, $"non-string JSON UiLanguage {raw}");
                Equal(29, loaded.DimPercent, $"DimPercent with non-string {raw}");
                Equal(true, loaded.VisualDimEnabled, $"VisualDimEnabled with non-string {raw}");
                Equal(true, loaded.PreventSleepEnabled, $"PreventSleepEnabled with non-string {raw}");
            }
        });

        Check("AppSettings: Save creates the directory, writes valid JSON, and leaves no temp files", () =>
        {
            var root = TempPath();
            try
            {
                var path = Path.Combine(root, "nested", "settings.json");
                var settings = new AppSettings(path)
                {
                    DimPercent = 42,
                    VisualDimEnabled = true,
                    UiLanguage = " EN ",
                };
                True(settings.Save(), "Save should succeed");
                True(settings.LastSaveError is null, "LastSaveError should clear after success");
                True(File.Exists(path), "settings.json was not written");

                var loaded = AppSettings.Load(path);
                Equal(42, loaded.DimPercent, "reloaded DimPercent");
                Equal(true, loaded.VisualDimEnabled, "reloaded VisualDimEnabled");
                Equal("en", loaded.UiLanguage, "reloaded UiLanguage");
                Equal(1, Directory.GetFiles(Path.GetDirectoryName(path)!).Length, "temp files left behind");
            }
            finally
            {
                DeleteTempPath(root);
            }
        });

        Check("AppSettings: read-only target fails safely, preserves the old file, and later saves recover", () =>
        {
            var root = TempPath();
            var path = Path.Combine(root, "settings.json");
            try
            {
                Directory.CreateDirectory(root);
                var original = new AppSettings(path) { DimPercent = 12 };
                True(original.Save(), "initial Save should succeed");
                File.SetAttributes(path, FileAttributes.ReadOnly);

                var blocked = new AppSettings(path) { DimPercent = 83 };
                True(!blocked.Save(), "Save to a read-only target must report failure");
                True(blocked.LastSaveError is UnauthorizedAccessException or IOException,
                    $"unexpected error {blocked.LastSaveError?.GetType().Name ?? "<null>"}");
                Equal(12, AppSettings.Load(path).DimPercent, "existing settings were overwritten");
                Equal(1, Directory.GetFiles(root).Length, "temp files left behind");

                File.SetAttributes(path, FileAttributes.Normal);
                blocked.DimPercent = 84;
                True(blocked.Save(), "Save after restoring write access should succeed");
                True(blocked.LastSaveError is null, "error should clear after recovery");
                Equal(84, AppSettings.Load(path).DimPercent, "recovered DimPercent");
            }
            finally
            {
                if (File.Exists(path)) File.SetAttributes(path, FileAttributes.Normal);
                DeleteTempPath(root);
            }
        });

        Check("AppSettings: an unusable settings directory fails safely", () =>
        {
            var root = TempPath();
            try
            {
                Directory.CreateDirectory(root);
                var blocker = Path.Combine(root, "not-a-directory");
                File.WriteAllText(blocker, "x");
                var blocked = new AppSettings(Path.Combine(blocker, "settings.json")) { DimPercent = 55 };
                True(!blocked.Save(), "Save under a file path must report failure");
                True(blocked.LastSaveError is not null, "failure should be recorded");
            }
            finally
            {
                DeleteTempPath(root);
            }
        });

        Check("source guard: MainForm.cs has no CJK text and no legacy hardcoded UI literals", () =>
        {
            var source = ReadRepoFile("MainForm.cs");
            True(!CjkPattern.IsMatch(source), "MainForm.cs still contains Chinese text; it belongs in UiStrings.cs");

            var forbidden = new[]
            {
                "\"Ready.\"", "\"Hardware DDC/CI is off.\"", "\"All-screen visual dim\"",
                "\"Keep system awake\"", "\"Night 75%\"", "\"Toggle dim", "\"Open\"", "\"Restore\"",
                "\"Exit\"", "$" + "\"Dim {", "\"Dim ", "\"Hardware queued:", "\"Hardware applying",
                "\"Hardware target", "\"Hardware failed: ", "\"Hardware restore failed: ",
                "\"No hardware brightness snapshot", "\"Restored hardware brightness",
                "\"Restoring visual dim", "\"Visual dim applies to", "\"Visual dim off.",
                "\"Windows screen(s). DDC/CI",
            };
            foreach (var literal in forbidden)
            {
                True(!source.Contains(literal, StringComparison.Ordinal), $"MainForm.cs still contains literal {literal}");
            }
        });

        Check("source guard: ApplyUiLanguage re-renders state only and never calls ApplyDim", () =>
        {
            var source = ReadRepoFile("MainForm.cs");
            var body = MethodBody(source, "private void ApplyUiLanguage()");
            foreach (var forbidden in new[]
                     {
                         "ApplyDim(", "BeginHardwareApply", "RestoreAll(", "hardwareApplyTimer", "overlays.",
                         "hardware.", "settingsSaveTimer", "settings.Save(",
                     })
            {
                True(!body.Contains(forbidden, StringComparison.Ordinal),
                    $"ApplyUiLanguage must not reference {forbidden}");
            }

            True(body.Contains("RenderStatus()", StringComparison.Ordinal), "ApplyUiLanguage does not re-render status");
            True(body.Contains("RenderMonitorSummary()", StringComparison.Ordinal),
                "ApplyUiLanguage does not re-render the monitor summary");
            True(body.Contains("TrayBalloonTitle", StringComparison.Ordinal) ||
                 body.Contains("TrayOpen", StringComparison.Ordinal),
                "ApplyUiLanguage does not update tray menu items");
            True(body.Contains("AccessibleName", StringComparison.Ordinal),
                "ApplyUiLanguage does not set accessible names");
        });

        Check("source guard: language selection saves the canonical preference immediately", () =>
        {
            var source = ReadRepoFile("MainForm.cs");
            var body = MethodBody(source, "private void OnLanguageSelected()");
            True(body.Contains("settings.UiLanguage = PreferenceFromIndex(", StringComparison.Ordinal),
                "selection handler does not store the preference");
            True(body.Contains("ApplyUiLanguage();", StringComparison.Ordinal),
                "selection handler does not call ApplyUiLanguage");
            True(body.Contains("settings.Save();", StringComparison.Ordinal),
                "selection handler does not save immediately");
            True(!body.Contains("ApplyDim(", StringComparison.Ordinal),
                "selection handler must not call ApplyDim");
        });

        Check("source guard: tray balloon text comes from the catalogue", () =>
        {
            var source = ReadRepoFile("MainForm.cs");
            True(source.Contains("UiTextKey.TrayBalloonText", StringComparison.Ordinal),
                "MainForm.cs does not use TrayBalloonText");
            True(source.Contains("UiTextKey.TrayBalloonTitle", StringComparison.Ordinal),
                "MainForm.cs does not use TrayBalloonTitle");
            True(!source.Contains("仍在托盘运行", StringComparison.Ordinal),
                "MainForm.cs still contains the old Chinese tray balloon text");
        });

        Console.WriteLine($"UiStrings.Checks: {passed} passed, {failed} failed");
        return failed == 0 ? 0 : 1;
    }

    private static void ExpectAuto(string cultureName, UiLanguage expected)
    {
        var culture = cultureName.Length == 0
            ? CultureInfo.InvariantCulture
            : CultureInfo.GetCultureInfo(cultureName);
        var actual = UiPreference.Resolve(UiPreference.Auto, culture);
        Equal(expected, actual, $"Auto + {cultureName}");
    }

    private static void Expect(string preference, string cultureName, UiLanguage expected)
    {
        var culture = CultureInfo.GetCultureInfo(cultureName);
        var actual = UiPreference.Resolve(preference, culture);
        Equal(expected, actual, $"{preference} + {cultureName}");
    }

    private static List<int> PlaceholderIndices(string template)
    {
        return PlaceholderPattern.Matches(template)
            .Select(match => int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture))
            .Distinct()
            .OrderBy(index => index)
            .ToList();
    }

    private static string Describe(string? value)
    {
        return value is null ? "<null>" : $"'{value}'";
    }

    private static string TempPath()
    {
        return Path.Combine(Path.GetTempPath(), "nrd-checks-" + Guid.NewGuid().ToString("N"));
    }

    private static void DeleteTempPath(string path)
    {
        try
        {
            if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
        }
        catch
        {
            // Best-effort cleanup of test artifacts.
        }
    }

    private static string RepoRoot([CallerFilePath] string sourceFile = "")
    {
        var directory = Path.GetDirectoryName(sourceFile);
        if (string.IsNullOrEmpty(directory)) throw new CheckException("Cannot locate tests directory.");
        return Path.GetFullPath(Path.Combine(directory, "..", ".."));
    }

    private static string ReadRepoFile(string name)
    {
        var path = Path.Combine(RepoRoot(), name);
        if (!File.Exists(path)) throw new CheckException($"Missing repo file {path}");
        return File.ReadAllText(path);
    }

    private static string MethodBody(string source, string signature)
    {
        var signatureIndex = source.IndexOf(signature, StringComparison.Ordinal);
        if (signatureIndex < 0) throw new CheckException($"Method not found: {signature}");
        var openBrace = source.IndexOf('{', signatureIndex + signature.Length);
        if (openBrace < 0) throw new CheckException($"Opening brace not found for {signature}");

        var depth = 0;
        for (var i = openBrace; i < source.Length; i++)
        {
            if (source[i] == '{') depth++;
            else if (source[i] == '}')
            {
                depth--;
                if (depth == 0) return source.Substring(openBrace, i - openBrace + 1);
            }
        }

        throw new CheckException($"Closing brace not found for {signature}");
    }

    private static void Check(string name, Action action)
    {
        try
        {
            action();
            passed++;
            Console.WriteLine($"PASS  {name}");
        }
        catch (Exception ex)
        {
            failed++;
            Console.WriteLine($"FAIL  {name}: {ex.Message}");
        }
    }

    private static void True(bool condition, string message)
    {
        if (!condition) throw new CheckException(message);
    }

    private static void Equal<T>(T expected, T actual, string name)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new CheckException($"{name}: expected <{expected}> but got <{actual}>");
        }
    }

    private static void Throws<TException>(Action action, string name) where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }

        throw new CheckException($"{name}: expected {typeof(TException).Name}");
    }

    private sealed class CheckException : Exception
    {
        public CheckException(string message) : base(message)
        {
        }
    }
}
