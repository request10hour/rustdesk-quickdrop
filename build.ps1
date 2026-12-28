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
& $compiler /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /win32icon:QuickDrop.ico /win32manifest:app.manifest /out:QuickDrop.exe /r:Accessibility.dll /r:System.Xaml.dll @refs /resource:Panel.xaml /resource:QuickDrop.ico /resource:strings.tsv App.cs Sessions.cs Native.cs Board.cs Paths.cs Destination.cs Transfer.cs Lang.cs RustDeskLabels.cs
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed' }
Get-Item -LiteralPath .\QuickDrop.exe | Select-Object Name,Length,LastWriteTime
if ($Test) {
    & $compiler /nologo /codepage:65001 /warnaserror /out:PathTests.exe /resource:strings.tsv Paths.cs Lang.cs RustDeskLabels.cs PathTests.cs
    if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed' }
    & .\PathTests.exe
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed' }
}
