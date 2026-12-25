<div align="center">

<img src="assets/readme/logo.svg" alt="ClairSnap 图标" width="52" height="52" />

<h1>ClairSnap</h1>

<p><strong>安静常驻在 Windows 托盘里的原生截图小工具。</strong><br />一键冻屏框选，随即复制、置顶贴图、离线提取文字，或在选区旁流式翻译。</p>

<p><strong>简体中文</strong> · <a href="README.en.md">English</a> &nbsp;·&nbsp; <a href="#快速开始">快速开始</a> · <a href="#快捷键">快捷键</a> · <a href="#架构与隐私">架构与隐私</a> · <a href="#从源码构建">源码构建</a></p>

<p>
  <a href="https://github.com/Timetraveler0624/ClairSnap/releases/latest"><img src="https://img.shields.io/github/v/release/Timetraveler0624/ClairSnap?style=flat-square&color=343434&labelColor=262626" alt="GitHub Release" /></a>
  <a href="https://github.com/Timetraveler0624/ClairSnap/actions/workflows/release.yml"><img src="https://img.shields.io/github/actions/workflow/status/Timetraveler0624/ClairSnap/release.yml?style=flat-square&label=build&labelColor=262626" alt="Build Status" /></a>
  <img src="https://img.shields.io/badge/Windows-10%202004%2B%20x64-343434?style=flat-square&labelColor=262626" alt="Windows 10 2004+ x64" />
  <a href="LICENSE"><img src="https://img.shields.io/github/license/Timetraveler0624/ClairSnap?style=flat-square&color=343434&labelColor=262626" alt="MIT License" /></a>
</p>

</div>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/hero-zh.dark.svg" />
  <img src="assets/readme/hero-zh.light.svg" alt="ClairSnap 冻屏框选、悬浮贴图与离线 OCR 流式翻译界面示意图" width="900" />
</picture>

## 快速开始

**前置条件**：Windows 10 2004（Build 19041）或更高版本，64 位（x64）。

