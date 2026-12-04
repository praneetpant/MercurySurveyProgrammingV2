$ErrorActionPreference = 'SilentlyContinue'

$oldInstallDir = Join-Path $env:LOCALAPPDATA 'Programs\Mercury Survey Programming'
$oldExe = Join-Path $oldInstallDir 'Mercury Survey Programming.exe'
$oldUninstall = Join-Path $oldInstallDir 'uninstall.cmd'
$oldStartMenu = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\Mercury Survey Programming'
$oldDesktop = Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'Mercury Survey Programming.lnk'
$oldRegistry = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Mercury Survey Programming'

Get-Process -Name 'Mercury Survey Programming' -ErrorAction SilentlyContinue |
    Where-Object { -not $_.Path -or [string]::Equals($_.Path, $oldExe, [System.StringComparison]::OrdinalIgnoreCase) } |
    Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 800

if (Test-Path -LiteralPath $oldUninstall) {
    try {
        $process = Start-Process -FilePath 'cmd.exe' -ArgumentList @('/c', $oldUninstall, '/quiet') -Wait -PassThru -WindowStyle Hidden
    } catch {
    }
}

Remove-Item -LiteralPath $oldRegistry -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath $oldDesktop -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath $oldStartMenu -Recurse -Force -ErrorAction SilentlyContinue

Get-ChildItem -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall' -ErrorAction SilentlyContinue |
    ForEach-Object {
        $item = Get-ItemProperty -Path $_.PSPath -ErrorAction SilentlyContinue
        if ($item.DisplayName -eq 'Mercury Survey Programming') {
            Remove-Item -LiteralPath $_.PSPath -Recurse -Force -ErrorAction SilentlyContinue
        }
    }

if (Test-Path -LiteralPath $oldInstallDir) {
    Push-Location $env:TEMP
    try {
        Remove-Item -LiteralPath $oldInstallDir -Recurse -Force -ErrorAction SilentlyContinue
    } finally {
        Pop-Location
    }
}
