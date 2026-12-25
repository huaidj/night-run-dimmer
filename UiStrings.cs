using System.Globalization;

namespace NightRunDimmer;

internal enum UiLanguage
{
    SimplifiedChinese,
    English,
}

internal enum UiTextKey
{
    AppTitle,
    HeaderTitle,
    TrayTitle,
    TrayBalloonTitle,
    DimValue,
    VisualDimOption,
    HardwareOption,
    KeepAwakeOption,
    Ready,
    SettingsSaveFailed,
    ButtonNight75,
    ButtonRestore,
    ButtonExit,
    TrayOpen,
    TrayToggleDim,
    TrayBalloonText,
    HardwareOff,
    HardwareQueued,
    HardwareApplying,
    HardwareTarget,
    HardwareFailed,
    HardwareRestoreFailed,
    HardwareNoSnapshot,
    HardwareRestored,
    Restoring,
    DimOnStatus,
    DimOffStatus,
    MonitorSummary,
    LanguageLabel,
    LanguageAuto,
    LanguageZhCn,
    LanguageEnglish,
    A11yDimSlider,
    A11yDimSliderDescription,
    A11yStatus,
    A11yLanguage,
    A11yLanguageDescription,
}

/// <summary>
/// UI text catalogue. Pure .NET so the checks project can link this file without WinForms.
/// </summary>
internal static class UiStrings
{
    public static readonly IReadOnlyDictionary<UiTextKey, (string En, string ZhCn)> Catalog =
        new Dictionary<UiTextKey, (string En, string ZhCn)>
        {
            [UiTextKey.AppTitle] = ("Night Run Dimmer", "Night Run Dimmer"),
            [UiTextKey.HeaderTitle] = ("Night Run Dimmer", "Night Run Dimmer"),
            [UiTextKey.TrayTitle] = ("Night Run Dimmer", "Night Run Dimmer"),
            [UiTextKey.TrayBalloonTitle] = ("Night Run Dimmer", "Night Run Dimmer"),
            [UiTextKey.DimValue] = ("Dim {0}%", "调暗 {0}%"),
            [UiTextKey.VisualDimOption] = ("All-screen visual dim", "全屏视觉调暗"),
            [UiTextKey.HardwareOption] = ("Hardware DDC/CI", "硬件 DDC/CI"),
            [UiTextKey.KeepAwakeOption] = ("Keep system awake", "保持系统唤醒"),
            [UiTextKey.Ready] = ("Ready.", "就绪。"),
            [UiTextKey.SettingsSaveFailed] =
                ("Settings could not be saved. Changes apply to this session only.",
                    "设置无法保存。更改仅在本次会话生效。"),
            [UiTextKey.ButtonNight75] = ("Night 75%", "夜间 75%"),
            [UiTextKey.ButtonRestore] = ("Restore", "恢复"),
            [UiTextKey.ButtonExit] = ("Exit", "退出"),
            [UiTextKey.TrayOpen] = ("Open", "打开"),
            [UiTextKey.TrayToggleDim] = ("Toggle dim  Ctrl+Shift+D", "切换调暗  Ctrl+Shift+D"),
            [UiTextKey.TrayBalloonText] =
                ("Still running in the tray. Double-click the tray icon to open.", "仍在托盘运行。双击托盘图标可打开。"),
            [UiTextKey.HardwareOff] = ("Hardware DDC/CI is off.", "硬件 DDC/CI 已关闭。"),
            [UiTextKey.HardwareQueued] = ("Hardware queued: {0}%.", "硬件亮度已排队：{0}%。"),
            [UiTextKey.HardwareApplying] = ("Hardware applying {0}%...", "正在应用硬件亮度 {0}%..."),
            [UiTextKey.HardwareTarget] =
                ("Hardware target {0}%: {1}/{2} changed, {3} failed.", "硬件目标 {0}%：已更改 {1}/{2}，失败 {3}。"),
            [UiTextKey.HardwareFailed] = ("Hardware failed: {0}", "硬件操作失败：{0}"),
            [UiTextKey.HardwareRestoreFailed] = ("Hardware restore failed: {0}", "硬件恢复失败：{0}"),
            [UiTextKey.HardwareNoSnapshot] = ("No hardware brightness snapshot was active.", "当前没有生效的硬件亮度快照。"),
            [UiTextKey.HardwareRestored] =
                ("Restored hardware brightness on {0}/{1} monitor(s).", "已恢复 {0}/{1} 台显示器的硬件亮度。"),
            [UiTextKey.Restoring] =
                ("Restoring visual dim. Hardware restore is running in the background.", "正在恢复视觉调暗。硬件恢复正在后台运行。"),
            [UiTextKey.DimOnStatus] = ("Visual dim applies to {0} screen(s). {1}", "视觉调暗已应用于 {0} 个屏幕。{1}"),
            [UiTextKey.DimOffStatus] = ("Visual dim off. {0}", "视觉调暗已关闭。{0}"),
            [UiTextKey.MonitorSummary] =
                ("{0} Windows screen(s). DDC/CI is opt-in and runs in background.", "{0} 个 Windows 屏幕。DDC/CI 默认关闭，并在后台运行。"),
            [UiTextKey.LanguageLabel] = ("Language", "语言"),
            [UiTextKey.LanguageAuto] = ("Auto (system)", "自动（跟随系统）"),
            [UiTextKey.LanguageZhCn] = ("简体中文", "简体中文"),
            [UiTextKey.LanguageEnglish] = ("English", "English"),
            [UiTextKey.A11yDimSlider] = ("Dim level", "调暗程度"),
            [UiTextKey.A11yDimSliderDescription] =
                ("Adjusts the visual dim level from 0 to 90 percent. Ctrl+Shift+D toggles visual dim.",
                    "在 0% 到 90% 之间调整视觉调暗程度。Ctrl+Shift+D 切换视觉调暗。"),
            [UiTextKey.A11yStatus] = ("Status", "状态"),
            [UiTextKey.A11yLanguage] = ("Interface language", "界面语言"),
            [UiTextKey.A11yLanguageDescription] =
                ("Auto follows the Windows display language. Simplified Chinese and English apply immediately.",
                    "“自动”跟随 Windows 显示语言；简体中文与 English 立即生效。"),
        };

