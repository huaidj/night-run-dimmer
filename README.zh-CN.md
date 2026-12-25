# Night Run Dimmer

[English](README.md) · 简体中文 · [下载 v0.2.1](https://github.com/huaidj/night-run-dimmer/releases/download/v0.2.1/NightRunDimmer-v0.2.1-win-x64.zip) · [发行页面](https://github.com/huaidj/night-run-dimmer/releases/tag/v0.2.1)

![Night Run Dimmer 应用图标](assets/AppIcon.png)

**给夜间长时间运行 AI 或 agent 任务的 Windows 用户：调暗每一块已连接的屏幕，并让电脑保持唤醒。**

版本 `0.2.1` · Windows 10/11 x64 · MIT 许可

```mermaid
flowchart TD
    UI["MainForm<br/>窗口、托盘、Ctrl+Shift+D"] -->|"滑块、复选框、Night 75%"| APPLY["ApplyDim()"]
    APPLY --> OM["OverlayManager"]
    OM -->|"每个已连接屏幕一个遮罩"| OV["DimOverlayForm<br/>置顶黑色、点击穿透、0–90% 不透明度"]
    APPLY --> PM["PowerManager<br/>SetPreventSleep()"]
    APPLY -->|"启用 Hardware DDC/CI：800 毫秒防抖"| MB["MonitorBrightnessService<br/>后台 Task"]
    MB -->|"dxva2：读取原值并写入目标"| MON["支持亮度控制的物理显示器"]
    APPLY -->|"500 毫秒防抖"| ST["AppSettings<br/>settings.json"]
    UI -->|"Restore"| RS["RestoreAll()"]
    RS --> OM
    RS --> PM
    RS -->|"后台 Task"| MB
```

## 下载与第一次运行

| 平台 | 发行文件 | 大小 | SHA-256 |
| --- | --- | --- | --- |
| Windows 10/11 x64 | [NightRunDimmer-v0.2.1-win-x64.zip](https://github.com/huaidj/night-run-dimmer/releases/download/v0.2.1/NightRunDimmer-v0.2.1-win-x64.zip) | 59 MiB | `46f38e2bac463db465a23768aa31976f46d462ab92191492e52ffb036441ada2` |

1. 下载 ZIP，可选校验：

   ```powershell
   Get-FileHash .\NightRunDimmer-v0.2.1-win-x64.zip -Algorithm SHA256
   ```

   输出应与上表的 SHA-256 一致。

2. 解压到任意目录，运行其中的 `NightRunDimmer.exe`。没有安装包；发行版 EXE 是自带 .NET 8 运行时的单文件构建，不需要另外安装 .NET。它没有代码签名，Windows SmartScreen 可能提示。ZIP 里还包含 `LICENSE` 和 `CHANGELOG.md`。
3. 窗口打开后托盘会出现图标。使用全新的设置文件时，视觉调暗、DDC/CI 和保持唤醒都处于关闭状态。点击 **Night 75%**（简体中文界面为 **夜间 75%**）：所有已连接屏幕盖上 75% 的黑色遮罩，状态栏显示 `Visual dim applies to N screen(s). Hardware DDC/CI is off.`（简体中文界面显示 `视觉调暗已应用于 N 个屏幕。硬件 DDC/CI 已关闭。`），程序开始让系统保持唤醒。点击 **Restore**（**恢复**）移除遮罩并解除保持唤醒；用 **Exit**（**退出**）退出。

> [!NOTE]
> 程序界面可在 **语言** 下拉框中即时切换：**自动（跟随系统）**、**简体中文**、**English**。“自动”按 Windows 用户显示语言解析：`zh-CN`、`zh-Hans*`、`zh-SG` 与 `zh` 使用简体中文；繁体中文（`zh-TW`、`zh-HK`、`zh-MO`、`zh-Hant*`）及其他所有语言因为没有繁体中文目录而回退到 English。选择保存在 `UiLanguage` 字段中。已发布的 v0.2.1 下载包包含语言选择器。本文档提供英文和简体中文两个版本。

## 系统要求

- **Windows 10 或 Windows 11，64 位。** 仓库列出的最低版本是 Windows 10。目前只发布 `win-x64` 文件，没有 ARM64、32 位、macOS 或 Linux 构建。
- **发行 ZIP：** 不需要另外安装 .NET。没有安装包，也不需要管理员步骤。
- **从源码构建：** Windows 10/11 x64，以及 .NET 8 SDK 或更高版本。仓库里的发布命令生成框架依赖的 EXE，运行它的机器需要 .NET 8 Desktop Runtime。
- **硬件 DDC/CI（可选）：** 显示器需要通过 Windows DDC/CI 暴露亮度控制。不支持该能力的显示器会被跳过，视觉调暗仍然可用。
- **快捷键：** 程序运行期间会全局注册 `Ctrl+Shift+D`。

## 工作原理

- **全屏视觉调暗。** 为 `Screen.AllScreens` 中的每个屏幕创建一个置顶、点击穿透的黑色窗口。`Dim N%`（简体中文界面显示 `调暗 N%`）滑块把不透明度设为 0%–90%（0% 透明，90% 接近全黑），全新设置的默认值是 65%。这是软件调暗，不改变显示器背光。
- **硬件 DDC/CI（可选）。** 通过 Windows DDC/CI（`dxva2.dll`）尝试调整显示器真实亮度，只处理报告支持亮度能力的显示器。调暗 N% 对应 `100 − N`% 的硬件目标，所以启用 DDC/CI 后点 **Night 75%** 会请求 25% 亮度。写入做 800 毫秒防抖并在后台执行；每台显示器第一次读到的值会记下来供 **Restore** 使用。
- **保持系统唤醒。** 勾选期间以 `ES_CONTINUOUS`、`ES_SYSTEM_REQUIRED` 和 `ES_DISPLAY_REQUIRED` 调用 `SetThreadExecutionState`。**Restore** 和退出会解除。
- **托盘与快捷键。** `Ctrl+Shift+D` 切换视觉调暗；关闭窗口会隐藏到托盘；托盘菜单包含 **Open**（打开）、**Toggle dim  Ctrl+Shift+D**（切换调暗  Ctrl+Shift+D）、**Night 75%**（夜间 75%）、**Restore**（恢复）和 **Exit**（退出）。
- **设置。** 改动 500 毫秒后保存到 `%AppData%\NightRunDimmer\settings.json`，启动时加载，包括视觉调暗和保持唤醒状态。字段为 `DimPercent`、`VisualDimEnabled`、`HardwareBrightnessEnabled`、`PreventSleepEnabled` 和 `UiLanguage`（默认 `"auto"`，可选 `"zh-CN"` 或 `"en"`；无法识别的值会归一化为 `"auto"`）。旧版本写出的设置文件没有 `UiLanguage` 时，其余值保持不变并以“自动”启动。切换语言会立即保存。文件缺失或无法读取时回退到默认值（65%，所有选项关闭）。

## 控件说明

下表同时列出 English / 简体中文界面的文字；后文沿用英文界面文字。

| 控件（English / 简体中文） | 作用 |
| --- | --- |
| **Night 75%** / **夜间 75%** | 把滑块设为 75，打开 **All-screen visual dim**（**全屏视觉调暗**）和 **Keep system awake**（**保持系统唤醒**）并应用；不会打开 **Hardware DDC/CI**（**硬件 DDC/CI**）。 |
| **Restore** / **恢复** | 取消勾选 **All-screen visual dim**，移除遮罩，解除保持唤醒，并在后台恢复此前记录的 DDC/CI 亮度。它不会取消勾选 **Keep system awake** 或 **Hardware DDC/CI**，详见[限制与安全](#限制与安全)。 |
| **All-screen visual dim** / **全屏视觉调暗** | 按当前滑块值启用或关闭每个屏幕的黑色遮罩。 |
| **Hardware DDC/CI** / **硬件 DDC/CI** | 可选的硬件亮度。勾选后，滑块还会排入 `100 − 调暗值`% 的硬件亮度。 |
| **Keep system awake** / **保持系统唤醒** | 勾选期间保持系统和显示器唤醒。 |
| **Language** / **语言** | 在 **Auto (system)** / **自动（跟随系统）**、**简体中文** 与 **English** 之间即时切换界面，并把规范值写入 `UiLanguage` 后立即保存。切换只按当前状态重绘文本和状态栏，不调用 `ApplyDim()`、不碰遮罩，也不排队硬件亮度写入。重新选择“自动”时会重新解析。 |
| **Dim** / **调暗** 滑块 | 0–90%；设置遮罩不透明度；开启 DDC/CI 时也决定硬件目标。 |
| **Exit** / **退出** | 保存设置、移除遮罩、解除保持唤醒并退出；不会恢复硬件亮度。 |
| `Ctrl+Shift+D` | 切换 **All-screen visual dim** / **全屏视觉调暗**；其他选项保持原状态。 |

## 常见场景

- **夜间跑 agent。** 启动 `NightRunDimmer.exe`，点 **Night 75%** 后放着不管。需要看清屏幕时按 `Ctrl+Shift+D` 临时关掉遮罩，再按一次恢复调暗。早上点 **Restore**，等状态栏给出结果，再点 **Exit**；如果希望下次启动也保持关闭，按[限制与安全](#限制与安全)里的顺序清除选项。
- **显示器不支持 DDC/CI。** 不要勾选 **Hardware DDC/CI**。视觉调暗使用 `Screen.AllScreens`，覆盖 Windows 报告的每一块屏幕，不只是主屏。
- **调整真实背光。** 勾选 **Hardware DDC/CI** 后拖动滑块，再看状态栏。例如 `Hardware target 25%: 1/1 changed, 0 failed.`（简体中文界面为 `硬件目标 25%：已更改 1/1，失败 0。`）；如果显示 `0/0 changed`，说明当前没有显示器暴露亮度控制。建议先用较小的调暗值，确认显示器有响应，并确认 **Restore** 能恢复。
- **长时间编译、渲染或 agent 任务。** 勾选 **Keep system awake**，或直接使用 **Night 75%**。任务结束后用 **Restore** 解除。
- **多屏增减。** Windows 报告显示变化时程序会刷新遮罩，此外每 15 秒刷新一次，新增或移除的屏幕会被识别。所有屏幕共用一个调暗值。

## 限制与安全

- **视觉调暗只是遮罩。** 上限为 90%（不透明度限制在 0–90），不会关闭显示器或改变背光。置顶遮罩可以盖在普通窗口之上，但之后打开的置顶窗口可能盖住它。
- **退出不会恢复 DDC/CI 亮度。** 原始亮度快照只在内存里，只有 **Restore** 会恢复。点 **Exit**、程序崩溃或强制结束进程，都会让显示器停留在程序最后写入的亮度。请在退出前用 **Restore** 并等状态栏结果；如果程序已经退出，用显示器按键或 Windows 显示设置恢复。**Exit 还会保存当前设置。** 退出时仍勾选的选项会在下次启动时再次生效：**All-screen visual dim** 会恢复，**Keep system awake** 会恢复；如果 **Hardware DDC/CI** 仍勾选，程序会再次写入硬件目标，并把当时读到的显示器亮度记成新的恢复点。如果退出前没有点过 **Restore**，这个“原值”就是已经调暗后的值。要彻底停止并让下次启动保持关闭，请按下面的顺序操作。
- **Restore 不是状态重置。** 它会关闭遮罩并解除保持唤醒，但 **Keep system awake** 和 **Hardware DDC/CI** 的勾选状态不变。之后只要再动滑块或复选框，`ApplyDim()` 就可能重新启用这些选项。要彻底停下并让下次启动保持关闭：先取消勾选 **Hardware DDC/CI**（这会取消尚未执行的硬件写入），再取消勾选 **Keep system awake**，点 **Restore**，等状态栏给出恢复结果，然后 **Exit**。也可以在 **Restore** 后退出并删除 `settings.json`，让下次启动使用默认值。
- **DDC/CI 是尽力而为。** 有些显示器不提供亮度控制、响应慢或忽略写入。状态栏会显示尝试、成功和失败的数量；程序不会提前列出支持亮度的显示器。恢复值以显示器描述为键，因此报告相同描述的同型号显示器不会被分别记录。仓库交接文档记录：没有在真实硬件上逐台验证 DDC/CI 写入与恢复。
- **不检查快捷键是否注册成功。** 程序没有检查 `RegisterHotKey` 的返回值。如果 `Ctrl+Shift+D` 已被其他程序占用，这个快捷键会静默失效且不报错；请改用复选框或托盘菜单。
- **保持唤醒只是请求。** 它请求 Windows 保持系统和显示器唤醒，不会更改电源计划，也不会覆盖系统策略、合盖动作或睡眠按钮设置。
- **没有开机自启、自动更新、分屏调暗或繁体中文界面。** 界面内的 **Language**（**语言**）下拉框支持运行时切换（自动 / 简体中文 / English）。“自动”读取 Windows 用户显示语言（不是区域格式）：`zh-CN`、`zh-Hans*`、`zh-SG` 与 `zh` 显示简体中文；`zh-TW`、`zh-HK`、`zh-MO`、`zh-Hant*` 及其他所有语言因为没有繁体中文目录而回退到 English。“自动”只在启动时和重新选择“自动”时求值；程序运行期间不监听系统语言变化。没有安装包，也没有代码签名；设置是纯 JSON。
- **测试状态。** 仓库没有自动化 WinForms 界面测试。新增了零 NuGet 依赖的纯逻辑检查工程 `tests\UiStrings.Checks`，覆盖目录完整性、占位符一致性、语言解析、设置归一化、旧 `settings.json` 兼容性，以及源码守卫（例如切换语言绝不调用 `ApplyDim()`）。2026-05-07 的交接文档记录了 `dotnet build` 和发布成功，以及启动后的 EXE 保持响应；但接手阶段没有再次手动验证 **Night 75%**、逐台 DDC/CI 写入或硬件恢复。2026-12-25 的 v0.2.1 发行流程重新跑过检查（`UiStrings.Checks: 23 passed, 0 failed`）并做了真窗口冒烟：构建出的 EXE 以响应正常的窗口连续运行 30 分钟以上，UI 自动化导出确认了运行时语言选择器与本地化文案（zh-CN 系统上界面为简体中文，状态栏显示「3 个 Windows 屏幕」）。逐台 DDC/CI 硬件写入、**Night 75%** 覆盖层调暗与硬件恢复仍未人工复核。请把硬件亮度视为实验性功能。仓库没有真实截图，文首图片只是应用图标。

## 从源码构建

需要 Windows 10/11 x64 和 [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) 或更高版本。

```powershell
git clone --depth 1 https://github.com/huaidj/night-run-dimmer.git
Set-Location night-run-dimmer
dotnet build
dotnet run --project .\tests\UiStrings.Checks\UiStrings.Checks.csproj -c Release
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:PublishReadyToRun=false
```

克隆命令会检出默认分支（当前源码）。可执行文件输出到 `bin\Release\net8.0-windows\win-x64\publish\NightRunDimmer.exe`。该发布命令与仓库一致，生成框架依赖的单文件，运行它的机器需要 .NET 8 Desktop Runtime；v0.2.1 的发行文件则是自包含构建，由 `v0.2.1` 标签构建，包含语言选择器；要复现旧版纯英文源码，在克隆命令中加 `--branch v0.2.0`。检查工程没有 NuGet 依赖，不启动界面也不接触显示器，通过时打印 `UiStrings.Checks: N passed, 0 failed`，任一检查失败则以非零退出码结束。

应用图标由 `tools\Generate-AppIcon.ps1` 生成，输出到 `assets\`：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\Generate-AppIcon.ps1
```

## 卸载与回退

- **卸载。** 取消勾选 **Hardware DDC/CI** 和 **Keep system awake**，点 **Restore**，等状态栏给出结果，然后 **Exit**。删除解压出的目录（以及你创建的桌面快捷方式）；要移除保存的设置，再删除 `%AppData%\NightRunDimmer\`。如果保留设置文件，之后再次运行程序时这些选项会重新生效。没有安装包、卸载登记项或开机自启项需要处理。
- **重置设置。** 退出程序后删除 `%AppData%\NightRunDimmer\settings.json`。下次启动恢复默认值：滑块 65%，所有选项关闭。
- **回退。** v0.2.1 是最新版本。要撤销一次尝试，用 **Restore**、退出，然后删除目录和设置文件；要降级到旧版纯英文构建，从发行页面重新下载 v0.2.0 的 ZIP 即可。

## 帮助与贡献

- **问题反馈：** [github.com/huaidj/night-run-dimmer/issues](https://github.com/huaidj/night-run-dimmer/issues)。请附上程序版本（`0.2.1`）、Windows 版本、屏幕数量、是否启用 DDC/CI（以及显示器型号）、操作步骤和状态栏文字。截图和日志中请去掉个人信息和私有路径。
- **参与贡献：** 源码在 `MainForm.cs`、`UiStrings.cs`（界面文本目录与语言偏好规则）、`OverlayManager.cs`、`DimOverlayForm.cs`、`MonitorBrightnessService.cs`、`PowerManager.cs`、`AppSettings.cs` 和 `Program.cs`；纯逻辑检查在 `tests\UiStrings.Checks`。请保持 DDC/CI 默认关闭、硬件写入在后台防抖执行，并把界面文字以两种语言放进 `UiStrings.cs`。不要提交 `bin/`、`obj/` 或 `release/`（已被忽略）。改动行为或界面文字前请先开 issue。背景和已知缺口见 [CHANGELOG.md](CHANGELOG.md) 和维护者交接文档 [HANDOFF_20260507.md](HANDOFF_20260507.md)。

## 许可与署名

[MIT](LICENSE) © 2026 yutianyu111602-glitch。项目没有第三方 NuGet 包；应用图标由本仓库自己的脚本生成；程序使用 .NET 8 Windows Forms 运行时。

© 2026 坏DJ
