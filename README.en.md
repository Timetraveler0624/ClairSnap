<div align="center">

<img src="assets/readme/logo.svg" alt="ClairSnap icon" width="52" height="52" />

<h1>ClairSnap</h1>

<p><strong>A quiet, native screenshot tool that lives in the Windows tray.</strong><br />Freeze the screen with one shortcut—then copy, pin, extract text offline, or stream a translation beside your frame.</p>

<p><a href="README.md">简体中文</a> · <strong>English</strong> &nbsp;·&nbsp; <a href="#quick-start">Quick Start</a> · <a href="#shortcuts">Shortcuts</a> · <a href="#architecture--privacy">Architecture &amp; Privacy</a> · <a href="#build-from-source">Build</a></p>

<p>
  <a href="https://github.com/Timetraveler0624/ClairSnap/releases/latest"><img src="https://img.shields.io/github/v/release/Timetraveler0624/ClairSnap?style=flat-square&color=343434&labelColor=262626" alt="GitHub Release" /></a>
  <a href="https://github.com/Timetraveler0624/ClairSnap/actions/workflows/release.yml"><img src="https://img.shields.io/github/actions/workflow/status/Timetraveler0624/ClairSnap/release.yml?style=flat-square&label=build&labelColor=262626" alt="Build Status" /></a>
  <img src="https://img.shields.io/badge/Windows-10%202004%2B%20x64-343434?style=flat-square&labelColor=262626" alt="Windows 10 2004+ x64" />
  <a href="LICENSE"><img src="https://img.shields.io/github/license/Timetraveler0624/ClairSnap?style=flat-square&color=343434&labelColor=262626" alt="MIT License" /></a>
</p>

</div>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/hero-en.dark.svg" />
  <img src="assets/readme/hero-en.light.svg" alt="ClairSnap capture overlay, floating pin, and offline OCR streaming translation preview" width="900" />
</picture>

## Quick Start

**Prerequisites**: Windows 10 2004 (build 19041) or later, 64-bit (x64).

1. Download a single-file executable from [GitHub Releases](https://github.com/Timetraveler0624/ClairSnap/releases/latest) (`SHA256SUMS.txt` is published alongside each release):

| Build | Size | Best for |
|:--|:--|:--|
| `ClairSnap-x.y.z-win-x64.exe` | ~130 MB | Self-contained, runs out of the box |
| `ClairSnap-x.y.z-win-x64-lite.exe` | ~25 MB | Compact; requires the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) |

2. No installer required—drop the exe anywhere and double-click to launch. ClairSnap starts quietly in the system tray (with no main window); right-click the tray icon to open Settings or enable **Start with Windows** (moving the exe automatically updates its startup path on next launch).
3. Press `Alt + Shift + A` to capture a region, or select text in any app and press `Alt + Q` to translate it.

> [!NOTE]
> The executable is not code-signed yet. On first launch, Windows SmartScreen may display "Windows protected your PC"—click **More info → Run anyway**.

**OCR languages**: ClairSnap uses Windows' built-in offline OCR and recognizes any language pack installed on your machine. To add another language, open *Settings → Time & language → Language & region*, add the language, and install its Optical Character Recognition feature.

## Why It Exists — and What It Avoids

Most day-to-day screen tasks boil down to three loops: pin a snippet while referencing numbers or layouts, grab unselectable text, or translate a paragraph without switching windows. ClairSnap keeps that entire path fast and quiet in native WinForms:

- **Light enough to forget**: Zero Electron shell and zero third-party NuGet packages; sits around **12 MB** of private memory while idle in the tray.
- **Free out of the box, BYO LLM anytime**: Starts with zero-config machine translation and lets you switch to DeepSeek, OpenAI, Gemini, OpenRouter, SiliconFlow, or local Ollama whenever you prefer.
- **Solid on the details that matter**: Handles mixed-DPI multi-monitor layouts without drift; runs a second English OCR pass on Latin-only lines to clean up CJK-engine quirks and full-width punctuation; automatically flips translation direction when the source is already in your target language (to English for non-English targets, or to your system language when targeting English).

**What ClairSnap intentionally does not do:**

- **Windows 10/11 (x64) only**: Built directly on WinForms and `Windows.Media.Ocr`, with no macOS or Linux port planned.
- **No drawing annotations, scrolling capture, or screen recording**: If you need arrows, blur editors, or video capture, tools like Snipaste, PixPin, or ShareX are a better fit.

## Capabilities & Translation Engines

- **Freeze & capture**: `Alt + Shift + A` or left-click the tray icon. Drag to frame, move, or resize from 8 handles; double-click or press `Enter` with no selection to capture the entire monitor under the cursor.
- **Copy & save**: Double-click, `Enter`, or `Ctrl+C` copies to the clipboard; `Ctrl+S` saves as PNG or JPEG and remembers your last folder.
- **Always-on-top pins**: `Ctrl+P` or click **Pin** to float a capture above every window. Scroll to zoom around the cursor, `Ctrl` + scroll for opacity, `Ctrl+0` for 100%; close all open pins at once from the right-click or tray menu.
- **Offline OCR**: Powered by `Windows.Media.Ocr` with 2× upscaling for crisp small text, paragraph-gap preservation, and automatic dual-engine cleanup on mixed CJK/Latin lines.
- **Side-by-side streaming & selection translate**: Streams translations right beside your selection across 10 target languages (Chinese Simplified/Traditional, English, Japanese, Korean, French, German, Spanish, Russian, Portuguese) with automatic bidirectional auto-flip. The source text stays editable—tweak it and press `Ctrl+Enter` to re-run. Select long passages in any app and hit `Alt + Q` directly.

