# Compila WebcamPip.exe com o compilador C# que já vem no Windows (nada para instalar).
$ErrorActionPreference = 'Stop'
$fw  = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$wmd = "$env:WINDIR\System32\WinMetadata"
$src = Join-Path $PSScriptRoot 'src'
$refs = @(
    'System.dll', 'System.Core.dll', 'System.Drawing.dll', 'System.Windows.Forms.dll', 'System.Xaml.dll',
    'System.Runtime.dll', 'System.Runtime.InteropServices.WindowsRuntime.dll', 'System.Threading.Tasks.dll', 'System.Runtime.WindowsRuntime.dll',
    'WPF\WindowsBase.dll', 'WPF\PresentationCore.dll', 'WPF\PresentationFramework.dll'
) | ForEach-Object { "/r:$fw\$_" }
$refs += 'Foundation', 'Devices', 'Graphics', 'Media', 'Storage' | ForEach-Object { "/r:$wmd\Windows.$_.winmd" }

& "$fw\csc.exe" /nologo /utf8output /codepage:65001 /target:winexe /platform:x64 /optimize+ /warn:4 `
    "/out:$PSScriptRoot\WebcamPip.exe" "/win32icon:$src\app.ico" "/win32manifest:$src\app.manifest" `
    "/res:$src\Menu.xaml,Menu.xaml" "/res:$src\app.ico,app.ico" $refs (Get-ChildItem "$src\*.cs").FullName
if ($LASTEXITCODE -ne 0) { throw 'A compilação falhou.' }
Write-Host "Pronto: $PSScriptRoot\WebcamPip.exe"
