$ErrorActionPreference = "Stop"
$proj = $PSScriptRoot
$backupPath = Join-Path $proj "original_cursors_backup.json"
$regPath = "HKCU:\Control Panel\Cursors"

if (-not (Test-Path $backupPath)) {
    throw "Backup file not found: $backupPath"
}

$backup = Get-Content -Path $backupPath -Raw -Encoding UTF8 | ConvertFrom-Json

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
    public static bool Refresh() {
        return SystemParametersInfo(0x0057, 0, IntPtr.Zero, 0x02);
    }
}
"@

$ok = [CursorRestorer]::Refresh()
Write-Host "Restored original Windows cursors! SPI_SETCURSORS returned: $ok"
