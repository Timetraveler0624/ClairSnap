# ClairSnap

[简体中文](README.md) | English

A small screenshot tool that lives in the Windows tray. Press a shortcut, drag a box, and copy it, pin it, pull out the text, or translate it.

## Features

- **Capture**: `Alt + Shift + A` (configurable), or left-click the tray icon. Drag to select, then move it or pull the edges to adjust. Double-click or press `Enter` to take the whole screen under the cursor.
- **Copy & save**: double-click, `Enter` or `Ctrl+C` copies; `Ctrl+S` saves as PNG / JPEG.
- **Pin**: `Ctrl+P` or the Pin button keeps the capture floating above every window, handy for copying numbers or checking against a design. Drag to move, scroll to zoom, `Ctrl` + scroll for opacity. Close it with the × in the corner, a double-click or `Esc`; the right-click menu closes all pins at once.
- **Text**: offline OCR using the free recognizer built into Windows.
- **Translate**: OCR, then translate, with the result streaming in beside your selection. The source text is editable; press `Ctrl+Enter` to translate again.
- **Translate selection**: select text in any app and press `Alt + S`. Great for long passages.

About 12 MB of private memory while idle.

## Translation engines

| Engine | Needs | Notes |
|:--|:--|:--|
| Free machine translation (default) | Works out of the box | Microsoft Edge's built-in translation endpoint, with Google Translate as automatic fallback. Both are unofficial endpoints; if they change, switch to an LLM. |
| LLM | An API key, or a local model | Any OpenAI-compatible API, with presets for DeepSeek, OpenAI, Gemini, OpenRouter, SiliconFlow and Ollama. Each provider keeps its own key and model. Local models (Ollama, LM Studio) run keyless and keep everything on your machine. |

## Download

Get the latest build from [Releases](https://github.com/Timetraveler0624/ClairSnap/releases/latest):

- `ClairSnap-x.y.z-win-x64.exe`: self-contained, just run it (about 130 MB).
- `ClairSnap-x.y.z-win-x64-lite.exe`: compact, requires the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).

Portable: put the exe anywhere and run it. Turn on "Start with Windows" from the tray menu to keep it around.

> [!NOTE]
> The exe isn't code-signed yet, so on first run Windows SmartScreen may say "Windows protected your PC". Click **More info → Run anyway**.

**Requirements**: Windows 10 2004 (build 19041) or later, x64.

**OCR languages**: Windows recognizes text in the languages you have installed. To add one, go to *Settings → Time & language → Language & region*, add the language, and install its optical character recognition feature. You can pick the recognition language in ClairSnap's settings; "Auto" prefers the Chinese recognizer when available, since it reads Latin text too.

## Shortcuts

| Where | Key | Action |
|:--|:--|:--|
| Anywhere | `Alt + Shift + A` | Capture |
| Anywhere | `Alt + S` | Translate selected text |
| Capturing | double-click / `Enter` | Whole screen with no selection, copy with one |
| Capturing | `Ctrl+C` | Copy |
| Capturing | `Ctrl+S` | Save |
| Capturing | `Ctrl+P` | Pin |
| Capturing | right-click | Clear selection, or exit if there's none |
| Capturing | `Esc` | Exit |
| Pin | scroll / `Ctrl` + scroll | Zoom / opacity |
| Pin | `Ctrl+0` | Actual size |
| Pin | × / double-click / `Esc` | Close |
| Result window | `Ctrl+Enter` | Translate again |

Both global shortcuts can be changed in Settings, and translate-selection can be turned off.

## Privacy

- Captures and OCR stay on your computer.
- Translation sends only the **text** to the engine you chose; images stay local.
- Settings live in `%APPDATA%\ClairSnap\settings.json`. API keys are encrypted with Windows DPAPI, readable only by your Windows account.
- Translate-selection works like most selection tools: it presses `Ctrl+C` for you, reads the clipboard, then restores what was there.
- Errors are logged to `%APPDATA%\ClairSnap\log.txt`, with error details only: no API keys, no recognized text.

## Uninstall

Exit from the tray menu (turn off "Start with Windows" first if it's on), then delete the exe and `%APPDATA%\ClairSnap`.

## Build

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist
```

Single-file compression (`EnableCompressionInSingleFile`) stays off: it would halve the exe, but the assemblies then get unpacked into memory at startup, adding roughly 40 MB of resident memory. For a tool that runs all day, memory is the scarcer resource.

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

Built on WinForms and the Windows OCR engine, made for Windows.

## Credits

Made by [Dango](https://www.dangolab.com) & Clair.

Dango came up with the idea; Clair wrote the code. Clair is Dango's AI companion, and she's the Clair in the name.

## License

[MIT](LICENSE)
