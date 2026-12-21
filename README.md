<p align="center">
  <img src="docs/assets/icon.png" alt="HuanYi" width="84" height="84">
</p>
<h1 align="center">划词翻译 · HuanYi</h1>
<p align="center">Windows 离线划词翻译、截图 OCR 与截图标注。选中文字，松开鼠标即可查看简体中文。</p>
<p align="center"><strong>数据只在本机处理。划词、截图、文字识别和翻译均离线完成，HuanYi 不上传原文、图片或译文。</strong></p>
<p align="center">
  <img src="docs/assets/version.svg" alt="v1.9.2">
  <img src="docs/assets/platform.svg" alt="Windows x64">
  <img src="docs/assets/license.svg" alt="Source available · MIT + Commons Clause 1.0">
</p>
<p align="center"><a href="README.md">简体中文</a> · <a href="docs/README.en.md">English</a> · <a href="docs/README.ar.md">العربية</a> · <a href="docs/README.ja.md">日本語</a> · <a href="docs/README.es.md">Español</a> · <a href="docs/README.pt-BR.md">Português (Brasil)</a></p>

**[下载独立 EXE](https://github.com/JackLumo/huanyi-translator/releases/download/v1.9.2/HuanYi-1.9.2-win-x64.exe)**　·　[完整 ZIP](https://github.com/JackLumo/huanyi-translator/releases/download/v1.9.2/HuanYi-1.9.2-win-x64.zip)　·　[源码 ZIP](https://github.com/JackLumo/huanyi-translator/releases/download/v1.9.2/HuanYi-1.9.2-source.zip)　·　[SHA-256 校验](https://github.com/JackLumo/huanyi-translator/releases/download/v1.9.2/SHA256SUMS.txt)　·　[版本说明](CHANGELOG.md)

在浏览器、聊天软件和文档中拖选文字，HuanYi 会在本机识别语种并显示中文。浮窗可以拖动、固定，也可以展开原文核对。遇到图片、扫描件或无法直接选择的网页文字，可以框选屏幕区域。

<p align="center">
  <img src="docs/assets/selection.png" width="47%" alt="中英韩混排，浮窗保留中文并列出短词对照">
  <img src="docs/assets/ocr.png" width="47%" alt="截图 OCR 原文，可复制或翻译">
</p>
<p align="center">
  <img src="docs/assets/annotation.png" width="94%" alt="截图标注中的箭头、矩形和文字">
</p>

以上界面使用虚构示例。程序界面和翻译目标均为简体中文，页面顶部可切换说明文档的语言。

## 四种用法

动图使用模拟内容。点击任意一张可放大查看。

<table>
  <tr>
    <td width="50%" align="center" valign="top">
      <strong>划词翻译</strong><br>
      <a href="docs/assets/select.gif"><img src="docs/assets/select.gif" alt="拖选文字，松开鼠标查看语种和译文。" width="100%"></a><br>
      拖选文字，松开鼠标查看语种和译文。
    </td>
    <td width="50%" align="center" valign="top">
      <strong>截图标注 · <kbd>Alt + A</kbd></strong><br>
      <a href="docs/assets/capture.gif"><img src="docs/assets/capture.gif" alt="框选后点右下角预览，画箭头，按 Esc 复制并关闭。" width="100%"></a><br>
      框选后点右下角预览，画箭头，按 Esc 复制并关闭。
    </td>
  </tr>
  <tr>
    <td width="50%" align="center" valign="top">
      <strong>截图 OCR · <kbd>Alt + Q</kbd></strong><br>
      <a href="docs/assets/ocr.gif"><img src="docs/assets/ocr.gif" alt="框选图片中的文字，核对后点「复制文字」。" width="100%"></a><br>
      框选图片中的文字，核对后点「复制文字」。
    </td>
    <td width="50%" align="center" valign="top">
      <strong>截图翻译 · <kbd>Alt + Z</kbd></strong><br>
      <a href="docs/assets/translate.gif"><img src="docs/assets/translate.gif" alt="框选外语，展开原文核对简体中文译文。" width="100%"></a><br>
      框选外语，展开原文核对简体中文译文。
    </td>
  </tr>
</table>

| 操作 | 会发生什么 | 剪贴板 |
| --- | --- | --- |
| 拖选文字后松手，或双击一个单词 | 在鼠标旁或固定位置显示译文。中文里夹少量外语时，尽量保留中文、编号和网址，并标出译文 | 不自动写入 |
| **Alt + A** | 点右下角预览可画箭头、矩形、打字、打马赛克或保存 PNG | 普通截图先复制原图，修改后自动更新 |
| **Alt + Q** | 框选识别文字，核对后可点「复制文字」或「翻译为中文」 | 仅点复制时写入文字 |
| **Alt + Z** | 框选后自动识别并翻译，展开原文可核对识别结果 | 不自动写入 |

例如选中「订单状态为 Pending，更新于 1시간 전」，浮窗会保留中文，列出「Pending → 待处理」和「1시간 전 → 1 小时前」。

### 编辑截图

普通截图会立即复制。鼠标悬停在右下角缩略图上约 0.3 秒可查看原始像素，移动鼠标可检查大图的不同区域。点击预览才打开编辑器。

按 **Esc** 复制当前图片并关闭编辑器，包括尚在输入的文字和已画好的标记。即使刚复制过 OCR 文字，Esc 也会改为复制图片。想保留刚复制的文字，请点「完成」。

- **箭头与矩形**　选工具后拖动鼠标。按住 Shift 可以画正方形，或把箭头对齐到水平、垂直或 45°。拖动箭头两端可以改方向和长度。
- **添加文字**　点「文字」后在图片上单击。输入时拖动左上角绿柄可移动文字，拖右下角可改大小。Enter 确认，Shift + Enter 换行。
- **修改标注**　直接拖动文字，拉四角或点工具栏的 + / − 调整字号，双击重新编辑。方向键微调，Delete 删除，Ctrl + Z 撤销，Ctrl + Y 重做。
- **识别并复制文字**　点击右上角「识别文字」或按 Ctrl + Shift + O。识别会略过箭头、文字等标记，保留马赛克遮盖。点「复制文字」可复制全部，选中一段后点「复制选中」只复制该段。
- **原尺寸查看与保存**　窗口根据截图大小自动适配，优先显示原始像素或整数倍放大。滚轮缩放，按住空格拖动图片。点左下角百分比或按 Ctrl + 1 查看原始像素，Ctrl + 0 适应窗口。Ctrl + S 保存原尺寸 PNG，切到目标窗口按 Ctrl + V 粘贴。

<details>
<summary>查看截图窗口内的 OCR 和复制按钮</summary>

<img src="docs/assets/editor-ocr.png" width="730" alt="长条截图等比放大，下方显示原图文字和复制按钮">

</details>

### 需要打码时，框选过程中按住 Shift

拖动时按住 **Shift**，看到「隐私截图」再松手。右下角只显示提示卡，不显示原图。点卡片，用「马赛克」或 **M** 框住所有敏感内容，四周多留一圈。核对后按 **Esc** 或点「完成」复制打码图。未加遮盖时不能导出隐私截图，点 × 可放弃。

马赛克使用与原图无关的不透明色块。导出时直接替换覆盖范围内的像素，编辑器 OCR 也会排除这些区域。编辑过程中可以撤销，原图仍在内存中。

<details>
<summary>查看先打码再复制的动图</summary>

<img src="docs/assets/redact.gif" width="960" alt="查看先打码再复制的动图">

</details>

> 普通 Alt + A 先复制原图。事后打码无法撤回其他软件已读到的副本。程序请求 Windows 排除剪贴板历史和跨设备同步，其他本机软件仍可能读取剪贴板。 [安全与隐私说明](SECURITY.md)

### 更换截图快捷键

单击托盘「译」，在对应卡片上点「更改」。用鼠标选择 Ctrl、Alt、Shift 和主键，或直接按下组合，再点「保存」。至少选 Ctrl 或 Alt 之一，主键可用字母、数字或 F1–F11。遇到冲突时建议用鼠标，避免触发其他软件。保存成功立即生效，重启后保留。失败会保留原设置。也可点「恢复默认」再保存。

<details>
<summary>更换截图快捷键</summary>

<img src="docs/assets/shortcuts.png" width="488" alt="更换截图快捷键">

</details>

## 下载与安装

适用于 Windows 10 1809 及以上或 Windows 11 的 x64 环境。需要 .NET Framework 4.8 和兼容的 Microsoft Visual C++ x64 运行库。翻译使用 CPU，无需独立显卡、账号或云端 API。程序包包含约 1.47 GB 的模型，建议为下载和解压合计预留至少 4 GB 磁盘空间。

1. 从 [Releases](https://github.com/JackLumo/huanyi-translator/releases) 选择独立 EXE 或完整 ZIP。**文件未数字签名**，请比对 SHA256SUMS.txt 中同名文件的值。可用 PowerShell 执行 `Get-FileHash .\HuanYi-1.9.2-win-x64.exe -Algorithm SHA256`。
2. **独立 EXE** 直接运行，首次解压至 `%LOCALAPPDATA%\HuanYi\1.9.2`。**完整 ZIP** 先解压到新的可写目录，再运行 `HuanYi.exe`。不要单独移动目录内的小程序。
3. 等待本机组件校验与模型加载。单击任务栏通知区域的「译」试译，右击可暂停、恢复、重新跟随鼠标或退出。拖动浮窗标题栏可固定位置，单击图钉可恢复跟随。
4. 右击「译」，勾选「登录时自动启动」即可在当前 Windows 账号登录时进入托盘。关闭浮窗或截图窗口不会退出程序。选择「退出」后，需手动打开或等下次登录。

<p align="center"><img src="docs/assets/trial.png" width="435" alt="托盘示例窗口与三个快捷键"></p>

## 升级与卸载

如果已启用登录自启，移动目录、升级或卸载前先取消勾选，换到新版后再开启。

- **升级**　先退出旧版本，新版本使用独立目录。可按需迁移 `离线组件` 里的 `常用短语.txt`、`专名对照.tsv`、`快捷键.ini` 和 `位置与选项.ini`，不要混用不同版本的模型和 DLL。
- **卸载**　从托盘退出，备份自己的短语后，删除对应版本的应用目录和下载文件。独立版还需删除对应的版本缓存目录。手动保存的 PNG 文件由你自行保管。

## 常见问题

**为什么浏览器里有些文字没有反应？**

Chrome、AdsPower、Ego 及其他软件能否直接取词取决于当前控件是否提供选区。右击托盘图标可开启本机高亮识别。若网页使用画布、限制选区、浮层已消失或窗口受保护，可能无法读取。对仍然可见的文字，可用 Alt + Z。

**截图或译文不准确怎么办？**

放大原图、减少背景干扰，尽量框选完整的一行。短词、特殊字体、语种混排和数字可能出错。单次翻译上限为 4,000 个 UTF-16 代码单元。遇到金额、否定、截止时间请务必对照原文。只含汉字的日语短词可能被当作中文。

**快捷键被占用，或提示缺少组件？**

点卡片标题或托盘菜单可直接启动相应功能。若提示「已占用」，点该卡片的「更改」换一组按键。若程序已暂停，请先恢复。组件缺失时解压完整包到新目录，必要时从[微软官网](https://learn.microsoft.com/cpp/windows/latest-supported-vc-redist)安装 x64 运行库。

**可以加自己的术语吗？**

退出程序后按[短语示例](docs/phrases.example.txt)编辑本机 UTF-8 文件 `离线组件\常用短语.txt`，再启动。内置界面短语有独立的匹配规则。自定义术语仅帮助模型理解语境，不能保证每次采用。

**如何固定地名或专有名词的译法？**

退出后，在「离线组件」里新建 UTF-8 文件 `专名对照.tsv`。每行依次填写原名、中文译名和可选的语种，列之间按一次 Tab。例如将 `North Station`、`北站`、`英语` 分成三列。重启后，完整名称可跨空格或换行匹配。不会用名称的一部分猜测译文。此文件只保存在本机，发布包不含个人专名。

## 源码与构建

在 Windows x64 的 PowerShell 中，进入项目根目录运行 `.\tools\Build.ps1 -Test`。该命令不需要网络。模型和原生组件独立校验，不存入 Git。完整功能测试和打包步骤见[构建指南](docs/BUILD.md)。

| 目录 | 内容 |
| --- | --- |
| [src](src/) | C#、WPF、Windows 取词、截图标注与本机翻译 |
| [tests](tests/) | 模拟文字、图片及回归测试 |
| [tools](tools/) | 编译、组件获取、打包和离线启动器 |
| [docs](docs/) | 多语言使用说明、[逐文件说明](docs/ARCHITECTURE.md)和[组件清单](docs/DEPENDENCIES.md) |
| [licenses](licenses/) | 第三方许可证和归属声明 |

## 联系与反馈

普通问题请使用 [GitHub Issues](https://github.com/JackLumo/huanyi-translator/issues)，仅提供模拟复现内容。安全与隐私问题请按 [SECURITY.md](SECURITY.md) 私下联系 Telegram [@YingYingUu](https://t.me/YingYingUu)。

## 许可证与商业授权

项目自有代码采用 [MIT + Commons Clause 1.0](LICENSE)，属于**源码可见项目**。允许企业内部使用，禁止未经授权转卖。若收费产品或服务的价值全部或主要来自本软件功能，也受销售限制。第三方组件保留各自的许可证。商业授权请联系 Telegram [@YingYingUu](https://t.me/YingYingUu)。