1. 前往 [GitHub Releases](https://github.com/Timetraveler0624/ClairSnap/releases/latest) 下载单文件可执行程序（同页提供 `SHA256SUMS.txt` 校验）：

| 版本 | 体积 | 适用场景 |
|:--|:--|:--|
| `ClairSnap-x.y.z-win-x64.exe` | 约 130 MB | 自带运行时，下载即用 |
| `ClairSnap-x.y.z-win-x64-lite.exe` | 约 25 MB | 需已安装 [.NET 10 桌面运行时](https://dotnet.microsoft.com/download/dotnet/10.0) |

2. 免安装，把 exe 放到任意目录双击运行。程序会静默常驻在系统托盘（不弹出主窗口）；右键托盘图标可打开设置或勾选「开机自启」（挪动 exe 路径后，下次启动会自动刷新自启项）。
3. 按 `Alt + Shift + A` 框选截图，或选中任意程序里的文字后按 `Alt + Q` 划词翻译。

> [!NOTE]
> 发布文件目前未做代码签名。首次双击时，Windows SmartScreen 可能提示“Windows 已保护你的电脑”，点击 **更多信息 → 仍要运行** 即可。

**OCR 语言包**：ClairSnap 调用系统自带的离线 OCR，中文 Windows 通常已预装中文与英文。如需识别日语、韩语等其他语种，在「设置 → 时间和语言 → 语言和区域」中添加对应语言并勾选“光学字符识别”。

## 为什么做它，以及它不做什么

日常在 Windows 上看文档、对照设计稿、读英文网页时，最高频的动作往往只有三件：截一块钉在手边、从图里把字抠出来、顺手看懂一段话。ClairSnap 把这几步收进一个不打扰人的原生 WinForms 小工具里：

- **常驻轻到几乎无感**：无 Electron 外壳、零第三方 NuGet 依赖，常驻托盘时私有内存约 **12 MB**。
- **开箱免费，也能接入自有模型**：默认即可用微软 / 谷歌网页翻译，随时可切到 DeepSeek、OpenAI、Gemini、OpenRouter、硅基流动或本地 Ollama。
- **把高频细节做踏实**：跨不同缩放比的多块显示器框选和拖动贴图不漂移；中英混排 OCR 自动叠用英文引擎纠正纯西文行与全角标点；识别出原文已是目标语言时自动反向转译（目标非英文时转成英文，目标是英文时转成系统语言）。

**ClairSnap 刻意不做什么：**

- **只支持 Windows 10/11 (x64)**：深度依赖 WinForms 与 `Windows.Media.Ocr`，目前没有 macOS 或 Linux 移植计划。
- **不做涂鸦标注、长截图拼接或录屏**：如果你需要箭头马赛克编辑器或录屏工作流，Snipaste、PixPin 或 ShareX 会更合适。

## 核心能力与翻译引擎

- **冻屏截图**：`Alt + Shift + A` 或左键点击托盘图标。框选后可拖动移位或拉动 8 锚点微调；未框选时双击或按 `Enter` 直接截取鼠标所在整屏。
- **复制与保存**：双击、`Enter` 或 `Ctrl+C` 复制到剪贴板；`Ctrl+S` 保存为 PNG / JPEG，并自动记住上次保存目录。
- **置顶贴图**：`Ctrl+P` 或点工具条「贴图」，把选区钉在所有窗口最上层，适合抄数字或对照稿件。滚轮围绕鼠标位置缩放，`Ctrl` + 滚轮调透明度，`Ctrl+0` 还原 100%；多张贴图可在右键或托盘菜单一键全部关闭。
- **离线 OCR**：基于 `Windows.Media.Ocr` 本地识别，2× 放大提升小字识别率，按行间距自动保留空行分段；「自动」模式优先中文引擎，遇到纯西文行自动用英文引擎纠偏。
- **选区旁流式翻译与划词翻译**：识别后在选区旁直接流式输出译文，支持 10 种目标语言（简中、繁中、英、日、韩、法、德、西、俄、葡）与自动双向互译；原文可随时修改，按 `Ctrl+Enter` 重翻。任意程序里选中长文按 `Alt + Q` 即可划词翻译。

| 引擎 | 使用条件 | 机制与说明 |
|:--|:--|:--|
| **免费机翻**（默认） | 开箱即用，免 Key | 优先调用 Edge 内置微软翻译接口，失败时自动回退至 Google 网页翻译。两者均为非官方公开接口，若后续接口变动，可在设置里切到大模型。 |
| **大模型**（OpenAI 兼容） | API Key 或本地模型 | 内置 DeepSeek、OpenAI、Gemini、OpenRouter、硅基流动、Ollama（本地）预设，支持拉取 `/models` 列表与 `reasoning_effort`（不兼容时自动回退重试）。每个服务商独立保存 Key 与模型；本地 Ollama / LM Studio 免填 Key，文字全程不出本机。 |

## 快捷键

| 场景 | 按键 | 作用 |
|:--|:--|:--|
| 全局 | `Alt + Shift + A` | 截图 |
| 全局 | `Alt + Q` | 翻译当前选中的文字 |
| 截图时 | 左键双击 / `Enter` | 未框选时截鼠标所在整屏，已框选时复制 |
| 截图时 | `Ctrl+C` / `Ctrl+S` / `Ctrl+P` | 复制 / 保存 / 置顶贴图 |
| 截图时 | 右键 | 有选区时清除选区，无选区时退出 |
| 截图时 | `Esc` | 退出 |
| 贴图上 | 滚轮 / `Ctrl` + 滚轮 / `Ctrl+0` | 缩放 / 调透明度 / 原始大小 |
| 贴图上 | `Ctrl+C` / `Ctrl+S` | 复制贴图 / 保存贴图 |
| 贴图上 | 右上角 `×` / 双击 / `Esc` | 关闭当前贴图 |
| 结果窗口 | `Ctrl+Enter` / `Esc` | 重新翻译 / 关闭窗口 |

两个全局快捷键都可在设置窗口重新录制；在「划词翻译」快捷键框内按 `Backspace` 或 `Delete` 可清空并禁用该热键。

## 架构与隐私

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/pipeline-zh.dark.svg" />
  <img src="assets/readme/pipeline-zh.light.svg" alt="ClairSnap 数据流向与本地隐私边界示意图" width="900" />
</picture>

- **图片永不出本机**：截图、贴图和 OCR 全程在本地完成；翻译时只把识别出的**纯文字**发给你选定的引擎。
- **凭据账户级加密**：设置保存于 `%APPDATA%\ClairSnap\settings.json`（临时文件原子写回），API Key 经 Windows DPAPI 加密，仅当前 Windows 用户可解密。
- **划词不毁剪贴板**：划词翻译会等快捷键松开后通过 `SendInput` 模拟 `Ctrl+C` 读取选中文字，随后原样恢复常见格式（文本、RTF、HTML、图片、文件列表）的剪贴板内容。
- **最小化日志**：错误日志写至 `%APPDATA%\ClairSnap\log.txt`，只记录异常信息，不含 API Key 或识别文本。
- **干净卸载**：从托盘退出（若开过「开机自启」先取消勾选），删除 exe 与 `%APPDATA%\ClairSnap` 目录即可，无残留服务。

## 从源码构建

**前置条件**：Windows 10/11 (x64) 及 [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)。

```powershell
# 构建自包含单文件版本（输出至 dist/ClairSnap.exe）
dotnet publish ClairSnap.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o dist

# 或构建轻量版（输出至 dist-lite/ClairSnap.exe，需目标机已装 .NET 10 Desktop Runtime）
dotnet publish ClairSnap.csproj -c Release -r win-x64 --self-contained false `
  -p:PublishSingleFile=true -p:DebugType=none -o dist-lite
```

> [!NOTE]
> 构建脚本刻意关闭了单文件压缩（`EnableCompressionInSingleFile`）：开启压缩虽然能让自包含 exe 缩小一半以上，但启动时需要将程序集解压进内存，常驻内存会多占约 40 MB。对全天挂在托盘里的工具而言，省内存比省硬盘更有价值。

<details>
<summary>源码结构（14 个核心 C# 文件，零第三方 NuGet 依赖）</summary>

| 文件 | 职责 |
|:--|:--|
| `Program.cs` | 单实例互斥、二次启动托盘提醒与全局异常兜底 |
| `TrayApp.cs` | 托盘菜单、开机自启切换、串联截图 / 贴图 / 翻译 / 设置 |
| `CaptureOverlay.cs` | 跨多屏混合 DPI 冻屏、框选、8 锚点调整与悬浮工具条 |
| `PinForm.cs` | 置顶贴图、不动点滚轮缩放、透明度调节与右键菜单 |
| `ResultForm.cs` | 提取文字与流式翻译结果窗口、窗口尺寸持久化 |
| `Ocr.cs` | `Windows.Media.Ocr` 封装、2× 放大、段落还原与中英混排纠偏 |
| `Translator.cs` | 免费机翻（Edge → Google 回退）与 OpenAI 兼容流式翻译 |
| `Selection.cs` | 划词时模拟 `Ctrl+C` 读取选中文本并恢复剪贴板 |
| `Settings.cs` / `SettingsForm.cs` | DPAPI 加密持久化、多服务商独立 Profile 与设置界面 |
| `Hotkey.cs` | `WM_HOTKEY` 全局快捷键监听与冲突提示录入框 |
| `L.cs` | 中英双语界面文本、10 种目标语言与自动双向互译映射 |
| `Ui.cs` / `Log.cs` | 炭灰暖白主题控件、DPI 图标加载与错误日志 |

</details>

## 署名与许可证

由 [团子](https://www.dangolab.com) & 澄澄创作。

团子出的主意，澄澄写的代码。澄澄（Clair）是团子的 AI 伙伴，名字里的 Clair 就是她。

基于 [MIT](LICENSE) 许可证开源。
