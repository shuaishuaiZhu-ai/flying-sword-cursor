param(
    [switch]$SkipCursors
)

$ErrorActionPreference = "Stop"
$proj = $PSScriptRoot
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpf = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"

if (-not $SkipCursors) {
    Write-Host "[1/4] Generating 5 legendary flying sword cursor suites (Python + Pillow + numpy)..."
    python "$proj\src\generate_swords.py"
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

    Write-Host "[2/4] Baking sword arrays, the orrery and sky effects (Blender 4.5 with OpenVDB, g++ with OpenMP, CJK font)..."
    Write-Host "      Estimated total for all three generators on 8 CPU cores is 2-3 hours."
    python "$proj\src\generate_array_assets.py"
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    python "$proj\src\orrery_models.py"
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    python "$proj\src\sky_models.py"
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

$source = @(
    "/nologo", "/target:winexe", "/optimize+",
    "/win32manifest:$proj\src\app.manifest",
    "/win32icon:$proj\cursors\qingming\sword.ico",
    "/reference:$wpf\PresentationCore.dll",
    "/reference:$wpf\PresentationFramework.dll",
    "/reference:$wpf\WindowsBase.dll",
    "/reference:System.Xaml.dll",
    "/reference:System.Windows.Forms.dll",
    "/reference:System.Drawing.dll",
    "/reference:System.IO.Compression.dll",
    "/reference:System.Web.Extensions.dll",
    "$proj\src\FlyingSwordTrail.cs"
)
$source += (Get-ChildItem "$proj\src\Heaven*.cs" -File).FullName

Write-Host "[3/4] Compiling FlyingSwordTrail.exe (.NET Framework 4.8 WPF)..."
& $csc "/out:$proj\FlyingSwordTrail.exe" $source
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "[4/4] Compiling the single-file dist\FlyingSword.exe..."
New-Item -ItemType Directory -Force "$proj\dist" | Out-Null
$assets = "$proj\dist\assets.zip"
if (Test-Path $assets) { Remove-Item $assets }
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::Open($assets, "Create")
try {
    # The final sword lands on the cursor using cursor_160.png from each theme.
    Get-ChildItem "$proj\cursors", "$proj\large", "$proj\effects" -Recurse -File |
        Where-Object { $_.Name -notlike "preview_*" } |
        ForEach-Object {
            $name = $_.FullName.Substring($proj.Length + 1).Replace("\", "/")
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $_.FullName, $name)
        }
} finally { $zip.Dispose() }
& $csc "/out:$proj\dist\FlyingSword.exe" "/resource:$assets,assets.zip" $source
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Remove-Item $assets
Write-Host "Build succeeded: $proj\FlyingSwordTrail.exe, $proj\dist\FlyingSword.exe"
