# Night Run Dimmer

English · [简体中文](README.zh-CN.md) · [Download v0.2.1](https://github.com/huaidj/night-run-dimmer/releases/download/v0.2.1/NightRunDimmer-v0.2.1-win-x64.zip) · [Release page](https://github.com/huaidj/night-run-dimmer/releases/tag/v0.2.1)

![Night Run Dimmer app icon](assets/AppIcon.png)

**A Windows tray tool for people running long AI or agent jobs overnight: it dims every connected screen and keeps the PC awake.**

Version `0.2.1` · Windows 10/11 x64 · MIT License

```mermaid
flowchart TD
    UI["MainForm<br/>window, tray, Ctrl+Shift+D"] -->|"slider, checkboxes, Night 75%"| APPLY["ApplyDim()"]
    APPLY --> OM["OverlayManager"]
    OM -->|"one overlay per connected screen"| OV["DimOverlayForm<br/>topmost black, click-through, 0–90% opacity"]
    APPLY --> PM["PowerManager<br/>SetPreventSleep()"]
    APPLY -->|"Hardware DDC/CI on: 800 ms debounce"| MB["MonitorBrightnessService<br/>background Task"]
    MB -->|"dxva2: read original and write target"| MON["Physical monitors<br/>with brightness support"]
    APPLY -->|"500 ms debounce"| ST["AppSettings<br/>settings.json"]
    UI -->|"Restore"| RS["RestoreAll()"]
    RS --> OM
    RS --> PM
    RS -->|"background Task"| MB
```

## Download and first run

| Platform | Release asset | Size | SHA-256 |
| --- | --- | --- | --- |
| Windows 10/11 x64 | [NightRunDimmer-v0.2.1-win-x64.zip](https://github.com/huaidj/night-run-dimmer/releases/download/v0.2.1/NightRunDimmer-v0.2.1-win-x64.zip) | 59 MiB | `46f38e2bac463db465a23768aa31976f46d462ab92191492e52ffb036441ada2` |

1. Download the ZIP and optionally verify it:

   ```powershell
   Get-FileHash .\NightRunDimmer-v0.2.1-win-x64.zip -Algorithm SHA256
   ```

   The output should match the SHA-256 above.

2. Extract the ZIP to any folder and run `NightRunDimmer.exe` from it. There is no installer; the release EXE is a self-contained .NET 8 single-file build, so no separate .NET install is needed. It is not code-signed, so Windows SmartScreen may warn. The ZIP also contains `LICENSE` and `CHANGELOG.md`.
3. The window opens with a tray icon. With a fresh settings file, visual dim, DDC/CI, and keep-awake start off. Click **Night 75%**: every connected screen gets a 75% black overlay, the status line shows `Visual dim applies to N screen(s). Hardware DDC/CI is off.`, and the app starts keeping the system awake. Click **Restore** to remove the overlay and release keep-awake; use **Exit** to quit.

> [!NOTE]
> The application UI can be switched at runtime from the **Language** selector: **Auto (system)**, **简体中文**, or **English**. Auto follows the Windows user display language: `zh-CN`, `zh-Hans*`, `zh-SG`, and plain `zh` use Simplified Chinese; Traditional Chinese (`zh-TW`, `zh-HK`, `zh-MO`, `zh-Hant*`) and all other languages fall back to English because there is no Traditional Chinese catalogue. The choice is saved as `UiLanguage`. The choice is saved as `UiLanguage`. The published v0.2.1 download includes the language selector. This README is available in English and Simplified Chinese.

## Requirements

- **Windows 10 or 11, 64-bit.** Windows 10 is the minimum listed by the repository. Only a `win-x64` asset is published; there are no ARM64, 32-bit, macOS, or Linux builds.
- **Release ZIP:** no separate .NET install is needed. There is no installer and no administrator step.
- **Build from source:** Windows 10/11 x64 and .NET 8 SDK or newer. The repository's publish command builds a framework-dependent EXE, which needs the .NET 8 Desktop Runtime on the machine that runs it.
- **Hardware DDC/CI (optional):** a monitor that exposes brightness control through Windows DDC/CI. Monitors without it are skipped; visual dimming still works.
- **Hotkey:** `Ctrl+Shift+D` is registered globally while the app is running.

## How it works

- **All-screen visual dim.** Creates one topmost, click-through black window per screen in `Screen.AllScreens`. The `Dim N%` slider sets opacity from 0% to 90% (0% is clear, 90% is nearly black); the fresh default is 65%. This is software dimming, not a monitor backlight change.
- **Hardware DDC/CI (optional).** Tries real monitor brightness through Windows DDC/CI (`dxva2.dll`) and only attempts monitors that report brightness capability. A dim value of N% targets `100 − N`% hardware brightness, so **Night 75%** asks for 25% if DDC/CI is enabled. Writes are debounced for 800 ms and run in the background; the first value read per monitor is remembered for **Restore**.
- **Keep system awake.** While checked, calls `SetThreadExecutionState` with `ES_CONTINUOUS`, `ES_SYSTEM_REQUIRED`, and `ES_DISPLAY_REQUIRED`. **Restore** and exit release it.
- **Tray and hotkey.** `Ctrl+Shift+D` toggles visual dim; closing the window hides it to the tray; the tray menu has **Open**, **Toggle dim  Ctrl+Shift+D**, **Night 75%**, **Restore**, and **Exit**.
- **Settings.** Saved to `%AppData%\NightRunDimmer\settings.json` 500 ms after a change and loaded at startup, including visual dim and keep-awake state. Fields: `DimPercent`, `VisualDimEnabled`, `HardwareBrightnessEnabled`, `PreventSleepEnabled`, and `UiLanguage` (`"auto"` by default, `"zh-CN"`, or `"en"`; unknown values normalize to `"auto"`). A settings file from an older version without `UiLanguage` keeps its other values and starts in Auto. Changing the language saves immediately. A missing or unreadable file falls back to defaults (65%, all options off).

## Controls

| Control | What it does |
| --- | --- |
| **Night 75%** | Sets the slider to 75, turns on **All-screen visual dim** and **Keep system awake**, and applies them. It does not turn on **Hardware DDC/CI**. |
| **Restore** | Unchecks **All-screen visual dim**, removes the overlays, releases keep-awake, and restores DDC/CI brightness captured earlier (in the background). It does not uncheck **Keep system awake** or **Hardware DDC/CI**; see [Limits and safety](#limits-and-safety). |
| **All-screen visual dim** | Enables or disables the per-screen black overlays at the slider value. |
| **Hardware DDC/CI** | Opt-in hardware brightness. When checked, the slider also queues hardware brightness at `100 − dim`%. |
| **Keep system awake** | Keeps the system and display awake while checked. |
| **Language** | Switches the UI immediately between **Auto (system)**, **简体中文**, and **English**, and saves the canonical preference to `UiLanguage`. It only re-renders text and the saved status in the new language; it does not call `ApplyDim()`, touch the overlays, or queue hardware brightness writes. Auto is re-evaluated when you select it. |
| **Dim** slider | 0–90%; sets overlay opacity and, when DDC/CI is on, the hardware target. |
| **Exit** | Saves settings, removes overlays, releases keep-awake, and quits. It does not restore hardware brightness. |
| `Ctrl+Shift+D` | Toggles **All-screen visual dim**; the other options keep their state. |

## Common scenarios

- **Overnight agent run.** Start `NightRunDimmer.exe`, click **Night 75%**, and leave it. Press `Ctrl+Shift+D` when you need to see the screen without the overlay; press it again to bring the dimming back. In the morning, click **Restore**, wait for the status message, then **Exit**. If you want the next launch to start off too, clear the saved options as described in [Limits and safety](#limits-and-safety).
- **A monitor without DDC/CI.** Leave **Hardware DDC/CI** unchecked. Visual dim uses `Screen.AllScreens`, so it covers every screen Windows reports, not just the primary one.
- **Real backlight brightness.** Check **Hardware DDC/CI** and move the slider, then read the status line, for example `Hardware target 25%: 1/1 changed, 0 failed.` If it reports `0/0 changed`, no connected monitor exposed brightness control. Start with a small dim value, confirm the monitor responds, and confirm **Restore** puts it back.
- **Long build, render, or agent job.** Check **Keep system awake** or use **Night 75%**. Use **Restore** to release it when the job ends.
- **Multi-monitor changes.** The app refreshes overlays when Windows reports a display change and every 15 seconds, so screens added or removed are picked up. One dim value applies to all screens.

## Limits and safety

- **Visual dim is an overlay.** 90% is the maximum (opacity is clamped to 0–90). It does not turn the monitor off or change its backlight. A topmost overlay can sit above normal windows, but a newer always-on-top window can cover it.
- **Exit does not restore DDC/CI brightness.** The original brightness snapshot lives only in memory and is restored only by **Restore**. **Exit**, a crash, or a forced kill leaves the monitor at the last brightness the app wrote. Use **Restore** before exiting and wait for its status line; if the app is gone, reset brightness with the monitor's buttons or Windows display settings. **Exit also saves your settings.** Whatever is still checked at exit is applied again at the next launch: **All-screen visual dim** returns, **Keep system awake** returns, and if **Hardware DDC/CI** is still checked, the app writes the hardware target again and records the monitor's brightness at that moment as its new restore point. If you did not click **Restore** before exiting, that baseline is the already-dimmed value. Follow the stop order below to leave the next launch off.
- **Restore is one-shot.** It turns the overlay off and releases keep-awake, but the **Keep system awake** and **Hardware DDC/CI** checkboxes stay as they were. Any later slider or checkbox change calls `ApplyDim()` and can re-apply them. To stop completely and leave the next launch off: uncheck **Hardware DDC/CI** (this cancels any queued hardware write), uncheck **Keep system awake**, click **Restore**, wait for the restore result, then **Exit**. Alternatively, exit after **Restore** and delete `settings.json` so the next launch starts with defaults.
- **DDC/CI is best-effort.** Some monitors do not expose brightness, respond slowly, or ignore writes. The status line shows how many monitors were attempted, changed, or failed. The app does not list supported monitors in advance. Restore values are keyed by monitor description, so identical models reporting the same description are not tracked separately. The repository handoff records that per-monitor DDC/CI writes and restore were not verified on real hardware.
- **Hotkey ownership is not checked.** The app does not check whether `RegisterHotKey` succeeded. If another program already owns `Ctrl+Shift+D`, the hotkey does nothing and shows no error; use the checkbox or tray menu.
- **Keep-awake is a request.** It asks Windows to keep the system and display awake. It does not change power plans or override Windows policies, lid-close actions, or sleep-button settings.
- **No auto-start, updater, per-monitor dim, or Traditional Chinese UI.** The in-app **Language** selector changes the UI at runtime (Auto / 简体中文 / English). Auto reads the Windows user display language (not the regional format): `zh-CN`, `zh-Hans*`, `zh-SG`, and `zh` show Simplified Chinese; `zh-TW`, `zh-HK`, `zh-MO`, `zh-Hant*`, and every other language fall back to English because there is no Traditional Chinese catalogue. Auto is evaluated at startup and when you select Auto again; the app does not watch for system language changes while running. There is no installer or code signing; settings are plain JSON.
- **Testing status.** There is no automated WinForms UI test suite. A zero-dependency pure-logic check project, `tests\UiStrings.Checks`, covers catalogue completeness, placeholder parity, language resolution, settings normalization, legacy `settings.json` compatibility, and source guards (for example, that switching language never calls `ApplyDim()`). The 2026-05-07 handoff records a successful `dotnet build` and publish and a started EXE that stayed responsive; it did not re-verify **Night 75%**, per-monitor DDC/CI writes, or hardware restore by hand. The 2026-12-25 v0.2.1 release run re-ran the checks with `UiStrings.Checks: 23 passed, 0 failed` and smoke-tested the real window: the built EXE ran with a live, responding window for 30+ minutes, and a UI-automation dump confirmed the runtime language selector and localized labels (Simplified Chinese UI on a zh-CN system, a `3 Windows screens` status). Per-monitor DDC/CI hardware writes, **Night 75%** overlay dimming, and hardware restore are still not re-verified by hand. Treat hardware brightness as experimental. No real screenshot is included in this repository; the image at the top is the app icon.

## Build from source

Requirements: Windows 10/11 x64 and the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or newer.

```powershell
git clone --depth 1 https://github.com/huaidj/night-run-dimmer.git
Set-Location night-run-dimmer
dotnet build
dotnet run --project .\tests\UiStrings.Checks\UiStrings.Checks.csproj -c Release
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:PublishReadyToRun=false
```

The clone command checks out the default branch (current source). The executable is written to `bin\Release\net8.0-windows\win-x64\publish\NightRunDimmer.exe`. The publish command matches the repository and produces a framework-dependent single file, so the target machine needs the .NET 8 Desktop Runtime. The published v0.2.1 asset is self-contained instead and was built from the `v0.2.1` tag, which includes the language selector; add `--branch v0.2.0` to the clone command to reproduce the older English-only source. The check project has no NuGet dependencies, does not start the GUI or touch displays, prints `UiStrings.Checks: N passed, 0 failed`, and exits non-zero on any failure.

The app icon is generated from `tools\Generate-AppIcon.ps1`; outputs go to `assets\`:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\Generate-AppIcon.ps1
```

## Uninstall and rollback

- **Uninstall.** Uncheck **Hardware DDC/CI**, uncheck **Keep system awake**, click **Restore**, wait for its status line, then **Exit**. Delete the extracted folder and any desktop shortcut you made, then delete `%AppData%\NightRunDimmer\` to remove saved settings; if you keep the settings file, the saved options apply again if the app is run later. There is no installer, uninstall entry, or auto-start entry to remove.
- **Reset settings.** Exit the app, then delete `%AppData%\NightRunDimmer\settings.json`. The next launch starts with defaults: slider 65%, all options off.
- **Rollback.** v0.2.1 is the latest release. To undo an experiment, use **Restore**, exit, and delete the folder and settings file. To downgrade to the older English-only build, download the v0.2.0 ZIP from the release page.

## Help and contributing

- **Issues:** [github.com/huaidj/night-run-dimmer/issues](https://github.com/huaidj/night-run-dimmer/issues). Include the app version (`0.2.1`), Windows version, number of screens, whether DDC/CI was enabled (and the monitor model), steps, and the status-line text. Remove personal data and private paths from screenshots and logs.
- **Contributing:** The source is in `MainForm.cs`, `UiStrings.cs` (UI text catalogue and language preference rules), `OverlayManager.cs`, `DimOverlayForm.cs`, `MonitorBrightnessService.cs`, `PowerManager.cs`, `AppSettings.cs`, and `Program.cs`; pure-logic checks live in `tests\UiStrings.Checks`. Keep DDC/CI opt-in and hardware writes debounced in the background, and put user-visible text in `UiStrings.cs` in both languages. Do not commit `bin/`, `obj/`, or `release/` (they are ignored). Open an issue before changing behavior or UI text. See [CHANGELOG.md](CHANGELOG.md) and the maintainer handoff [HANDOFF_20260507.md](HANDOFF_20260507.md) (Chinese) for background and known gaps.

## License and credits

[MIT](LICENSE) © 2026 yutianyu111602-glitch. The project has no third-party NuGet packages; the app icon is generated by this repository's own script. The app uses .NET 8 Windows Forms.

© 2026 坏DJ
