# Changelog

## Unreleased

- Fixed an unhandled `UnauthorizedAccessException` that could terminate the app when `%AppData%\NightRunDimmer\settings.json` could not be written. Settings saves now use an atomic temp-file replacement, report failure without throwing, keep the current session's changes active, and show a non-blocking status warning. Startup no longer saves settings when nothing changed.

## 0.2.1 - 2026-12-25

- Added runtime UI language switching with a **Language** selector: Auto (system), 简体中文, and English. Auto uses the Windows user display language (Simplified Chinese for `zh`, `zh-CN*`, `zh-Hans*`, `zh-SG*`; English for Traditional Chinese and every other language).
- Added `UiLanguage` (`"auto"` by default, `"zh-CN"`, or `"en"`) to `settings.json`. Older settings files without the field keep their values and start in Auto; unknown values normalize to `"auto"`.
- Added `UiStrings.cs`: a single English / Simplified Chinese catalogue for all user-visible text. Status and hardware-brightness state are now stored as state and re-rendered in the current language instead of frozen strings; switching language never calls `ApplyDim()` or touches overlays or hardware.
- Fixed the tray balloon body that was always shown in Chinese.
- Added accessible names/descriptions for the dim slider, status line, and language selector.
- Updated tray menu items when the language changes.
- Adjusted the layout (default 460×420, minimum 420×410, 96-DPI baseline scaling) so the language row and the info/status panel fit and the three options wrap.
- Added the zero-NuGet `tests/UiStrings.Checks` logic checks (20 checks) for catalogue completeness, placeholders, language resolution, settings compatibility, and source guards.
- Updated `README.md` and `README.zh-CN.md` for the language setting and the testing limits.
- Released `v0.2.1` with a self-contained win-x64 ZIP including the runtime language selector.

## 0.2.0 - 2026-05-07

- Added custom app, window, tray, and shortcut icon.
- Added version metadata for published Windows executable.
- Moved DDC/CI hardware brightness writes to a debounced background path.
- Removed UI-thread DDC/CI polling to keep the window responsive.
- Added settings persistence, tray behavior, `Ctrl+Shift+D`, and keep-awake support.

## 0.1.0 - 2026-05-07

- Initial WinForms desktop app.
- Added all-screen click-through visual dim overlays.
- Added optional DDC/CI hardware brightness support.
