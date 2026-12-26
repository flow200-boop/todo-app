$ErrorActionPreference = "Stop"

$root = $PSScriptRoot
$srcDir = Join-Path $root "src"
$outExe = Join-Path $root "TodoApp.exe"
$iconPath = Join-Path $srcDir "TodoApp.ico"
$manifestPath = Join-Path $srcDir "app.manifest"
$fxDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wpfDir = Join-Path $fxDir "WPF"
$csc = Join-Path $fxDir "csc.exe"

if (-not (Test-Path $csc)) {
    throw "Could not find C# compiler at $csc"
}

Write-Host "1/2 Generating app icon..."
& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $srcDir "make_icon.ps1") -OutputPath $iconPath
if ($LASTEXITCODE -ne 0) {
    throw "Icon generation failed."
}

Write-Host "2/2 Compiling standalone TodoApp.exe..."
$sources = @(
    (Join-Path $srcDir "TodoItem.cs"),
    (Join-Path $srcDir "JsonCodec.cs"),
    (Join-Path $srcDir "TodoStore.cs"),
    (Join-Path $srcDir "MainWindow.cs"),
    (Join-Path $srcDir "Program.cs")
)

$args = @(
    "/nologo",
    "/target:winexe",
    "/platform:anycpu",
    "/optimize+",
    "/out:$outExe",
    "/win32icon:$iconPath",
    "/win32manifest:$manifestPath",
    "/r:$wpfDir\PresentationCore.dll",
    "/r:$wpfDir\PresentationFramework.dll",
    "/r:$wpfDir\WindowsBase.dll",
    "/r:$fxDir\System.Xaml.dll",
    "/r:$fxDir\System.Drawing.dll",
    "/r:$fxDir\System.Web.Extensions.dll",
    "/r:$fxDir\System.Xml.dll"
) + $sources

& $csc $args
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed."
}

$info = Get-Item $outExe
Write-Host "SUCCESS: $($info.FullName) ($($info.Length) bytes)"
