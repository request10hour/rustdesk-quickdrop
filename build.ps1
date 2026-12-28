param(
    [switch]$Test,
    [ValidateSet('x64','arm64')][string]$Arch='x64',
    [string]$CompilerPath,
    [string]$ReferencePath,
    [string]$WixBin
)
$ErrorActionPreference = 'Stop'
if ($CompilerPath) { $CompilerPath=(Resolve-Path -LiteralPath $CompilerPath).Path }
if ($ReferencePath) { $ReferencePath=(Resolve-Path -LiteralPath $ReferencePath).Path }
if ($WixBin) { $WixBin=(Resolve-Path -LiteralPath $WixBin).Path }
Push-Location
try {
Set-Location -LiteralPath $PSScriptRoot
$framework = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
if ($CompilerPath) { $compiler=$CompilerPath }
if ($Arch -eq 'arm64' -and !$CompilerPath) { throw 'Pass -CompilerPath with a Roslyn csc.exe that supports /platform:arm64.' }
& $compiler /nologo /codepage:65001 /target:exe /r:System.Drawing.dll /out:IconMaker.exe Icon.cs
if ($LASTEXITCODE -ne 0) { throw 'Icon compilation failed' }
& .\IconMaker.exe
if ($LASTEXITCODE -ne 0) { throw 'Icon generation failed' }
$wpf=if ($ReferencePath) { $ReferencePath } else { "$framework\WPF" }
$refs = @('WindowsBase', 'PresentationCore', 'PresentationFramework') | ForEach-Object { "/r:$wpf\$_.dll" }
$core = @('/r:Accessibility.dll','/r:System.Web.Extensions.dll','/resource:strings.tsv','Sessions.cs','Native.cs','Paths.cs','Transfer.cs','Engine.cs','Bridge.cs','Lang.cs')
$file=if ($Arch -eq 'arm64') { 'QuickDrop-arm64.exe' } else { 'QuickDrop.exe' }
$flags=@("/platform:$Arch", "/define:$($Arch.ToUpperInvariant())")
if($CompilerPath) { $flags+='/deterministic+' }
& $compiler /nologo /codepage:65001 /target:winexe @flags /optimize+ /win32icon:QuickDrop.ico /win32manifest:app.manifest "/out:$file" /r:System.Xaml.dll @refs /resource:Panel.xaml /resource:QuickDrop.ico App.cs Destination.cs @core
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed' }
Get-Item -LiteralPath $file | Select-Object Name,Length,LastWriteTime
if ($WixBin) {
    & "$WixBin\candle.exe" -nologo -arch $Arch "-dInputFile=$file" -out QuickDrop.wixobj packaging\QuickDrop.wxs
    if ($LASTEXITCODE -ne 0) { throw 'WiX compilation failed' }
    & "$WixBin\light.exe" -nologo -spdb -out "QuickDrop-windows-$Arch.msi" QuickDrop.wixobj
    if ($LASTEXITCODE -ne 0) { throw 'WiX linking failed' }
}
if ($Test) {
    # Run managed tests on the build host, even when cross-compiling.
    & $compiler /nologo /codepage:65001 /platform:anycpu /warnaserror /out:PathTests.exe @core PathTests.cs TransferTests.cs
    if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed' }
    & .\PathTests.exe
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed' }
}
} finally { Pop-Location }
