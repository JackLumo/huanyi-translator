# 安全与隐私 · Security and privacy

安全报告请私发 Telegram [@YingYingUu](https://t.me/YingYingUu)。普通问题可提交 [GitHub Issues](https://github.com/JackLumo/huanyi-translator/issues)。请使用模拟文字复现，说明受影响的版本、Windows 版本、预期结果和实际现象。请勿发送真实选区、截图、凭据、崩溃转储、浏览器配置、个人短语或完整本机路径。

## 使用前请了解

- **Alt + A 会先复制原图。** 即使随后遮挡文字、取消编辑或关闭窗口，未标注的原图也可能已经被其他本机程序读取。不要用截图标注功能处理需要保密或永久打码的内容。
- 划词时，程序观察鼠标按键变化和指针位置，通过 Windows 无障碍接口请求选区。程序不模拟 Ctrl + C，也不读取剪贴板历史。对于浏览器，启用本机高亮识别后可能在拖选中和松手时临时读取附近屏幕像素，多行时可能覆盖窗口宽度。只有与高亮匹配的区域会进入备用 OCR。可右击托盘图标关闭此选项。
- 程序会尝试跳过标明为密码的控件，但无法识别所有自定义表单。在密码管理器、网银、远程桌面或处理敏感文档时，请从托盘暂停或退出程序。手动截图时，任何在所选区域内可见的内容都可能被读取。
- 正常识别及翻译使用本机 CPU、随包模型和可用的 Windows 本地 OCR，应用不调用云端接口，不含广告、统计服务、自动更新或数据上传代码。ONNX Runtime 在创建会话前关闭遥测。下载应用、用构建脚本获取公开依赖或访问反馈链接需要联网。
- 复制图片使用 Windows 位图和 PNG 格式，应用会请求排除剪贴板历史与跨设备同步。复制识别结果也请求禁用历史和漫游。应用无法约束第三方剪贴板管理器、远程会话、操作系统故障报告或其他能访问屏幕和进程内存的软件。
- 选区、译文和图片按操作在内存中处理。程序不保存这些内容的历史。用户主动保存的 PNG、剪贴板持有的副本和系统管理的内存或转储可能保留数据。应用不保证物理内存的安全擦除。

## 本地文件与启动项

| 位置 | 内容 |
| --- | --- |
| `离线组件/常用短语.txt` | 用户自行维护的可选术语，明文 UTF-8 |
| `离线组件/位置与选项.ini` | 高亮识别选项和浮窗位置 |
| `离线组件/运行状态.ini` | 最近两次运行各一行 UTC 时间和状态，不含选区、路径或异常详情。上次停留在 `Running` 只表示没有记下正常退出，无法证明崩溃 |
| Windows 当前用户的启动文件夹 | 用户勾选「登录时自动启动」后创建的 `划词翻译.lnk`。取消勾选即可移除本版本的快捷方式 |
| `%LOCALAPPDATA%\HuanYi\1.8.0` | 使用独立 EXE 时生成的应用目录，含相同的离线组件和设置 |

不要把个人安装目录打包上传。应用正常运行不需要管理员权限。升级或卸载前请关闭自启并退出，按需备份自己的术语。可以在退出后删除运行状态文件。

## 下载与完整性

发布的 EXE 没有数字签名。请从[项目发布页](https://github.com/JackLumo/huanyi-translator/releases)下载并比对 SHA-256。校验值可检出文件损坏，不能代替可信的签名或独立的发布方验证。请勿关闭 Windows 安全防护或从不明来源下载单个 DLL。

程序启动时核对离线组件的 SHA-256，拒绝缺失、被改写的清单文件项和组件目录内不认识的 DLL。请使用普通用户可写且其他人无法修改的新目录。校验无法保护已被替换的主程序、受损的操作系统或具有本地写入权限的恶意进程。模型可能漏译、增译或误识别数字和否定。请人工核对重要内容。

## Reporting in English

For security or privacy issues, contact [@YingYingUu](https://t.me/YingYingUu) privately. Include the affected version, Windows version, impact and a minimal reproduction with invented data. Keep sensitive material out of public issues. Never send real selections, screenshots, credentials, profiles, dumps or personal paths.

Selection uses accessibility providers and optional local processing of highlighted pixels. Recognition and translation run locally. Pause the app before handling sensitive content. **Alt + A places the original image on the clipboard before you can redact it.** Other apps may read clipboard data even though HuanYi requests exclusion from history and sync. PNGs you save and personal glossary entries remain on disk. The optional sign-in shortcut belongs to the current user. The local status file holds at most two UTC timestamps and status codes. Downloads are unsigned. Check release hashes and use a trusted, private installation directory.
