param(
    [ValidateSet("qingming", "chixiao", "zidian", "shuanghua", "xuanyuan")]
    [string]$SwordStyle = "qingming",
    [int]$CursorSize = 128
)

$ErrorActionPreference = "Stop"
$proj = $PSScriptRoot
$cdir = Join-Path (Join-Path $proj "cursors") $SwordStyle
$regPath = "HKCU:\Control Panel\Cursors"

# Auto-backup user's original Windows cursors before first apply!
$backupPath = Join-Path $proj "original_cursors_backup.json"
if (-not (Test-Path $backupPath)) {
    $props = Get-ItemProperty $regPath
    $dict = [ordered]@{}
    foreach ($p in $props.PSObject.Properties) {
        if ($p.Name -notmatch '^PS') { $dict[$p.Name] = $p.Value }
    }
    $dict | ConvertTo-Json -Depth 4 | Set-Content -Path $backupPath -Encoding UTF8
}

$styleNames = @{
    "qingming"  = "青冥绝影剑"
    "chixiao"   = "焚天赤霄剑"
    "zidian"    = "紫电雷鸣剑"
    "shuanghua" = "霜华寒冰剑"
    "xuanyuan"  = "轩辕金龙剑"
}

$map = @{
    "Arrow"       = Join-Path $cdir "normal.ani"
    "Hand"        = Join-Path $cdir "link.ani"
    "Wait"        = Join-Path $cdir "busy.ani"
    "AppStarting" = Join-Path $cdir "working.ani"
    "Help"        = Join-Path $cdir "help.ani"
    "IBeam"       = Join-Path $cdir "ibeam.cur"
    "Crosshair"   = Join-Path $cdir "cross.cur"
    "SizeNS"      = Join-Path $cdir "ns.cur"
    "SizeWE"      = Join-Path $cdir "we.cur"
    "SizeNWSE"    = Join-Path $cdir "nwse.cur"
    "SizeNESW"    = Join-Path $cdir "nesw.cur"
    "SizeAll"     = Join-Path $cdir "move.cur"
    "UpArrow"     = Join-Path $cdir "up.cur"
    "No"          = Join-Path $cdir "no.cur"
    "NWPen"       = Join-Path $cdir "normal.ani"
    "Person"      = Join-Path $cdir "link.ani"
    "Pin"         = Join-Path $cdir "link.ani"
}

foreach ($kv in $map.GetEnumerator()) {
    if (-not (Test-Path $kv.Value)) {
        throw "Missing cursor file: $($kv.Value)"
    }
    Set-ItemProperty -Path $regPath -Name $kv.Key -Value $kv.Value
}

Set-ItemProperty -Path $regPath -Name "(default)" -Value ($styleNames[$SwordStyle] + " (Flying Sword)")
Set-ItemProperty -Path $regPath -Name "Scheme Source" -Value 1 -Type DWord
if ($CursorSize -ge 32 -and $CursorSize -le 192) {
    Set-ItemProperty -Path $regPath -Name "CursorBaseSize" -Value $CursorSize -Type DWord
}

Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class CursorRefresher {
    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);
    // 0x0057 reloads the pointer files only. The size needs 0x2029 with the size in pixels.
    public static bool Refresh(int size) {
        return SystemParametersInfo(0x0057, 0, IntPtr.Zero, 0x02)
             & SystemParametersInfo(0x2029, 0, new IntPtr(size), 0x01);
    }
}
"@

$size = (Get-ItemProperty -Path $regPath).CursorBaseSize
if (-not $size) { $size = 32 }
# The size slider in Windows Settings: 1 = 32 px, 16 px per step. A stale value can override the size.
$accPath = "HKCU:\Software\Microsoft\Accessibility"
if (-not (Test-Path $accPath)) { New-Item -Path $accPath -Force | Out-Null }
$level = [Math]::Max(1, [Math]::Min(15, [Math]::Floor(($size - 16) / 16)))
Set-ItemProperty -Path $accPath -Name "CursorSize" -Value ([int]$level) -Type DWord

$ok = [CursorRefresher]::Refresh($size)
Write-Host "Applied [$SwordStyle / $($styleNames[$SwordStyle])] cursors (CursorBaseSize=$CursorSize)! System calls returned: $ok"
