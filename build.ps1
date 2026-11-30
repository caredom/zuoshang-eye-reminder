# EyePet 构建脚本：使用 Windows 自带的 .NET Framework 4.8 编译器，无需安装任何 SDK
param([string]$OutputPath)
$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpf = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\WPF"
$fw = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319"

if (-not (Test-Path $csc)) { throw "找不到 csc.exe，这台机器没有 .NET Framework 4.x？" }

$refs = @(
    (Join-Path $wpf "PresentationFramework.dll"),
    (Join-Path $wpf "PresentationCore.dll"),
    (Join-Path $wpf "WindowsBase.dll"),
    (Join-Path $fw "System.Xaml.dll"),
    (Join-Path $fw "System.dll"),
    (Join-Path $fw "System.Core.dll"),
    (Join-Path $fw "System.Drawing.dll"),
    (Join-Path $fw "System.Windows.Forms.dll"),
    (Join-Path $fw "System.Xml.dll")
)

$sources = Get-ChildItem (Join-Path $root "src") -Filter *.cs | ForEach-Object { $_.FullName }
$out = if ($OutputPath) { $OutputPath } else { Join-Path $root "左大人护眼提醒.exe" }

$cscArgs = @(
    "/nologo",
    "/target:winexe",
    "/platform:anycpu",
    "/optimize+",
    "/codepage:65001",
    ("/win32manifest:" + (Join-Path $root "app.manifest")),
    ("/resource:" + (Join-Path $root "assets\zuoshang-idle-v2.png") + ",EyePet.Zuoshang.png"),
    ("/resource:" + (Join-Path $root "assets\zuoshang-rest.jpg") + ",EyePet.Rest.jpg"),
    ("/resource:" + (Join-Path $root "左大人护眼提醒.ico") + ",EyePet.Tray.ico"),
    ("/out:" + $out)
)
foreach ($r in $refs) { $cscArgs += ("/r:" + $r) }

$icon = Join-Path $root "左大人护眼提醒.ico"
if (Test-Path $icon) { $cscArgs += ("/win32icon:" + $icon) }

$cscArgs += $sources

& $csc $cscArgs
if ($LASTEXITCODE -ne 0) { throw "编译失败" }
Write-Host ("OK -> " + $out) -ForegroundColor Green
