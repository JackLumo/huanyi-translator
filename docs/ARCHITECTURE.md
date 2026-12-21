# 文件与运行方式

HuanYi 是 Windows x64 的 C# 桌面程序，使用 .NET Framework 4.8、WPF 和 Windows 通知区域。文字和屏幕像素在本机处理。用户入口分为划词、截图标注、截图 OCR 及截图翻译。程序界面和译文使用简体中文。

## 从选区到译文

1. 主程序接收鼠标按键事件，按手势创建请求。当前窗口改变或发起新操作时，旧结果会失效。
2. 优先请求无障碍接口中的实际选区。浏览器还可以通过 IAccessible2 暴露已选范围。允许高亮识别时，程序可以短暂保留本次拖选的高亮像素作为补充。
3. 直接文本或本机 OCR 结果经过语种判断。混合段落拆分为待翻译片段和要保留的中文、标点、链接或编号。
4. 常见标签和时间短语由本地规则处理，其他内容交给本地翻译模型。结果通过数字与否定检查后送到浮窗。部分检查只能提示核对，无法判断所有语义差异。

## 程序文件

以下文件均位于 [src](../src/)。

| 文件 | 作用 |
| --- | --- |
| `Main.cs` | 程序入口、单实例、托盘操作、鼠标事件、翻译队列、取消及唤醒恢复 |
| `LoginStartup.cs` | 管理当前用户的登录快捷方式，避免覆盖其他目标 |
| `RunState.cs` | 仅在本机保留最近两次运行时间和状态 |
| `RuntimeFiles.cs` | 组件哈希校验、原生库搜索范围及运行库检查 |
| `Selection.cs` | 手势过滤、窗口归属、受保护控件检查、选区读取与文本清理 |
| `BrowserText.cs` | 调用 Windows 原生 UI Automation 的已选文本范围 |
| `WebRanges.cs` | 读取浏览器 IAccessible2 选区并检查手势位置 |
| `DragPreview.cs` | 缓存当前手势最近的选区或高亮掩码，过期即丢弃 |
| `Highlight.cs` | 从选区附近像素提取高亮并调用本机 OCR，提供 Windows OCR 后备路径 |
| `Languages.cs` | Unicode 文字系统判断、语种估计、语言名称和简繁转换 |
| `ProperNames.cs` | 读取本机可选的专名对照表，按完整名称查找译名和语种 |
| `MixedText.cs` | 在中文段落中定位、翻译并合并外语片段 |
| `UiText.cs` | 常见界面短语、混排翻译和译文一致性检查 |
| `ContextLabels.cs` | 依语境处理时间、数量、按钮及状态标签 |
| `Translation.cs` | llama.cpp 互操作、本机模型、术语、分段、生成与资源释放 |
| `Quality.cs` | 检查译文中可能丢失的否定与禁止含义 |
| `Popup.cs` | 浮窗、语种、原文对照、识别结果复制、位置和高亮选项 |
| `Trial.cs` | 通知区域示例与快捷键说明 |
| `InterfacePhrases.cs` | 常见界面短语的语种和译文、相对时间单位及带编号的会议室 |

## 截图和 OCR

| 文件 | 作用 |
| --- | --- |
| `RegionPicker.cs` | 多屏框选、物理像素坐标与 Shift 隐私截图状态 |
| `CaptureKeys.cs` | 快捷键注册、冲突回退与本地设置文件 |
| `ShortcutPanel.cs` | 示例窗口卡片、快捷键编辑和按键提示 |
| `CapturePreview.cs` | 不抢焦点的右下角预览、自动复制与隐私模式入口 |
| `CaptureLens.cs` | 按原始像素显示的悬停预览与指针定位 |
| `Mosaic.cs` | 不透明遮盖图案、输出像素替换与 OCR 遮盖 |
| `ScreenOcr.cs` | 限制选区大小，采集用户框选区域并做灰度、背景和对比度归一化 |
| `LocalOcr.cs` | 管理本地识别会话、候选语种、取消和空闲释放 |
| `OcrSession.cs` | 通过 ONNX Runtime C API 在 CPU 上运行模型 |
| `OcrLayout.cs` | 通过投影分行，合并附加符号，过滤部分边框 |
| `TextDetector.cs` | 在复杂界面中检测文字块，按行排序并适应各自背景 |
| `LineReader.cs` | 将单行模型输出解码为字符、位置和置信度 |
| `ScriptSpans.cs` | 依据字距与置信度对疑似漏读的混合文字局部重识别 |
| `SmallGlyphs.cs` | 在原始像素上核对日文半浊点与韩文数字前的空格，低置信度的短假名词可局部复读 |

