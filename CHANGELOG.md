# 版本记录 · Release notes

## [v1.8.0](https://github.com/JackLumo/huanyi-translator/releases/tag/v1.8.0)

首个公开版本，适用于 Windows x64。程序界面和翻译结果使用简体中文。

### 划词与翻译

- 拖选后自动识别外语，显示来源语言、原文和中文译文。可拖动浮窗、固定位置或恢复跟随。
- 对以中文为主的混合文本，分段翻译少量外语，尽量保留中文、数字、链接和编号。
- 在本机检查可能变化的数字、金额、否定语义和截断情况，提供原文核对。

### 截图与识别

- Alt + A 框选、复制和标注。支持箭头、矩形、可移动和缩放的文字、撤销、重做、缩放及原始尺寸 PNG。
- Alt + Q 提取文字，Alt + Z 翻译截图。编辑器内可用「识别文字」或 Ctrl + Shift + O 识别标注前的原图，并复制全文或选定部分。
- 使用本地文字区域检测、分行识别及多语种复读，改善小字、深色界面、按钮、表格和中外文混排的识别。
- 独立绘制标注，在后台准备预览与剪贴板格式，减少大图编辑时的停顿。

### 启动与恢复

- 可从托盘启用当前用户登录自启，重复启动保持一个实例。解锁或唤醒后刷新快捷键。
- 关闭翻译浮窗后可继续划词。空闲时释放模型，后续请求按需加载。
- 保留最近两次运行的时间和状态，便于排查退出问题。详见[安全说明](SECURITY.md)。

### 安装提示

[独立 EXE](https://github.com/JackLumo/huanyi-translator/releases/download/v1.8.0/HuanYi-1.8.0-win-x64.exe) 和 [完整 ZIP](https://github.com/JackLumo/huanyi-translator/releases/download/v1.8.0/HuanYi-1.8.0-win-x64.zip) 包含相同的本机组件，二选一即可。程序未数字签名，请核对 [SHA-256](https://github.com/JackLumo/huanyi-translator/releases/download/v1.8.0/SHA256SUMS.txt)。旧版用户请先关闭自启并退出，将新版放入新目录，仅迁移个人短语与设置。不要混用模型或原生库。

纯图片、特殊界面、极小文字和已经消失的提示可能无法准确取词。请对照原文确认重要信息。Alt + A 会自动复制未标注的原图，请避免框选敏感内容。

## English summary

The first public Windows x64 release includes local translation into Simplified Chinese, mixed-language selection, region OCR, screenshot translation and editable annotations. It adds optional sign-in startup, shortcut recovery on resume and background image preparation. The executables are unsigned. Use a fresh installation directory and verify the published hashes. Alt + A automatically copies the original image before annotation. See the [English guide](docs/README.en.md) for setup and limitations.
