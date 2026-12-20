# ClairSnap

English | [简体中文](README.zh-CN.md)

A small screenshot tool that lives in the Windows tray. Press a shortcut, drag a box, and you can copy it, pin it on screen, pull the text out of it, or translate it. Nothing to open first, nothing to sign up for.

## What it does

- **Capture**: `Alt + Shift + A` (configurable), or left-click the tray icon. Drag to select; move it or pull the edges to adjust. `Enter` takes the whole screen under the cursor.
- **Copy & save**: double-click, `Enter` or `Ctrl+C` copies; `Ctrl+S` saves as PNG / JPEG.
- **Pin**: `Ctrl+P` or the Pin button keeps the capture floating on top of every window. Drag to move, scroll to zoom, `Ctrl` + scroll for opacity, double-click or `Esc` to close.
- **Text**: offline OCR using the recognizer built into Windows. No network, no cost.
- **Translate**: OCR first, then translate, with the result streaming in beside your selection. The source text is editable; fix it and press `Ctrl+Enter` to translate again.
- **Translate selection**: select text in any app and press `Alt + Shift + T`. Handy when the text is too long to fit in one screenshot.

It stays light: about 12 MB of private memory while idle.

## Translation engines

| Engine | Needs | Notes |
|:--|:--|:--|
| Free machine translation (default) | Nothing | Microsoft Edge's built-in translation endpoint, with Google Translate as automatic fallback. These are not officially documented public APIs and may change; if they stop working, switch to an LLM. |
| LLM | An API key, or a local model | Any OpenAI-compatible API. Built-in presets: DeepSeek, OpenAI, Gemini, OpenRouter, SiliconFlow and Ollama. Local models (Ollama, LM Studio) need no key, so everything can stay on your machine. |

## Download

Get the latest build from [Releases](https://github.com/Timetraveler0624/ClairSnap/releases/latest):

- `ClairSnap-x.y.z-win-x64.exe`: everything included, just run it (about 130 MB).
- `ClairSnap-x.y.z-win-x64-lite.exe`: much smaller, but needs the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).

There's no installer: put the exe wherever you like and run it. Turn on "Start with Windows" from the tray menu if you want it around all the time.

> [!NOTE]
> The exe isn't code-signed yet, so the first time you run it Windows SmartScreen may say "Windows protected your PC". Click **More info → Run anyway**.

**Requirements**: Windows 10 2004 (build 19041) or later, x64.

**OCR languages**: Windows recognizes text only in the languages you have installed. To add one, go to *Settings → Time & language → Language & region*, add the language, and make sure its optical character recognition feature is installed. You can choose which language to recognize in ClairSnap's settings; "Auto" prefers Chinese when it's available, because the Chinese recognizer also reads Latin text.

## Shortcuts

| Where | Key | Action |
|:--|:--|:--|
| Anywhere | `Alt + Shift + A` | Capture |
| Anywhere | `Alt + Shift + T` | Translate selected text |
| Capturing | `Enter` / double-click / `Ctrl+C` | Copy |
| Capturing | `Ctrl+S` | Save |
| Capturing | `Ctrl+P` | Pin |
| Capturing | right-click | Clear selection, or exit if there's none |
| Capturing | `Esc` | Exit |
| Pin | scroll / `Ctrl` + scroll | Zoom / opacity |
| Pin | `Ctrl+0` | Actual size |
| Pin | double-click / `Esc` | Close |
| Result window | `Ctrl+Enter` | Translate again |

Both global shortcuts can be changed in Settings. Translate-selection can also be turned off.

## Privacy

- Screenshots never leave your computer. OCR runs locally.
- Only when you ask for a translation is the **text** sent, to the engine you chose. The image itself is never uploaded.
- Settings are stored in `%APPDATA%\ClairSnap\settings.json`. The API key is encrypted with Windows DPAPI, so only your Windows account can decrypt it.
- Translate-selection works the way most selection tools do: it presses `Ctrl+C` for you, reads the clipboard, then puts your previous clipboard contents back.
- Errors are logged to `%APPDATA%\ClairSnap\log.txt`. The log never contains your API key or any recognized text.

## Uninstall

Exit from the tray menu (turn off "Start with Windows" first if it's on), delete the exe, and delete `%APPDATA%\ClairSnap`.

## Build

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist
```

Single-file compression (`EnableCompressionInSingleFile`) is left off on purpose. A compressed exe is less than half the size, but it has to unpack its assemblies into memory at startup, and the resident memory grows by roughly 40 MB. For a tool that stays running all day, memory is worth more than disk space.

| File | Role |
|:--|:--|
| `TrayApp.cs` | Tray icon, global shortcuts, ties everything together |
| `CaptureOverlay.cs` | Freezes the screen, selection, toolbar |
| `PinForm.cs` | Pinned captures |
| `ResultForm.cs` | Text / translation window |
| `Ocr.cs` | Windows.Media.Ocr wrapper |
| `Translator.cs` | Free machine translation and OpenAI-compatible streaming |
| `Selection.cs` | Reads the selected text for translate-selection |
| `SettingsForm.cs` / `Settings.cs` | Settings window and storage |
| `Hotkey.cs` | Global shortcuts, shortcut recorder |
| `L.cs` | UI strings (Chinese / English) and target languages |

Windows only: it relies on WinForms and the OCR engine built into Windows.

## Credits

Made by [Dango](https://www.dangolab.com) & Clair.

Dango came up with the idea; Clair wrote the code. Clair is Dango's AI companion, and she's the Clair in the name.

## License

[MIT](LICENSE)
