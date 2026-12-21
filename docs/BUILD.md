# 构建与验证 · Building HuanYi

使用 Windows x64、.NET Framework 4.8、Windows PowerShell 5.1 或 PowerShell 7，以及 Windows 自带的 WPF、UI Automation 和 WinRT 元数据。构建脚本调用 64 位 .NET Framework 自带的 C# 编译器，不需要 Visual Studio 或 NuGet。程序运行和完整功能测试还需要兼容的 [Visual C++ x64 运行库](https://learn.microsoft.com/cpp/windows/latest-supported-vc-redist)。系统语言、安装的字体和 Windows 版本可能影响图片识别测试。

## 一、编译和核心检查

在仓库根目录执行以下命令。若系统策略限制脚本，请遵守本机的管理策略。

```powershell
.\tools\Build.ps1 -Test
```

程序生成在 `build\HuanYi.exe`。构建从本机 UIAutomationCore 类型库生成互操作程序集，并将用到的接口嵌入主程序。核心测试使用虚构文字、内存图片、模拟剪贴板接收器和临时文件夹，不会读取真实选区、改写系统剪贴板或创建真实的登录启动项。仅构建主程序时可省略 `-Test`。

## 二、准备运行组件

请选择一种方式，目录名称和相对位置可按需调整。

**已有完整程序包**

从 [v1.9.2](https://github.com/JackLumo/huanyi-translator/releases/tag/v1.9.2) 下载完整 ZIP，比对 SHA-256 后将它解压到仓库外的 `..\portable`。直接指定其中的 `离线组件` 文件夹。建议使用全新解压的副本，避免已有个人词库改变测试结果。

```powershell
$runtime = (Resolve-Path -LiteralPath '..\portable\离线组件').Path
```

**从上游还原**

需要 Python 3.10 或更新版本，仅使用标准库。脚本从 GitHub 和 Hugging Face 获取固定版本的公开文件，检查原始下载和最终组件的 SHA-256。首次准备需要网络及足够的临时空间。指定尚不存在的目标目录。若校验失败，请核对网络与版本，不要跳过校验。

```powershell
python .\tools\fetch_runtime.py ..\runtime
$runtime = (Resolve-Path -LiteralPath '..\runtime').Path
```

[依赖说明](DEPENDENCIES.md)列出了模型来源、版本与许可证。下载器独立于应用，不会在程序启动或运行时执行。

## 三、使用真实本机模型验证

```powershell
.\tools\Build.ps1 -Test -Runtime $runtime
```

这一步额外检查多语言翻译、取消与恢复、否定表达、混合文字、深浅色界面、多行及表格识别。成功时输出通过数和 `0 failed`。不同渲染环境可能产生细微的字符差别。测试集是回归检查，无法预测任意网页的识别率。

如需直接运行自行编译的版本，可新建一个单独的目录，按清单复制依赖。请勿在已有的个人安装目录中执行。

```powershell
$testApp = New-Item -ItemType Directory -Path '..\huanyi-test'
$parts = New-Item -ItemType Directory -Path (Join-Path $testApp.FullName '离线组件')
Copy-Item -LiteralPath '.\build\HuanYi.exe' -Destination $testApp.FullName
foreach ($entry in Get-Content -LiteralPath '.\src\Resources\runtime.sha256') {
    $name = $entry.Substring(66)
    Copy-Item -LiteralPath (Join-Path $runtime $name) -Destination $parts.FullName
}
& (Join-Path $testApp.FullName 'HuanYi.exe')
```

同一登录会话只运行一个实例。测试不同版本时先从托盘退出旧版。单独运行主程序不会自动安装启动项。

## 四、制作发布文件

在仓库根目录执行。使用 Python 3.10 及以上版本，指定一个新的输出目录。如 Python 不在 PATH 中，使用 `-Python` 指定解释器的位置。

```powershell
.\tools\Package.ps1 -Runtime $runtime -OutputDirectory ..\dist
```

| 文件 | 用途 |
| --- | --- |
| `HuanYi-1.9.2-win-x64.exe` | 带完整离线组件的自解压启动器 |
| `HuanYi-1.9.2-win-x64.zip` | 便携目录，含程序、模型、示例词库与许可 |
| `HuanYi-1.9.2-source.zip` | 与发布版本对应的源码、文档、测试和构建工具 |
| `SHA256SUMS.txt` | 前三项的 SHA-256 |

`tools/files.txt` 限定源码包文件。`src/Resources/runtime.sha256` 限定组件内容。打包器在编译启动器前后核对相同的载荷。ZIP 使用固定顺序、固定时间和存储模式。`StableBuild.ps1` 规范化自有未签名程序集的时间戳和模块标识。相同环境下可以分别从仓库和源码 ZIP 重建并比较哈希。不同系统类型库、编译器、换行或工具版本可能产生不同字节。第三方二进制文件保持原样。

## 五、校验与离线解包

```powershell
Push-Location ..\dist
try {
    foreach ($line in Get-Content -LiteralPath '.\SHA256SUMS.txt') {
        if ($line -notmatch '^([a-f0-9]{64})  (HuanYi-[a-zA-Z0-9.-]+\.(exe|zip))$') { throw 'Invalid manifest' }
        $name = $Matches[2]
        $expected = $Matches[1]
        if ((Get-FileHash -LiteralPath $name -Algorithm SHA256).Hash -ne $expected) { throw "Mismatch $name" }
    }
    $exe = '.\HuanYi-1.9.2-win-x64.exe'
    $result = Start-Process -WindowStyle Hidden -FilePath $exe -ArgumentList '--verify' -Wait -PassThru
    if ($result.ExitCode -ne 0) { throw 'Embedded file verification failed' }
} finally {
    Pop-Location
}
```

对已经信任的启动器，参数 `--verify` 仅校验内嵌文件。参数 `--extract-only` 后接一个不存在的目标目录可仅解包。返回码 0 表示成功，1 表示读取、校验或解包失败，2 表示参数错误，3 表示目标已存在。不要执行尚未核对来源和发布哈希的程序。

[返回首页](../README.md)
