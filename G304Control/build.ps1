$ErrorActionPreference = "Stop"

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    throw "csc.exe not found at $csc"
}

$srcDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$outExe = Join-Path (Split-Path -Parent $srcDir) "G304Control.exe"
$iconPath = Join-Path $srcDir "app.ico"

$sources = @(
    (Join-Path $srcDir "Program.cs"),
    (Join-Path $srcDir "G304HidController.cs"),
    (Join-Path $srcDir "TrayIconGenerator.cs"),
    (Join-Path $srcDir "ClaudeControls.cs"),
    (Join-Path $srcDir "MainForm.cs")
)

& $csc /nologo /target:winexe /optimize+ /out:$outExe /reference:System.dll,System.Drawing.dll,System.Windows.Forms.dll @sources
if ($LASTEXITCODE -ne 0) { throw "Compilation (pass 1) failed" }

& $outExe --gen-icon $iconPath | Out-Null
if (-not (Test-Path $iconPath)) { throw "Failed to generate app.ico" }

& $csc /nologo /target:winexe /optimize+ /win32icon:$iconPath /out:$outExe /reference:System.dll,System.Drawing.dll,System.Windows.Forms.dll @sources
if ($LASTEXITCODE -ne 0) { throw "Compilation (pass 2) failed" }

Write-Host "Build succeeded: $outExe"
