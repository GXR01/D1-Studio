param([string]$Editor = 'D:\unity\Editor\Tuanjie.exe')
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot)
$base = Join-Path (Split-Path $Editor) 'Data'
$fx = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
function Build-D1Executable([string]$Target,[string[]]$Sources,[string[]]$Refs,[string[]]$Extra) {
    $paths = @('mscorlib','System','System.Core','System.Xml','System.Web.Extensions') | ForEach-Object { "/reference:$fx\$_.dll" }
    $paths += $Refs | ForEach-Object { "/reference:$fx\$_.dll" }
    & "$base\NetCoreRuntime\dotnet.exe" "$base\DotNetSdkRoslyn\csc.dll" /nologo /noconfig /nostdlib /deterministic /optimize /target:winexe /langversion:9 /utf8output "/out:$Target" $paths $Extra $Sources
    if ($LASTEXITCODE) { throw "Failed compiling $Target" }
}
Build-D1Executable 'Packages/com.d1.codex/Tools~/D1CodexHost.exe' @('Tools/Host.cs') @('System.Windows.Forms','System.Drawing') @()
if (Test-Path Studio/App.cs) {
    $images = Get-ChildItem Studio/Art -Filter '*.png' | ForEach-Object { "/resource:$($_.FullName),$($_.Name)" }
    Build-D1Executable 'D1 Studio.exe' (Get-ChildItem Studio/*.cs).FullName @('System.Xaml','System.Drawing','System.Windows.Forms','WPF\PresentationCore','WPF\PresentationFramework','WPF\WindowsBase') (@('/resource:Studio/Theme.xaml,Theme','/win32manifest:Studio/App.manifest','/win32icon:Studio/Art/D1.ico') + $images)
}
