# 运行组件与许可证

发行包可在本机完成翻译和文字识别。模型文件和第三方 DLL 单独分发，不存入 Git 仓库。自有代码的 [MIT + Commons Clause 1.0](../LICENSE) 仅适用于项目自有部分。下列独立组件遵循各自条款，完整归属见 [NOTICE.txt](../licenses/NOTICE.txt)。

| 组件 | 来源和版本 | 用途与许可 |
| --- | --- | --- |
| Hy-MT2-1.8B-GGUF | [Tencent，固定版本](https://huggingface.co/tencent/Hy-MT2-1.8B-GGUF/tree/6c541cd9ceb0f6ae60efb2c29fb597a498203db1) | 翻译模型，原始 Q6_K 文件，约 1.47 GB。[Apache 2.0](../licenses/Hy-MT2.txt) |
| llama.cpp、ggml | [b13435，Windows x64 CPU](https://github.com/ggml-org/llama.cpp/releases/tag/b13435) | 通过 C 接口运行 GGUF。仅取清单中的 CPU 动态库。[MIT](../licenses/llama.cpp.txt) |
| LLVM OpenMP | 随上述 CPU 包分发的 `libomp.dll` | [Apache 2.0 with LLVM Exceptions](../licenses/LLVM-OpenMP.txt) |
| ONNX Runtime | [1.32.0，Windows x64 CPU](https://github.com/microsoft/onnxruntime/releases/tag/v1.32.0) | 原始 `onnxruntime.dll` 改名为 `HuanYiOnnx.dll`，避免与系统组件同名。[MIT](../licenses/onnxruntime.txt) 与[第三方声明](../licenses/onnxruntime-NOTICES.txt) |
| PaddleOCR 文字检测和通用识别 | [PP-OCRv6 small det](https://huggingface.co/PaddlePaddle/PP-OCRv6_small_det_onnx)、[PP-OCRv6 medium rec](https://huggingface.co/PaddlePaddle/PP-OCRv6_medium_rec_onnx) | 屏幕文字定位、逐行识别。[Apache 2.0](../licenses/Apache-2.0.txt) |
| PaddleOCR 文字识别 | PP-OCRv5 mobile 的[韩文](https://huggingface.co/PaddlePaddle/korean_PP-OCRv5_mobile_rec_onnx)、[西里尔字母](https://huggingface.co/PaddlePaddle/cyrillic_PP-OCRv5_mobile_rec_onnx)、[泰文](https://huggingface.co/PaddlePaddle/th_PP-OCRv5_mobile_rec_onnx)、[阿拉伯字母](https://huggingface.co/PaddlePaddle/arabic_PP-OCRv5_mobile_rec_onnx)模型 | 本机补充识别。[Apache 2.0](../licenses/Apache-2.0.txt) |
| 越南文识别 | [dekthedev 的 PP-OCRv5 mobile 越南文模型](https://huggingface.co/dekthedev/PP-OCRv5-mobile-rec-vi-synth-RK3588) | ONNX 文件与 `vi_dict.txt` 仅改名，保留变音符号。[Apache 2.0](../licenses/Apache-2.0.txt) |
| langdetect | [1.0.9](https://pypi.org/project/langdetect/1.0.9/) 的公开语言统计表 | 20 种语言的量化特征，内嵌于程序。[许可](../licenses/langdetect.txt) 与[上游声明](../licenses/langdetect-NOTICE.txt) |

## 版本固定和转换

- [fetch_runtime.py](../tools/fetch_runtime.py) 固定原生库压缩包的 SHA-256 及翻译模型版本。仅提取清单指定的 DLL。
- [ocr-models.json](../tools/ocr-models.json) 为每个 OCR 模型或字符表记录源文件版本和原始 SHA-256。PaddlePaddle 的 YAML 列表被转换为 UTF-8 每行一个字符的标签文件。ONNX 权重本身没有改写。
- [runtime.sha256](../src/Resources/runtime.sha256) 记录 21 份最终文件的 SHA-256。下载还原、打包和应用启动时分别校验。
- [profiles.py](../tools/profiles.py) 将 langdetect 的公开统计特征转为 [profiles.bin](../src/Resources/profiles.bin)。如需验证，请将 1.0.9 源码包解压到仓库外，运行 `python .\tools\profiles.py ..\langdetect-1.0.9\langdetect\profiles ..\check.bin`，再用 `Get-FileHash` 比对生成文件与仓库内文件。

## Windows 组件

使用 Windows UI Automation、IAccessible2 提供的选区、Windows 自带 OCR、WPF、.NET Framework 4.8 以及兼容的 [Visual C++ x64 运行库](https://learn.microsoft.com/cpp/windows/latest-supported-vc-redist)。系统运行库不随应用打包。Windows OCR 的可用语言取决于系统语言组件。构建时的 PowerShell 和 Python 无需安装在最终用户的电脑上。

[构建与验证](BUILD.md) · [安全说明](../SECURITY.md) · [返回首页](../README.md)
