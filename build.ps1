param([switch]$Test)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
  $fx = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
  $meta = "$env:windir\System32\WinMetadata"
  $refs = @('System.Runtime','System.Runtime.WindowsRuntime','System.Runtime.InteropServices.WindowsRuntime','System.ObjectModel','System.Collections','System.Threading.Tasks','System.Drawing','System.Xaml','WPF\WindowsBase','WPF\PresentationFramework','WPF\PresentationCore') | ForEach-Object { "/r:$fx\$_.dll" }
  $refs += @('Foundation','Storage','Media','Graphics','Globalization') | ForEach-Object { "/r:$meta\Windows.$_.winmd" }
  New-Item -ItemType Directory -Path bin -Force | Out-Null
  $options = @('/nologo','/optimize+','/platform:x64','/codepage:65001','/langversion:5')
  if (Test-Path src\Window.xaml) { $options += '/resource:src\Window.xaml,Window.xaml' }
  if (Test-Path src\WeMask.ico) { $options += '/win32icon:src\WeMask.ico' }
  if ($Test) {
    & "$fx\csc.exe" @options @refs /target:exe /out:bin\Tests.exe /main:Tests src\*.cs tests\*.cs
    if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
    & .\bin\Tests.exe
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed' }
  } else {
    & "$fx\csc.exe" @options @refs /target:winexe /out:bin\WeMask.exe src\*.cs
    if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
  }
} finally { Pop-Location }
