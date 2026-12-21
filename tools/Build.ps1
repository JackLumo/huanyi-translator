[CmdletBinding()]
param(
    [switch]$Test,
    [string]$Runtime
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $root 'build'
$fx = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
$md = Join-Path $env:windir 'System32\WinMetadata'
$csc = Join-Path $fx 'csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { throw 'Requires Windows x64 with .NET Framework 4.8' }
if ($Runtime) { $Runtime = (Resolve-Path -LiteralPath $Runtime).Path }
. (Join-Path $PSScriptRoot 'StableBuild.ps1')
$null = New-Item -ItemType Directory -Force -Path $out
$flags = @('/nologo','/codepage:65001','/platform:x64','/optimize+','/debug-','/warnaserror+')
$refs = @('/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:System.Core.dll',
    '/r:System.Xaml.dll','/r:Accessibility.dll',"/r:$fx\System.Runtime.dll",
    "/r:$fx\System.Runtime.WindowsRuntime.dll","/r:$fx\System.Runtime.InteropServices.WindowsRuntime.dll")
foreach ($item in 'PresentationCore','PresentationFramework','UIAutomationClient','UIAutomationTypes','WindowsBase') {
    $refs += "/r:$fx\WPF\$item.dll"
}
foreach ($item in 'Media','Foundation','Globalization','Graphics','Storage','ApplicationModel') {
    $refs += "/r:$md\Windows.$item.winmd"
}
$resources = @('/link:NativeAutomation.dll','/resource:..\src\Resources\profiles.bin,Profiles',
    '/resource:..\src\Resources\runtime.sha256,RuntimeHashes',
    '/win32manifest:..\src\Resources\app.manifest','/win32icon:..\src\Resources\App.ico')
$source = @(Get-ChildItem -LiteralPath "$root\src" -File -Filter '*.cs' | Sort-Object Name | ForEach-Object { "..\src\" + $_.Name })
Push-Location -LiteralPath $out
try {
    & $csc @flags /out:ImportAutomation.exe ..\tools\ImportAutomation.cs
    if ($LASTEXITCODE) { throw 'Failed to compile the Windows interface importer' }
    & .\ImportAutomation.exe
    if ($LASTEXITCODE) { throw 'Failed to import Windows UI Automation interfaces' }
    & $csc @flags @refs @resources /unsafe /target:winexe /out:HuanYi.exe @source
    if ($LASTEXITCODE) { throw 'Application build failed' }
    Set-StableAssemblyId -Path "$out\HuanYi.exe"
    Write-Output 'Built build\HuanYi.exe (Windows x64)'
    if ($Test) {
        $tests = @(Get-ChildItem -LiteralPath "$root\tests" -File -Filter '*.cs' | Sort-Object Name | ForEach-Object { "..\tests\" + $_.Name })
        & $csc @flags @refs @resources /unsafe /main:HuanYi.Tests /out:Tests.exe @source @tests
        if ($LASTEXITCODE) { throw 'Test build failed' }
        if ($Runtime) { & .\Tests.exe $Runtime } else { & .\Tests.exe }
        if ($LASTEXITCODE) { throw 'Tests failed' }
    }
} finally { Pop-Location }
