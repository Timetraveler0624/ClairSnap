# ClairSnap

[English](README.md) | 简体中文

常驻在 Windows 托盘里的截图小工具。按一下快捷键，框一块，就能复制、贴在屏幕上、提取文字或者翻译。不用先打开什么大应用，也不用注册账号。

## 能做什么

- **截图**：`Alt + Shift + A`（可以改），或者左键点托盘图标。拖动框选，选区可以挪、可以拉边角调整；回车截鼠标所在的整块屏幕。
- **复制和保存**：双击、回车或 `Ctrl+C` 复制；`Ctrl+S` 存成 PNG / JPEG。
- **贴图**：`Ctrl+P` 或工具条上的「贴图」，把截图钉在所有窗口最上面。拖动挪位置，滚轮缩放，`Ctrl` + 滚轮调透明度，双击或 `Esc` 关掉。抄数字、照着设计稿改东西的时候，不用来回切窗口。
- **提取文字**：用 Windows 自带的离线 OCR，不联网、不花钱。
- **翻译**：先识别文字再翻译，译文在选区旁边流式出来。原文可以改，改完按 `Ctrl+Enter` 重翻。
- **划词翻译**：在任何程序里选中一段文字，按 `Alt + Shift + T`。文字太长、一张截图截不完的时候用它。

常驻时私有内存约 12 MB。

## 翻译引擎

| 引擎 | 需要什么 | 说明 |
|:--|:--|:--|
| 免费机翻（默认） | 什么都不用 | 用 Edge 浏览器内置翻译的微软接口，失败时自动换谷歌翻译。这两个都不是官方公开的 API，以后可能会变；用不了的时候换成大模型即可。 |
| 大模型 | API Key，或者本地模型 | 任何 OpenAI 兼容接口都行。内置预设：DeepSeek、OpenAI、Gemini、OpenRouter、硅基流动、Ollama。本地模型（Ollama、LM Studio）不用填 Key，文字全程不出你的电脑。 |

## 下载

在 [Releases](https://github.com/Timetraveler0624/ClairSnap/releases/latest) 下载最新版：

- `ClairSnap-x.y.z-win-x64.exe`：自带运行环境，下载就能用（约 130 MB）。
- `ClairSnap-x.y.z-win-x64-lite.exe`：小很多，但需要先装 [.NET 10 桌面运行时](https://dotnet.microsoft.com/download/dotnet/10.0)。

不用安装，exe 放在哪儿都行，双击运行。想让它一直在，就在托盘菜单里勾上「开机自启」。

> [!NOTE]
> exe 暂时没有代码签名，第一次运行时 Windows 可能提示“Windows 已保护你的电脑”。点 **更多信息 → 仍要运行** 就好。

**系统要求**：Windows 10 2004（版本 19041）或更高，64 位。

**OCR 语言**：Windows 只能识别已经装了语言包的语言。中文系统一般自带中文和英文。想认别的语言，在「设置 → 时间和语言 → 语言和区域」里添加，并确认装上了它的“光学字符识别”功能。ClairSnap 的设置里可以选识别语言；「自动」会优先用中文，因为中文引擎也认得英文。

## 快捷键

| 在哪 | 按键 | 作用 |
|:--|:--|:--|
| 任何地方 | `Alt + Shift + A` | 截图 |
| 任何地方 | `Alt + Shift + T` | 翻译选中的文字 |
| 截图时 | 回车 / 双击 / `Ctrl+C` | 复制 |
| 截图时 | `Ctrl+S` | 保存 |
| 截图时 | `Ctrl+P` | 贴图 |
| 截图时 | 右键 | 有选区时清掉选区，没有时退出 |
| 截图时 | `Esc` | 退出 |
| 贴图上 | 滚轮 / `Ctrl` + 滚轮 | 缩放 / 透明度 |
| 贴图上 | `Ctrl+0` | 原始大小 |
| 贴图上 | 双击 / `Esc` | 关闭 |
| 结果窗口 | `Ctrl+Enter` | 重新翻译 |

两个全局快捷键都能在设置里改，划词翻译也可以关掉。

## 隐私

- 截图本身不会离开你的电脑，OCR 在本地完成。
- 只有你要求翻译时，才会把**文字**发给你选的翻译引擎，图片从不上传。
- 设置存在 `%APPDATA%\ClairSnap\settings.json`。API Key 用 Windows DPAPI 加密，只有你的 Windows 账户能解开。
- 划词翻译和大多数划词工具的做法一样：替你按一下 `Ctrl+C`，读出剪贴板里的文字，再把剪贴板原来的内容放回去。
- 出错时会记日志到 `%APPDATA%\ClairSnap\log.txt`，日志里不会有 API Key，也不会有识别出的文字。

## 卸载

在托盘菜单里退出（开了开机自启的话先关掉），删掉 exe 和 `%APPDATA%\ClairSnap` 文件夹。

## 自己构建

需要 [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)。

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist
```

故意没开单文件压缩（`EnableCompressionInSingleFile`）。压缩后的 exe 不到一半大，但启动时要把程序集解压进内存，常驻内存会多出大约 40 MB。常驻一整天的工具，内存比硬盘值钱。

| 文件 | 职责 |
|:--|:--|
| `TrayApp.cs` | 托盘、全局快捷键，把各部分串起来 |
| `CaptureOverlay.cs` | 冻屏、框选、工具条 |
| `PinForm.cs` | 贴图 |
| `ResultForm.cs` | 提取文字 / 翻译结果窗口 |
| `Ocr.cs` | Windows.Media.Ocr 封装 |
| `Translator.cs` | 免费机翻、OpenAI 兼容接口的流式翻译 |
| `Selection.cs` | 划词时读取选中的文字 |
| `SettingsForm.cs` / `Settings.cs` | 设置窗口与持久化 |
| `Hotkey.cs` | 全局快捷键、快捷键录入框 |
| `L.cs` | 界面中英文与目标语言 |

只支持 Windows：它用的是 WinForms 和 Windows 自带的 OCR。

## 署名

[团子](https://www.dangolab.com) & 澄澄

团子出的主意，澄澄写的代码。澄澄（Clair）是团子的 AI 伙伴，名字里的 Clair 就是她。

## 许可证

[MIT](LICENSE)
