param([switch]$Test)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$framework = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
& $compiler /nologo /codepage:65001 /target:exe /r:System.Drawing.dll /out:IconMaker.exe Icon.cs
if ($LASTEXITCODE -ne 0) { throw 'Icon compilation failed' }
& .\IconMaker.exe
if ($LASTEXITCODE -ne 0) { throw 'Icon generation failed' }
$refs = @('WindowsBase', 'PresentationCore', 'PresentationFramework') | ForEach-Object { "/r:$framework\WPF\$_.dll" }
$core = @('/r:Accessibility.dll','/r:System.Web.Extensions.dll','/resource:strings.tsv','Sessions.cs','Native.cs','Paths.cs','Transfer.cs','Engine.cs','Bridge.cs','Lang.cs')
& $compiler /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /win32icon:QuickDrop.ico /win32manifest:app.manifest /out:QuickDrop.exe /r:System.Xaml.dll @refs /resource:Panel.xaml /resource:QuickDrop.ico App.cs Destination.cs @core
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed' }
Get-Item -LiteralPath .\QuickDrop.exe | Select-Object Name,Length,LastWriteTime
if ($Test) {
    & $compiler /nologo /codepage:65001 /platform:x64 /warnaserror /out:PathTests.exe @core PathTests.cs TransferTests.cs
    if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed' }
    & .\PathTests.exe
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed' }
}
