$ErrorActionPreference = "Stop"
$proj = $PSScriptRoot
$backupPath = Join-Path $proj "original_cursors_backup.json"
$regPath = "HKCU:\Control Panel\Cursors"

if (-not (Test-Path $backupPath)) {
    throw "Backup file not found: $backupPath"
}

$backup = Get-Content -Path $backupPath -Raw -Encoding UTF8 | ConvertFrom-Json

# Without a backed-up size, remove ours, so that Windows uses its default.
Remove-ItemProperty -Path $regPath -Name "CursorBaseSize" -ErrorAction SilentlyContinue

foreach ($prop in $backup.PSObject.Properties) {
    $name = $prop.Name
    $val = $prop.Value
    if ($val -is [int] -or $val -is [long]) {
        Set-ItemProperty -Path $regPath -Name $name -Value ([int]$val) -Type DWord
    } else {
        Set-ItemProperty -Path $regPath -Name $name -Value ([string]$val)
    }
}

Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class CursorRestorer {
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

$ok = [CursorRestorer]::Refresh($size)
Write-Host "Restored original Windows cursors! System calls returned: $ok"
