$ErrorActionPreference = "Continue"
$script:bad = 0
function Check($name, $ok, $detail) { if ($ok) { "PASS ${name}: $detail" } else { "FAIL ${name}: $detail"; $script:bad++ } }
$root = (Get-Location).Path; $out = "$root\out"; New-Item -ItemType Directory -Force $out | Out-Null
$reg = "HKCU:\Control Panel\Cursors"
$fw = @("Framework64","FrameworkArm64") | ForEach-Object { "C:\Windows\Microsoft.NET\$_\v4.0.30319" } | Where-Object { Test-Path "$_\csc.exe" } | Select-Object -First 1
Copy-Item "$root\exe\FlyingSword.exe" "$root\wt\" -Force
& "$fw\csc.exe" /nologo /target:exe /optimize+ "/out:$root\wt\WinTest.exe" "/win32manifest:$root\src\app.manifest" "/reference:$fw\WPF\PresentationCore.dll" "/reference:$fw\WPF\PresentationFramework.dll" "/reference:$fw\WPF\WindowsBase.dll" /reference:System.Xaml.dll /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "/reference:$root\wt\FlyingSword.exe" "$root\wt\WinTest.cs"
if ($LASTEXITCODE) { exit $LASTEXITCODE }
Copy-Item "$root\exe\shape.exe" "$root\wt\"
$wt = "$root\wt\WinTest.exe"
# Windows 11 image: the first-login privacy page covers the desktop
Get-Process WWAHost,CloudExperienceHostBroker,UserOOBEBroker,msoobe -ErrorAction SilentlyContinue | ForEach-Object { "closing $($_.Name)"; Stop-Process $_ -Force }
Start-Sleep 4
(New-Object -ComObject WScript.Shell).SendKeys("{ESC}"); Start-Sleep 1
$d = "$env:TEMP\new folder"; New-Item -ItemType Directory -Force $d | Out-Null; Copy-Item exe\FlyingSword.exe $d
$settings = "HKCU:\Software\FlyingSwordTrail"
New-Item -Force $settings | Out-Null
Set-ItemProperty $settings TrailMode 1 -Type DWord
Set-ItemProperty $settings ClickRipple 0 -Type DWord
& $wt scale 1; Start-Sleep 3
$env:CHECK_REFRESH = "1"
& $wt "$out\alerts" trail; $script:bad += $LASTEXITCODE
"TOTAL FAILED $script:bad"
exit $script:bad
