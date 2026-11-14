# ClairSnap

常驻托盘的小截图工具。不依赖任何大应用，开机自启后一直在，按快捷键就出来。

## 用法

- 默认快捷键 `Alt + Shift + A`，可在设置里改。左键点托盘图标也能截。
- 拖动框选；选区可拖动、可拉边角调整。回车或双击空白处 = 全屏。
- 右键：有选区时清掉选区，没有时退出。`Esc` 退出。
- 工具条：提取文字 · 翻译 · 保存 · 取消 · 复制。双击选区 / 回车 / `Ctrl+C` 都是复制，`Ctrl+S` 保存。
- 提取文字用 Windows 自带的离线 OCR，不联网、不花钱。
- 翻译先本地 OCR，再把文字发给 OpenAI 兼容接口（默认 DeepSeek）。结果窗口里原文可以改，改完按「翻译」或 `Ctrl+Enter` 重翻。

## 设置

右键托盘图标 → 设置。存在 `%APPDATA%\ClairSnap\settings.json`，API Key 用 Windows DPAPI 加密，只有当前用户能解开。

「获取」会调 `GET /models`，读出模型列表、上下文长度、能否看图，以及支持的思考强度（`effort.supported_levels`），
思考强度作为 `reasoning_effort` 发送。翻译默认 `none`（关闭思考，最快）。

## 结构

| 文件 | 职责 |
| --- | --- |
| `TrayApp.cs` | 托盘、快捷键、把各部分串起来 |
| `CaptureOverlay.cs` | 冻屏、框选、工具条；复制和保存在这里完成 |
| `ResultForm.cs` | 提取文字 / 翻译结果窗口 |
| `Ocr.cs` | Windows.Media.Ocr 封装 |
| `Llm.cs` | 模型列表、流式翻译 |
| `SettingsForm.cs` / `Settings.cs` | 设置窗口与持久化 |
| `Hotkey.cs` | 全局快捷键、快捷键录入框 |

截图本身和“拿截图去做什么”是分开的：`CaptureOverlay` 只通过 `Extract` 事件把图交出去。以后接进 harness，加一个“发给澄澄”的出口即可。

## 构建

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist
```

自包含单文件，不依赖系统装没装 .NET。故意不开 `EnableCompressionInSingleFile`：
压缩版 exe 只有 58 MB，但运行时要把程序集解压进内存，常驻私有内存约 50 MB；不压缩 135 MB，常驻只有约 11 MB。
常驻工具，内存比硬盘值钱。
