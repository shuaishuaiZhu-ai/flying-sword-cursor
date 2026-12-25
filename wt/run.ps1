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
New-Item -ItemType Directory "$root\allptr" | Out-Null; Copy-Item cursors, large "$root\allptr" -Recurse
& $wt loadall "$root\allptr"; $script:bad += $LASTEXITCODE
"== app"
& $wt "$out\app"; $script:bad += $LASTEXITCODE
"== folder version scripts"
$size0 = & $wt measure
powershell -NoProfile -ExecutionPolicy Bypass -File apply_cursor.ps1 -CursorSize 96
$w = & $wt measure; Check "apply_cursor.ps1 96" ($w -eq "96") "arrow $w"
powershell -NoProfile -ExecutionPolicy Bypass -File restore_cursor.ps1
$w = & $wt measure; Check "restore_cursor.ps1" ($w -eq $size0) "arrow $size0 -> $w"
Remove-Item original_cursors_backup.json
"== bat files"
$bats = Get-ChildItem *.bat | Sort-Object Length
Start-Process cmd -ArgumentList "/c", "`"$($bats[0].FullName)`"" ; Start-Sleep 14
Check "start bat" ([bool](Get-Process FlyingSwordTrail -ErrorAction SilentlyContinue)) "arrow $(& $wt measure) $((Get-ItemProperty $reg).Arrow)"
Start-Process cmd -ArgumentList "/c", "`"$($bats[1].FullName)`"" ; Start-Sleep 12
Check "restore bat" (-not (Get-Process FlyingSwordTrail -ErrorAction SilentlyContinue)) "arrow $(& $wt measure) $((Get-ItemProperty $reg).Arrow)"
"== single file, started like a user"
$d = "$env:TEMP\new folder"; New-Item -ItemType Directory -Force $d | Out-Null; Copy-Item exe\FlyingSword.exe $d
$run = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
"Run key existed: $(Test-Path $run)"; if (-not (Test-Path $run)) { New-Item $run | Out-Null }
Set-ItemProperty $run FlyingSwordTrail '"C:\old place\FlyingSword.exe" --startup'
$p = Start-Process "$d\FlyingSword.exe" -PassThru; Start-Sleep 8
$v = (Get-ItemProperty $run).FlyingSwordTrail
Check "moved program, startup path" ($v -like '*new folder\FlyingSword.exe" --startup') $v
Remove-ItemProperty $run FlyingSwordTrail
Check "runs" (-not $p.HasExited) "arrow $(& $wt measure) $((Get-ItemProperty $reg).Arrow)"
$p2 = Start-Process "$d\FlyingSword.exe" -PassThru; Start-Sleep 4; $p2.Refresh()
Check "second start shows a message" ($p2.MainWindowHandle -ne 0) "title $($p2.MainWindowTitle)"
Stop-Process $p2, $p -Force
"== display scale changed without signing out"
& $wt scale 1; Start-Sleep 3
& $wt "$out\scaled" trail; $script:bad += $LASTEXITCODE
"TOTAL FAILED $script:bad"
exit $script:bad
