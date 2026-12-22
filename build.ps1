param(
    [switch]$SkipCursors
)

$ErrorActionPreference = "Stop"
$proj = $PSScriptRoot
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpf = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"

if (-not $SkipCursors) {
    Write-Host "[1/3] Generating 5 legendary flying sword cursor suites (Python + Pillow)..."
    python "$proj\src\generate_swords.py"
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

    Write-Host "[2/3] Generating 160x640 crystalline Qingzhu Fengyun blade sprites..."
    python "$proj\src\generate_array_blades.py"
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

Write-Host "[3/3] Compiling FlyingSwordTrail.exe (.NET Framework 4.8 WPF)..."
& $csc /nologo /target:winexe /optimize+ `
  /out:"$proj\FlyingSwordTrail.exe" `
  /win32manifest:"$proj\src\app.manifest" `
  /win32icon:"$proj\cursors\qingming\sword.ico" `
  /reference:"$wpf\PresentationCore.dll" `
  /reference:"$wpf\PresentationFramework.dll" `
  /reference:"$wpf\WindowsBase.dll" `
  /reference:"System.Xaml.dll" `
  /reference:"System.Windows.Forms.dll" `
  /reference:"System.Drawing.dll" `
  "$proj\src\FlyingSwordTrail.cs"

if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host "Build succeeded: $proj\FlyingSwordTrail.exe"
