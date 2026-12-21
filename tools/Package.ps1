[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$Runtime,
    [string]$Python = 'python',
    [string]$OutputDirectory = '',
    [switch]$SkipTests
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$Runtime = (Resolve-Path -LiteralPath $Runtime).Path
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $root 'build\dist' }
$OutputDirectory = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
$builder = Join-Path $PSScriptRoot 'Build.ps1'
& $builder -Test:(-not $SkipTests) -Runtime $Runtime
. (Join-Path $PSScriptRoot 'StableBuild.ps1')
$compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
Push-Location -LiteralPath (Join-Path $root 'build')
try {
    & $Python ..\tools\package.py prepare $Runtime
    if ($LASTEXITCODE) { throw 'Failed to validate release inputs' }
    & $compiler /nologo /codepage:65001 /platform:x64 /optimize+ /debug- /warnaserror+ /target:winexe /out:Launcher.exe /r:System.Drawing.dll /r:System.Windows.Forms.dll /resource:payload.tsv,Payload /win32manifest:..\src\Resources\app.manifest /win32icon:..\src\Resources\App.ico ..\tools\Launcher.cs
    if ($LASTEXITCODE) { throw 'Failed to build launcher' }
    Set-StableAssemblyId -Path (Join-Path $root 'build\Launcher.exe')
    & $Python ..\tools\package.py bundle $Runtime $OutputDirectory
    if ($LASTEXITCODE) { throw 'Failed to package release' }
} finally {
    Pop-Location
}
