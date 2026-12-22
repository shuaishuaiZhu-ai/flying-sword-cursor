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
    public static bool Refresh() {
        return SystemParametersInfo(0x0057, 0, IntPtr.Zero, 0x02);
    }
}
"@

$ok = [CursorRefresher]::Refresh()
Write-Host "Applied [$SwordStyle / $($styleNames[$SwordStyle])] cursors (CursorBaseSize=$CursorSize)! SPI_SETCURSORS=$ok"
