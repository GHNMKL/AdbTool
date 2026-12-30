# 重新编译 AdbTool.exe（需要 Windows 自带的 .NET Framework 4.x，无需安装 Visual Studio）
$ErrorActionPreference = 'Stop'
$dir = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { $csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe" }
if (-not (Test-Path $csc)) { throw "未找到 csc.exe" }
$src = Get-ChildItem -Path $dir -Filter *.cs | Where-Object { $_.Name -notlike '_*' } | ForEach-Object { $_.FullName }
& $csc /nologo /target:winexe /optimize+ /win32icon:"$dir\AdbTool.ico" /out:"$dir\AdbTool.exe" `
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll $src
if ($LASTEXITCODE -ne 0) { throw "编译失败" }
Write-Host "编译完成: $dir\AdbTool.exe"
