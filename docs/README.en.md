<p align="center">
  <img src="assets/icon.png" alt="HuanYi" width="84" height="84">
</p>
<h1 align="center">HuanYi · Offline translation for Windows</h1>
<p align="center">Select text to translate it into Simplified Chinese. Capture a region to read, translate or annotate it locally.</p>
<p align="center">
  <img src="assets/version.svg" alt="v1.8.0">
  <img src="assets/platform.svg" alt="Windows x64">
  <img src="assets/license.svg" alt="Source available · MIT + Commons Clause 1.0">
</p>
<p align="center"><a href="../README.md">简体中文</a> · <a href="README.en.md">English</a> · <a href="README.ar.md">العربية</a> · <a href="README.ja.md">日本語</a> · <a href="README.es.md">Español</a> · <a href="README.pt-BR.md">Português (Brasil)</a></p>

**[Download the standalone EXE](https://github.com/JackLumo/huanyi-translator/releases/download/v1.8.0/HuanYi-1.8.0-win-x64.exe)** · [Portable ZIP](https://github.com/JackLumo/huanyi-translator/releases/download/v1.8.0/HuanYi-1.8.0-win-x64.zip) · [Source ZIP](https://github.com/JackLumo/huanyi-translator/releases/download/v1.8.0/HuanYi-1.8.0-source.zip) · [SHA-256](https://github.com/JackLumo/huanyi-translator/releases/download/v1.8.0/SHA256SUMS.txt) · [Release notes](../CHANGELOG.md)

Select a sentence in a browser, chat or document and release the mouse. A movable window shows the detected language and a Chinese translation. If the text is part of an image, select an area of the screen instead. Recognition and translation run on your CPU without an account or cloud API.

<p align="center">
  <img src="assets/selection.png" width="47%" alt="Mixed Chinese, English and Korean with a list of translated phrases">
  <img src="assets/ocr.png" width="47%" alt="OCR result with copy and translate actions">
</p>
<p align="center">
  <img src="assets/annotation.png" width="94%" alt="Screenshot editor with an arrow, a rectangle and a caption">
</p>

The examples use fictional data. The app interface and translation output are in Simplified Chinese. The language links above change the documentation.

## Quick start

| Action | Result | Clipboard |
| --- | --- | --- |
| Drag over text or double-click a word | See the translation near the pointer or in a pinned window. Expand the original to compare. | No automatic copy |
| **Alt + A** | Capture, annotate and optionally save a PNG | Copies the original immediately, then updates the image after each edit |
| **Alt + Q** | Read text from a region. Choose 复制文字 to copy or 翻译为中文 to translate. | Only copies text on request |
| **Alt + Z** | Translate a region and inspect the recognized text | No automatic copy |

In a mostly Chinese paragraph, HuanYi tries to translate short foreign phrases in place. For example, `Pending` becomes `待处理` and `1시간 전` becomes `1 小时前`. It tries to keep links and identifiers intact.

### Annotating a screenshot

- Drag to draw. Hold Shift for a square or to snap an arrow to 45° increments. Drag either end of an existing arrow to redirect it.
- Choose 文字 and click the image to type. Drag the green grips to move or resize the text. Enter confirms it and Shift + Enter inserts a line break. You can still move the caption, resize it by a corner or double-click it to edit.
- Use the arrow keys to nudge, Delete to remove, Ctrl + Z to undo and Ctrl + Y to redo. The preview fits the window without changing the aspect ratio. Zoom with the wheel, hold Space to pan, press Ctrl + 1 for actual pixels or Ctrl + 0 to fit. Ctrl + S saves a full-resolution PNG.
- For [OCR in the editor](assets/editor-ocr.png), click 识别文字 or press Ctrl + Shift + O. This reads the original image underneath your marks. Click 复制文字 to copy everything, or select a passage and click 复制选中. 完成 keeps the last copy. 复制图片 or another edit puts the image back on the clipboard. Paste with Ctrl + V.

> Alt + A copies the unmarked image before you can redact anything. Avoid capturing sensitive material. HuanYi asks Windows to exclude copies from clipboard history and device sync. Other local apps can still read the clipboard. See [Security and privacy](../SECURITY.md).

## Install

Use Windows 10 version 1809 or later, or Windows 11, on x64 with .NET Framework 4.8 and a compatible [Visual C++ x64 runtime](https://learn.microsoft.com/cpp/windows/latest-supported-vc-redist). Allow at least 4 GB of free disk space for a download and its extracted files. The model alone is about 1.47 GB.

1. Choose one Windows package from [Releases](https://github.com/JackLumo/huanyi-translator/releases). **The executables are unsigned.** Compare the matching entry in SHA256SUMS.txt with the result of `Get-FileHash .\HuanYi-1.8.0-win-x64.exe -Algorithm SHA256` in PowerShell. Change the filename if you chose the ZIP.
2. Run the standalone EXE to unpack under `%LOCALAPPDATA%\HuanYi\1.8.0`. Alternatively, extract the ZIP to a new writable folder and run `HuanYi.exe` next to `离线组件`.
3. Wait for the local components to load. Click 译 in the notification area to try an example. Right-click to pause, resume, capture or quit. Drag the translation window by its header to pin it. Click the pin to follow the pointer again.
4. Right-click 译 and check 登录时自动启动 to start in the tray when you sign in to this Windows account. Closing a popup or the editor leaves the app running. Choosing 退出 exits until you open the app again or sign in next time.

<p align="center"><img src="assets/trial.png" width="435" alt="Tray tutorial and keyboard shortcuts"></p>

## Update or remove

If enabled, turn off start at sign-in before moving, updating or removing HuanYi. Re-enable it in the new version.

Exit from the tray first. Install each version in its own directory. To keep your glossary and settings, copy only `常用短语.txt` and `位置与选项.ini` from the old `离线组件` folder. To uninstall, back up anything you need, then delete the version folder, the download and any corresponding standalone cache. Saved PNG files remain wherever you stored them.

## FAQ

**Why does a selection sometimes do nothing?**

Chrome, AdsPower, Ego and other apps expose selections differently. Enable highlighted-text OCR in the tray menu. A protected view, a canvas or a tooltip that has already closed can prevent extraction. If the text is still visible, use Alt + Z.

**How can I improve recognition?**

Zoom the source and capture a complete line with as little background as possible. Short words and Japanese written entirely in kanji can be ambiguous. Check amounts, dates and negatives against the original. Keep each translation within 4,000 UTF-16 code units.

**What if a shortcut is busy?**

Use the tray menu. Resolve the conflict and reopen the menu to retry registration. Resume the app if paused.

**Can I supply terminology?**

Exit the app and edit `离线组件\常用短语.txt` in UTF-8 using the [sample](phrases.example.txt). Restart to load it. Built-in interface labels have their own rules. The model may phrase a term differently in context.

## Build from source

On Windows x64 run `.\tools\Build.ps1 -Test` from the repository root. The build and core tests work offline. See the [build guide](BUILD.md) for model tests and packaging, the [file guide](ARCHITECTURE.md) for code layout and [dependencies](DEPENDENCIES.md) for versions and licenses.

## Contact and feedback

Use [GitHub Issues](https://github.com/JackLumo/huanyi-translator/issues) for ordinary bugs with fictional examples. Report security or privacy concerns privately to [@YingYingUu](https://t.me/YingYingUu) on Telegram following [SECURITY.md](../SECURITY.md).

## License and commercial licensing

HuanYi's own code is **source-available** under [MIT with Commons Clause 1.0](../LICENSE). Internal business use is allowed. Selling the software requires separate permission. This also covers paid products or services whose value comes entirely or substantially from its functionality. Third-party components retain their own terms. For commercial licensing, contact [@YingYingUu](https://t.me/YingYingUu) on Telegram.
