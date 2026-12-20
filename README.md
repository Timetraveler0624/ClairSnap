# ClairSnap

简体中文 | [English](README.en.md)

常驻在 Windows 托盘里的截图小工具。按下快捷键，框选一块区域，就能复制、贴图、提取文字或翻译。

## 功能

- **截图**：`Alt + Shift + A`（可自定义），或左键点击托盘图标。拖动框选，选区可以移动、拖边角调整；左键双击或回车截取鼠标所在的整块屏幕。
- **复制和保存**：双击、回车或 `Ctrl+C` 复制；`Ctrl+S` 保存为 PNG / JPEG。
- **贴图**：`Ctrl+P` 或工具条上的「贴图」，把截图钉在所有窗口最上层，适合抄数字、对照设计稿。拖动移位，滚轮缩放，`Ctrl` + 滚轮调透明度；点右上角 ×、双击或 `Esc` 关闭，右键菜单可一键关闭全部贴图。
- **提取文字**：用 Windows 免费自带的离线 OCR。
- **翻译**：识别文字后翻译，译文在选区旁流式呈现。原文可编辑，改完按 `Ctrl+Enter` 重新翻译。
- **划词翻译**：在任意程序里选中文字，按 `Alt + S`，适合整段长文。

常驻时私有内存约 12 MB。

## 翻译引擎

| 引擎 | 需要 | 说明 |
|:--|:--|:--|
| 免费机翻（默认） | 开箱即用 | 使用 Edge 内置翻译的微软接口，失败时自动切换谷歌翻译。两者均为非官方公开接口，若有变动，切换到大模型即可。 |
| 大模型 | API Key 或本地模型 | 支持任意 OpenAI 兼容接口，内置 DeepSeek、OpenAI、Gemini、OpenRouter、硅基流动、Ollama 预设。每个服务商的 Key 和模型分开保存。本地模型（Ollama、LM Studio）免填 Key，文字全程留在本机。 |

## 下载

在 [Releases](https://github.com/Timetraveler0624/ClairSnap/releases/latest) 下载最新版：

- `ClairSnap-x.y.z-win-x64.exe`：自带运行环境，下载即用（约 130 MB）。
- `ClairSnap-x.y.z-win-x64-lite.exe`：体积小，需要 [.NET 10 桌面运行时](https://dotnet.microsoft.com/download/dotnet/10.0)。

免安装，exe 放在任意位置，双击运行。在托盘菜单勾选「开机自启」即可常驻。

> [!NOTE]
> exe 暂未做代码签名，首次运行时 Windows 可能提示“Windows 已保护你的电脑”，点 **更多信息 → 仍要运行** 即可。

**系统要求**：Windows 10 2004（版本 19041）或更高，64 位。

**OCR 语言**：Windows 能识别已安装语言包的语言，中文系统通常自带中文和英文。如需其他语言，在「设置 → 时间和语言 → 语言和区域」里添加，并装上它的“光学字符识别”功能。ClairSnap 设置里可选识别语言；「自动」优先使用中文引擎，它同样认得英文。

## 快捷键

| 场景 | 按键 | 作用 |
|:--|:--|:--|
| 全局 | `Alt + Shift + A` | 截图 |
| 全局 | `Alt + S` | 翻译选中的文字 |
| 截图时 | 左键双击 / 回车 | 未框选时截整屏，已框选时复制 |
| 截图时 | `Ctrl+C` | 复制 |
| 截图时 | `Ctrl+S` | 保存 |
| 截图时 | `Ctrl+P` | 贴图 |
| 截图时 | 右键 | 有选区时清除选区，无选区时退出 |
| 截图时 | `Esc` | 退出 |
| 贴图上 | 滚轮 / `Ctrl` + 滚轮 | 缩放 / 透明度 |
| 贴图上 | `Ctrl+0` | 原始大小 |
| 贴图上 | 右上角 × / 双击 / `Esc` | 关闭 |
| 结果窗口 | `Ctrl+Enter` | 重新翻译 |

两个全局快捷键都可以在设置里修改，划词翻译也可以关闭。

## 隐私

- 截图和 OCR 全程在本地完成。
- 翻译时只把**文字**发给你选择的翻译引擎，图片始终留在本机。
- 设置保存在 `%APPDATA%\ClairSnap\settings.json`，API Key 经 Windows DPAPI 加密，仅限你的 Windows 账户解密。
- 划词翻译的做法和常见划词工具一致：模拟一次 `Ctrl+C` 读取选中文字，随后恢复剪贴板原有内容。
- 错误日志位于 `%APPDATA%\ClairSnap\log.txt`，只记录错误信息，不含 API Key 和识别内容。

## 卸载

在托盘菜单退出（若开启了开机自启，先关闭），然后删除 exe 和 `%APPDATA%\ClairSnap` 文件夹。

## 自行构建

需要 [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)。

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist
```

单文件压缩（`EnableCompressionInSingleFile`）保持关闭：压缩能让 exe 缩小一半以上，但启动时要把程序集解压进内存，常驻内存会多出约 40 MB。对全天常驻的工具来说，内存更宝贵。

| 文件 | 职责 |
|:--|:--|
| `TrayApp.cs` | 托盘、全局快捷键，串联各模块 |
| `CaptureOverlay.cs` | 冻屏、框选、工具条 |
| `PinForm.cs` | 贴图 |
| `ResultForm.cs` | 提取文字 / 翻译结果窗口 |
| `Ocr.cs` | Windows.Media.Ocr 封装 |
| `Translator.cs` | 免费机翻、OpenAI 兼容接口的流式翻译 |
| `Selection.cs` | 划词时读取选中文字 |
| `SettingsForm.cs` / `Settings.cs` | 设置窗口与持久化 |
| `Hotkey.cs` | 全局快捷键、快捷键录入框 |
| `L.cs` | 界面中英文与目标语言 |

ClairSnap 基于 WinForms 和 Windows 自带的 OCR，专为 Windows 打造。

## 署名

[团子](https://www.dangolab.com) & 澄澄

团子出的主意，澄澄写的代码。澄澄（Clair）是团子的 AI 伙伴，名字里的 Clair 就是她。

## 许可证

[MIT](LICENSE)