| Engine | Requirement | How it works |
|:--|:--|:--|
| **Free machine translation** (default) | Zero setup, no key | Uses Microsoft Edge's built-in translation endpoint and automatically falls back to Google Translate if it fails. Both are unofficial web endpoints; switch to an LLM in Settings if they ever change. |
| **LLM** (OpenAI-compatible) | API key or local server | Built-in presets for DeepSeek, OpenAI, Gemini, OpenRouter, SiliconFlow, and Ollama (local), with `/models` discovery and `reasoning_effort` support (retries automatically without it if an endpoint rejects it). Keys and models are stored per provider; local Ollama / LM Studio run keyless and keep text on your PC. |

## Shortcuts

| Context | Shortcut | Action |
|:--|:--|:--|
| Global | `Alt + Shift + A` | Capture screen |
| Global | `Alt + Q` | Translate selected text |
| Capturing | Double-click / `Enter` | Whole monitor (no selection) or copy (with selection) |
| Capturing | `Ctrl+C` / `Ctrl+S` / `Ctrl+P` | Copy / Save / Pin above windows |
| Capturing | Right-click | Clear selection, or exit if none |
| Capturing | `Esc` | Exit capture |
| Pinned capture | Scroll / `Ctrl` + scroll / `Ctrl+0` | Zoom / Opacity / Actual size |
| Pinned capture | `Ctrl+C` / `Ctrl+S` | Copy pin / Save pin |
| Pinned capture | Corner `×` / double-click / `Esc` | Close pin |
| Result window | `Ctrl+Enter` / `Esc` | Translate again / Close window |

Both global shortcuts can be re-recorded in Settings; clear the translate-selection field with `Backspace` or `Delete` to disable it.

## Architecture & Privacy

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/readme/pipeline-en.dark.svg" />
  <img src="assets/readme/pipeline-en.light.svg" alt="ClairSnap data flow and local privacy boundary diagram" width="900" />
</picture>

- **Images stay local**: Captures, pins, and OCR never leave your computer. Translation sends only the extracted **plain text** to whichever engine you choose.
- **Account-scoped key encryption**: Settings live in `%APPDATA%\ClairSnap\settings.json` (written atomically via temp file). API keys are encrypted with Windows DPAPI and readable only by your Windows account.
- **Non-destructive selection capture**: Translate-selection sends `Ctrl+C` after modifier keys release, reads the clipboard, and restores common clipboard formats (text, RTF, HTML, bitmap, file drops).
- **Minimal error logging**: `%APPDATA%\ClairSnap\log.txt` records error diagnostics only—never API keys or captured text.
- **Clean uninstall**: Exit from the tray menu (uncheck *Start with Windows* first if enabled), then delete the exe and `%APPDATA%\ClairSnap`.

## Build from Source

**Prerequisites**: Windows 10/11 (x64) and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
# Self-contained single-file build (outputs dist/ClairSnap.exe)
dotnet publish ClairSnap.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o dist

# Compact build (outputs dist-lite/ClairSnap.exe; requires .NET 10 Desktop Runtime on target machine)
dotnet publish ClairSnap.csproj -c Release -r win-x64 --self-contained false `
  -p:PublishSingleFile=true -p:DebugType=none -o dist-lite
```

> [!NOTE]
> Single-file compression (`EnableCompressionInSingleFile`) is intentionally left off: compressing would cut the self-contained exe size by more than half, but unpacking assemblies into memory at startup adds roughly 40 MB of resident RAM. For an all-day tray utility, memory matters more than disk footprint.

<details>
<summary>Source layout (14 core C# files, zero third-party NuGet dependencies)</summary>

| File | Responsibility |
|:--|:--|
| `Program.cs` | Single-instance mutex, second-launch tray notice, unhandled exception guards |
| `TrayApp.cs` | Tray menu, startup toggle, orchestrating capture / pins / results / settings |
| `CaptureOverlay.cs` | Mixed-DPI multi-monitor screen freeze, selection handles, floating toolbar |
| `PinForm.cs` | Always-on-top pins, cursor-anchored zoom, opacity control, context menu |
| `ResultForm.cs` | OCR and streaming translation window with remembered dimensions |
| `Ocr.cs` | `Windows.Media.Ocr` wrapper, 2× scaling, paragraph breaks, CJK/Latin cleanup |
| `Translator.cs` | Free MT (Edge → Google fallback) and OpenAI-compatible streaming client |
| `Selection.cs` | `SendInput` `Ctrl+C` selection capture with clipboard backup/restore |
| `Settings.cs` / `SettingsForm.cs` | DPAPI-protected storage, per-provider profiles, and settings UI |
| `Hotkey.cs` | `WM_HOTKEY` global listener and conflict-checking shortcut recorder |
| `L.cs` | Bilingual UI strings, 10 target languages, bidirectional auto-flip rules |
| `Ui.cs` / `Log.cs` | Charcoal & warm-paper styling, DPI-aware icon loading, error logging |

</details>

## Credits & License

Created by [Dango](https://www.dangolab.com) & Clair.

Dango came up with the idea; Clair wrote the code. Clair is Dango's AI companion, and she's the Clair in the name.

Released under the [MIT](LICENSE) License.
