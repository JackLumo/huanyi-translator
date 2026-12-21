# 版本记录 · Release notes

## [v1.9.2](https://github.com/JackLumo/huanyi-translator/releases/tag/v1.9.2)

- 修复高亮选区从上一行末尾换到下一行开头时，字母边缘或整行笔画被裁掉的问题。支持从两个方向拖选。
- 对相邻两行中符合自动换行特征的拉丁字母词组，将空格还原后一起翻译。保留句末标点、数字和段落分隔。
- 支持可选的本机专名对照表。完整名称可以指定中文译法和语种，发布包不包含个人对照表。

This update restores strokes at the edges of a wrapped selection. It joins Latin words split at opposite margins and supports an optional local list of exact translations for proper names.

## [v1.9.1](https://github.com/JackLumo/huanyi-translator/releases/tag/v1.9.1)

- 改善小字号日文识别。用原图中的笔画区分「ペ」与「ベ」等相似字符，对置信度较低的短假名词再次识别。
- 依据实际字距，减少「멤버 125명」等韩文标签中数字前的空格丢失。
- 补充不同缩放倍率下的相似笔画、连写数字和空格测试。快捷键、截图复制时机和隐私模式保持不变。

This patch improves recognition of small Japanese kana and spacing before numbers in Korean labels. It uses the existing local models and keeps the same shortcuts and clipboard behaviour.

## [v1.9.0](https://github.com/JackLumo/huanyi-translator/releases/tag/v1.9.0)

- Alt + A 框选后自动复制，右下角显示预览。悬停查看原始像素，点击才打开编辑器。编辑器优先按 100% 或整数倍显示，支持箭头、矩形、文字和马赛克。
- 编辑器内按 Esc 复制当前图片并关闭。刚复制了 OCR 文字时，点「完成」可保留这段文字。
- 单击托盘「译」，点卡片上的「更改」自定义截图、OCR 和翻译快捷键。新组合被占用时保留原设置。
- 增加多语种界面短语与相对时间识别，改进以中文为主的短句中的外语识别。请核对原文中的数字、时间与否定表达。
- 六种语言的使用说明新增四段操作动图、隐私截图演示及快捷键设置示例。

### 先打码再复制

普通 Alt + A 会先复制原图。需要遮盖隐私时，在拖动框选时按住 **Shift**，确认出现「隐私截图」再松开鼠标。点击右下角卡片，用「马赛克」或 M 完整覆盖敏感区域，检查边缘，再按 Esc 复制打码图。遮盖的像素在导出时被替换。后续修改无法撤回其他程序已读取的内容。请阅读[安全与隐私说明](https://github.com/JackLumo/huanyi-translator/blob/v1.9.0/SECURITY.md)。

升级前请在托盘取消旧版登录自启并退出，再将新版安装到新目录。按需迁移个人短语、浮窗和快捷键设置，重新勾选登录自启。请勿混用不同版本的模型和 DLL。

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
- 保留最近两次运行的时间和状态，便于排查退出问题。详见[安全说明](https://github.com/JackLumo/huanyi-translator/blob/v1.8.0/SECURITY.md)。

### 安装提示

[独立 EXE](https://github.com/JackLumo/huanyi-translator/releases/download/v1.8.0/HuanYi-1.8.0-win-x64.exe) 和 [完整 ZIP](https://github.com/JackLumo/huanyi-translator/releases/download/v1.8.0/HuanYi-1.8.0-win-x64.zip) 包含相同的本机组件，二选一即可。程序未数字签名，请核对 [SHA-256](https://github.com/JackLumo/huanyi-translator/releases/download/v1.8.0/SHA256SUMS.txt)。旧版用户请先关闭自启并退出，将新版放入新目录，仅迁移个人短语与设置。不要混用模型或原生库。

纯图片、特殊界面、极小文字和已经消失的提示可能无法准确取词。请对照原文确认重要信息。Alt + A 会自动复制未标注的原图，请避免框选敏感内容。

## English summary

The first public Windows x64 release includes local translation into Simplified Chinese, mixed-language selection, region OCR, screenshot translation and editable annotations. It adds optional sign-in startup, shortcut recovery on resume and background image preparation. The executables are unsigned. Use a fresh installation directory and verify the published hashes. Alt + A automatically copies the original image before annotation. See the [English guide](https://github.com/JackLumo/huanyi-translator/blob/v1.8.0/docs/README.en.md) for setup and limitations.