## 标注与剪贴板

| 文件 | 作用 |
| --- | --- |
| `ScreenshotEditor.cs` | 编辑窗口生命周期，提交、撤销、复制与保存 |
| `MarkupDocument.cs` | 原始像素、矢量标注、历史、命中测试及不可变复制快照 |
| `MarkupToolbar.cs` | 工具、颜色、字号、线宽与底栏 |
| `MarkupViewport.cs` | 适应窗口、缩放、平移、预览底图和标注层 |
| `MarkupPreview.cs` | 仅针对放大预览的插值处理 |
| `MarkupInput.cs` | 鼠标拖动、选择、调整、键盘命令与吸附 |
| `MarkupText.cs` | 文字输入、移动和缩放手柄 |
| `MarkupOcr.cs` | 编辑器内保留遮盖的 OCR、结果面板和文字复制 |
| `ImageClipboard.cs` | Windows 剪贴板所有权、延迟呈现、DIB 和 PNG 编码及隐私标记 |
| `DeferredImage.cs` | 在后台准备当前快照，避免旧任务覆盖新复制内容 |

## 资源、构建与测试

| 文件或目录 | 作用 |
| --- | --- |
| `src/Resources/App.ico`、`app.manifest` | 图标、程序版本、普通用户权限与多屏 DPI 声明 |
| `src/Resources/profiles.bin` | 转换后的公开语言统计特征 |
| `src/Resources/runtime.sha256` | 所有模型、标签和原生组件的校验值 |
| `tools/Build.ps1`、`ImportAutomation.cs` | 编译程序和测试，导入系统无障碍接口 |
| `tools/StableBuild.ps1` | 规范化自有程序集的构建元数据 |
| `tools/fetch_runtime.py`、`ocr-models.json` | 获取、转换并核对固定版本的公开依赖 |
| `tools/profiles.py`、`MakeIcon.cs` | 重建语言特征与多尺寸应用图标 |
| `tools/Package.ps1`、`package.py`、`files.txt` | 分发文件构建入口、打包逻辑和源码白名单 |
| `tools/Launcher.cs` | 验证、解包并运行独立 EXE 的离线启动器 |
| `tests/Tests.cs`、`RecognitionTests.cs` | 测试入口、翻译质量检查和模拟界面识别 |
| `tests/SmallGlyphTests.cs` | 不同缩放倍率下的日文半浊点、相似笔画与韩文数字间距测试 |
| `tests/WrappedSelectionTests.cs` | 测试换行选区的边界、相邻文字隔离、拖选方向及专名匹配 |
| `tests/MarkupTests.cs`、`EditorTests.cs` | 标注几何、像素、缩放、输入和编辑动作 |
| `tests/ShortcutTests.cs` | 改键、冲突、注册重试与配置读写测试 |
| `tests/CaptureTests.cs` | 预览、隐私模式、像素对比、文字输入与 Esc 复制测试 |
| `tests/DeferredImageTests.cs` | 不触及真实剪贴板的复制顺序与后台准备测试 |
| `tests/StartupTests.cs`、`PopupTests.cs` | 临时目录内的自启、状态记录与浮窗关闭行为 |
| `docs/README.*.md`、`docs/assets/` | 六种语言的指南、图标、徽章、模拟界面截图及 GIF 操作演示 |
| `docs/QUICKSTART.txt`、`phrases.example.txt` | 发行包内的快速说明与空白术语模板 |
| `licenses/`、`LICENSE` | 第三方许可与本项目使用条件 |
| `.github/ISSUE_TEMPLATE/bug.yml` | 仅使用模拟内容的问题模板 |
| `.gitignore`、`.gitattributes` | 排除个人和构建文件，约定换行和二进制格式 |

更多信息见[构建方法](BUILD.md)、[依赖清单](DEPENDENCIES.md)、[安全说明](../SECURITY.md)及[版本记录](../CHANGELOG.md)。