    public static string Get(UiLanguage language, UiTextKey key, params object?[] args)
    {
        if (!Catalog.TryGetValue(key, out var text))
        {
            throw new ArgumentOutOfRangeException(nameof(key), key, "Unknown UI text key.");
        }

        var template = language == UiLanguage.SimplifiedChinese ? text.ZhCn : text.En;
        return string.Format(CultureInfo.InvariantCulture, template, args);
    }
}

/// <summary>
/// Persisted preference values ("auto" | "zh-CN" | "en") and the Auto resolution rule.
/// </summary>
internal static class UiPreference
{
    public const string Auto = "auto";
    public const string ZhCn = "zh-CN";
    public const string En = "en";

    /// <summary>Trims and canonicalizes a preference; anything unsupported becomes "auto".</summary>
    public static string Normalize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return Auto;

        var trimmed = raw.Trim();
        if (trimmed.Equals(Auto, StringComparison.OrdinalIgnoreCase)) return Auto;
        if (trimmed.Equals(ZhCn, StringComparison.OrdinalIgnoreCase)) return ZhCn;
        if (trimmed.Equals(En, StringComparison.OrdinalIgnoreCase)) return En;
        return Auto;
    }

    /// <summary>
    /// Resolves the effective UI language. Explicit preferences win.
    /// Auto uses <paramref name="uiCulture"/> when supplied; otherwise it follows
    /// CultureInfo.CurrentUICulture (the Windows user UI language), then
    /// CultureInfo.InstalledUICulture when that name is empty, then English.
    /// Simplified Chinese is used for zh, zh-CN*, zh-Hans* and zh-SG*;
    /// Traditional Chinese (zh-TW, zh-HK, zh-MO, zh-Hant*) and every other
    /// language fall back to English because there is no Traditional Chinese catalogue.
    /// </summary>
    public static UiLanguage Resolve(string? preference, CultureInfo? uiCulture = null)
    {
        var normalized = Normalize(preference);
        if (normalized == ZhCn) return UiLanguage.SimplifiedChinese;
        if (normalized == En) return UiLanguage.English;

        if (uiCulture is not null) return ResolveCulture(uiCulture);

        var culture = CultureInfo.CurrentUICulture;
        if (string.IsNullOrEmpty(culture.Name)) culture = CultureInfo.InstalledUICulture;
        return ResolveCulture(culture);
    }

    private static UiLanguage ResolveCulture(CultureInfo culture)
    {
        var name = culture.Name;
        if (string.IsNullOrEmpty(name)) return UiLanguage.English;

        if (name.Equals("zh", StringComparison.OrdinalIgnoreCase)) return UiLanguage.SimplifiedChinese;
        if (StartsWith(name, "zh-CN")) return UiLanguage.SimplifiedChinese;
        if (StartsWith(name, "zh-Hans")) return UiLanguage.SimplifiedChinese;
        if (StartsWith(name, "zh-SG")) return UiLanguage.SimplifiedChinese;
        return UiLanguage.English;
    }

    private static bool StartsWith(string name, string prefix)
    {
        if (!name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
        return name.Length == prefix.Length || name[prefix.Length] == '-';
    }
}
