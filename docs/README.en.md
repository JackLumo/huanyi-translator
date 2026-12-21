<p align="center">
  <img src="assets/icon.png" alt="HuanYi" width="84" height="84">
</p>
<h1 align="center">HuanYi · Offline translation for Windows</h1>
<p align="center">Select text to translate it into Simplified Chinese. Capture a region to read, translate or annotate it locally.</p>
<p align="center"><strong>Your data stays on this PC. HuanYi processes selections, screenshots, OCR and translations offline. It does not upload text, images or translations.</strong></p>
<p align="center">
  <img src="assets/version.svg" alt="v1.9.2">
  <img src="assets/platform.svg" alt="Windows x64">
  <img src="assets/license.svg" alt="Source available · MIT + Commons Clause 1.0">
</p>
<p align="center"><a href="../README.md">简体中文</a> · <a href="README.en.md">English</a> · <a href="README.ar.md">العربية</a> · <a href="README.ja.md">日本語</a> · <a href="README.es.md">Español</a> · <a href="README.pt-BR.md">Português (Brasil)</a></p>

**[Download the standalone EXE](https://github.com/JackLumo/huanyi-translator/releases/download/v1.9.2/HuanYi-1.9.2-win-x64.exe)** · [Portable ZIP](https://github.com/JackLumo/huanyi-translator/releases/download/v1.9.2/HuanYi-1.9.2-win-x64.zip) · [Source ZIP](https://github.com/JackLumo/huanyi-translator/releases/download/v1.9.2/HuanYi-1.9.2-source.zip) · [SHA-256](https://github.com/JackLumo/huanyi-translator/releases/download/v1.9.2/SHA256SUMS.txt) · [Release notes](../CHANGELOG.md)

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

These animated guides use fictional examples and the app’s Chinese interface. Click a guide to enlarge it.

<table>
  <tr>
    <td width="50%" align="center" valign="top">
      <strong>Selection translation</strong><br>
      <a href="assets/select.gif"><img src="assets/select.gif" alt="Drag over the text and release to see the language and translation." width="100%"></a><br>
      Drag over the text and release to see the language and translation.
    </td>
    <td width="50%" align="center" valign="top">
      <strong>Annotate a screenshot · <kbd>Alt + A</kbd></strong><br>
      <a href="assets/capture.gif"><img src="assets/capture.gif" alt="Click the thumbnail, draw an arrow, then press Esc to copy and close." width="100%"></a><br>
      Click the thumbnail, draw an arrow, then press Esc to copy and close.
    </td>
  </tr>
  <tr>
    <td width="50%" align="center" valign="top">
      <strong>Screen OCR · <kbd>Alt + Q</kbd></strong><br>
      <a href="assets/ocr.gif"><img src="assets/ocr.gif" alt="Draw a box around the text. Check the result and click 复制文字 to copy." width="100%"></a><br>
      Draw a box around the text. Check the result and click 复制文字 to copy.
    </td>
    <td width="50%" align="center" valign="top">
      <strong>Translate a screenshot · <kbd>Alt + Z</kbd></strong><br>
      <a href="assets/translate.gif"><img src="assets/translate.gif" alt="Select a region and compare the original with the Chinese translation." width="100%"></a><br>
      Select a region and compare the original with the Chinese translation.
    </td>
  </tr>
</table>

| Action | Result | Clipboard |
| --- | --- | --- |
| Drag over text or double-click a word | See the translation near the pointer or in a pinned window. Expand the original to compare. | No automatic copy |
| **Alt + A** | Click the preview to draw arrows, add boxes or text, redact or save a PNG | A standard capture copies the original immediately and updates it as you edit |
| **Alt + Q** | Read text from a region. Choose 复制文字 to copy or 翻译为中文 to translate. | Only copies text on request |
| **Alt + Z** | Translate a region and inspect the recognized text | No automatic copy |

In a mostly Chinese paragraph, HuanYi tries to translate short foreign phrases in place. For example, `Pending` becomes `待处理` and `1시간 전` becomes `1 小时前`. It tries to keep links and identifiers intact.

### Annotating a screenshot

A standard capture is copied immediately. Hover over the thumbnail in the lower-right corner for about 0.3 seconds to view the original pixels. Move the pointer to inspect large images. Click the preview to open the editor.

Press **Esc** in the editor to copy the current image, including any text you are typing and the marks you have drawn, then close. This replaces previously copied OCR text. To keep that text instead, click 完成 (Done).

- Drag to draw. Hold Shift for a square or to snap an arrow to 45° increments. Drag either end of an existing arrow to redirect it.
- Choose 文字 and click the image to type. Drag the green grips to move or resize the text. Enter confirms it and Shift + Enter inserts a line break. You can still move the caption, resize it by a corner or double-click it to edit.
- Use the arrow keys to nudge, Delete to remove, Ctrl + Z to undo and Ctrl + Y to redo. The preview fits the window without changing the aspect ratio. Zoom with the wheel, hold Space to pan, press Ctrl + 1 for actual pixels or Ctrl + 0 to fit. Ctrl + S saves a full-resolution PNG.
- [OCR in the editor](assets/editor-ocr.png) · Click 识别文字 or press Ctrl + Shift + O. OCR ignores arrows and labels while keeping redactions in place. Click 复制文字 to copy everything, or highlight a passage and click 复制选中.

### Redact before copying with Shift

Hold **Shift** while dragging. Wait for 隐私截图 (private capture) before releasing the mouse. The corner card hides the image. Click it and use 马赛克 or **M** to cover every sensitive area, leaving a margin. Check the result and press **Esc** or click 完成 to copy. Private captures require a mask before export. Click × to discard.

The mosaic uses opaque tiles unrelated to the pixels beneath them. Export replaces the covered pixels. OCR in the editor also excludes them. The original remains in memory so you can undo changes while editing.

<details>
<summary>Watch how to redact before copying</summary>

<img src="assets/redact.gif" width="960" alt="Watch how to redact before copying">

</details>

> Standard Alt + A copies the original first. Later edits cannot recall copies another app has read. HuanYi asks Windows to exclude copies from clipboard history and device sync. Other local apps may still access them. [Security and privacy](../SECURITY.md)

### Change the screenshot shortcuts

Click 译 in the system tray, then 更改 (Change) on the relevant card. Choose the modifiers and a key using the mouse or press the combination, then click 保存 (Save). Include Ctrl or Alt, optionally Shift, plus a letter, number or F1–F11. Use the mouse to avoid triggering a conflicting shortcut. Saved changes take effect immediately and persist after restart. If registration fails, the old setting stays in place. To reset a shortcut, click 恢复默认 and save.

<details>
<summary>Change the screenshot shortcuts</summary>

<img src="assets/shortcuts.png" width="488" alt="Change the screenshot shortcuts">

</details>

## Install

Use Windows 10 version 1809 or later, or Windows 11, on x64 with .NET Framework 4.8 and a compatible [Visual C++ x64 runtime](https://learn.microsoft.com/cpp/windows/latest-supported-vc-redist). Allow at least 4 GB of free disk space for a download and its extracted files. The model alone is about 1.47 GB.

1. Choose one Windows package from [Releases](https://github.com/JackLumo/huanyi-translator/releases). **The executables are unsigned.** Compare the matching entry in SHA256SUMS.txt with the result of `Get-FileHash .\HuanYi-1.9.2-win-x64.exe -Algorithm SHA256` in PowerShell. Change the filename if you chose the ZIP.
2. Run the standalone EXE to unpack under `%LOCALAPPDATA%\HuanYi\1.9.2`. Alternatively, extract the ZIP to a new writable folder and run `HuanYi.exe` next to `离线组件`.
3. Wait for the local components to load. Click 译 in the notification area to try an example. Right-click to pause, resume, capture or quit. Drag the translation window by its header to pin it. Click the pin to follow the pointer again.
4. Right-click 译 and check 登录时自动启动 to start in the tray when you sign in to this Windows account. Closing a popup or the editor leaves the app running. Choosing 退出 exits until you open the app again or sign in next time.

<p align="center"><img src="assets/trial.png" width="435" alt="Tray tutorial and keyboard shortcuts"></p>

## Update or remove

If enabled, turn off start at sign-in before moving, updating or removing HuanYi. Re-enable it in the new version.

Exit from the tray first. Install each version in its own directory. To keep your glossary and settings, copy only `常用短语.txt`, `专名对照.tsv`, `快捷键.ini` and `位置与选项.ini` from the old `离线组件` folder. To uninstall, back up anything you need, then delete the version folder, the download and any corresponding standalone cache. Saved PNG files remain wherever you stored them.

## FAQ

**Why does a selection sometimes do nothing?**

Chrome, AdsPower, Ego and other apps expose selections differently. Enable highlighted-text OCR in the tray menu. A protected view, a canvas or a tooltip that has already closed can prevent extraction. If the text is still visible, use Alt + Z.

**How can I improve recognition?**

Zoom the source and capture a complete line with as little background as possible. Short words and Japanese written entirely in kanji can be ambiguous. Check amounts, dates and negatives against the original. Keep each translation within 4,000 UTF-16 code units.

**What if a shortcut is busy?**

Use the card title or tray menu to start the action directly. If the card shows 已占用, click 更改 and choose a different combination.

**Can I supply terminology?**

Exit the app and edit `离线组件\常用短语.txt` in UTF-8 using the [sample](phrases.example.txt). Restart to load it. Built-in interface labels have their own rules. The model may phrase a term differently in context.

**Can I specify an exact translation for a name?**

Quit the app and create `专名对照.tsv` in `离线组件` using UTF-8. Enter the original name, its Chinese translation and an optional language label on one line, separated by tabs. For example, use `North Station`, `北站` and `英语` as the three columns. Restart the app. The full name can span a line break. A partial match never triggers this rule. Your list stays on this computer.

## Build from source

On Windows x64 run `.\tools\Build.ps1 -Test` from the repository root. The build and core tests work offline. See the [build guide](BUILD.md) for model tests and packaging, the [file guide](ARCHITECTURE.md) for code layout and [dependencies](DEPENDENCIES.md) for versions and licenses.

## Contact and feedback

Use [GitHub Issues](https://github.com/JackLumo/huanyi-translator/issues) for ordinary bugs with fictional examples. Report security or privacy concerns privately to [@YingYingUu](https://t.me/YingYingUu) on Telegram following [SECURITY.md](../SECURITY.md).

## License and commercial licensing

HuanYi's own code is **source-available** under [MIT with Commons Clause 1.0](../LICENSE). Internal business use is allowed. Selling the software requires separate permission. This also covers paid products or services whose value comes entirely or substantially from its functionality. Third-party components retain their own terms. For commercial licensing, contact [@YingYingUu](https://t.me/YingYingUu) on Telegram.
