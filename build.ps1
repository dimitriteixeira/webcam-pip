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

# O filtro de cor roda na placa de vídeo; o compilador dele também vem no Windows.
Add-Type @'
using System; using System.IO; using System.Runtime.InteropServices; using System.Text;
public static class Hlsl {
    [ComImport, Guid("8BA5FB08-5195-40e2-AC58-0D989C3A0102"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface Blob { [PreserveSig] IntPtr Pointer(); [PreserveSig] IntPtr Size(); }
    [DllImport("d3dcompiler_47.dll")]
    private static extern int D3DCompile(byte[] source, IntPtr size, [MarshalAs(UnmanagedType.LPStr)] string name, IntPtr defines, IntPtr include,
        [MarshalAs(UnmanagedType.LPStr)] string entry, [MarshalAs(UnmanagedType.LPStr)] string target, uint flags, uint flags2, out Blob code, out Blob errors);
    private static byte[] Read(Blob b) { var d = new byte[(int)b.Size()]; Marshal.Copy(b.Pointer(), d, 0, d.Length); return d; }
    public static void Compile(string from, string to) {
        byte[] source = File.ReadAllBytes(from); Blob code, errors;
        if (D3DCompile(source, (IntPtr)source.Length, Path.GetFileName(from), IntPtr.Zero, IntPtr.Zero, "main", "ps_2_0", 0, 0, out code, out errors) < 0)
            throw new Exception(errors == null ? "Falha ao compilar o filtro" : Encoding.ASCII.GetString(Read(errors)));
        File.WriteAllBytes(to, Read(code));
    }
}
'@
$shader = [IO.Path]::GetTempFileName()
[Hlsl]::Compile("$src\filtro.hlsl", $shader)

& "$fw\csc.exe" /nologo /utf8output /codepage:65001 /target:winexe /platform:x64 /optimize+ /warn:4 `
    "/out:$PSScriptRoot\WebcamPip.exe" "/win32icon:$src\app.ico" "/win32manifest:$src\app.manifest" `
    "/res:$src\Menu.xaml,Menu.xaml" "/res:$src\app.ico,app.ico" "/res:$shader,filtro.ps" $refs (Get-ChildItem "$src\*.cs").FullName
Remove-Item $shader
if ($LASTEXITCODE -ne 0) { throw 'A compilação falhou.' }
Write-Host "Pronto: $PSScriptRoot\WebcamPip.exe"
