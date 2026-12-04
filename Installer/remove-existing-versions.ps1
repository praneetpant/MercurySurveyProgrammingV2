$ErrorActionPreference = 'SilentlyContinue'

function Remove-MercuryInstall {
    param(
        [Parameter(Mandatory = $true)][string]$DisplayName,
        [Parameter(Mandatory = $true)][string]$InstallFolderName,
        [Parameter(Mandatory = $true)][string]$ExeName
    )

    $installDir = Join-Path $env:LOCALAPPDATA (Join-Path 'Programs' $InstallFolderName)
    $exePath = Join-Path $installDir $ExeName
    $uninstall = Join-Path $installDir 'uninstall.cmd'
    $startMenu = Join-Path $env:APPDATA (Join-Path 'Microsoft\Windows\Start Menu\Programs' $InstallFolderName)
    $desktop = Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) ($DisplayName + '.lnk')
    $registry = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\' + $DisplayName

    $processName = [System.IO.Path]::GetFileNameWithoutExtension($ExeName)
    Get-Process -Name $processName -ErrorAction SilentlyContinue |
        Where-Object { -not $_.Path -or [string]::Equals($_.Path, $exePath, [System.StringComparison]::OrdinalIgnoreCase) } |
        Stop-Process -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 800

    if (Test-Path -LiteralPath $uninstall) {
        try {
            Start-Process -FilePath 'cmd.exe' -ArgumentList @('/c', $uninstall, '/quiet') -Wait -WindowStyle Hidden | Out-Null
        } catch {
        }
    }

    Remove-Item -LiteralPath $registry -Recurse -Force -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath $desktop -Force -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath $startMenu -Recurse -Force -ErrorAction SilentlyContinue

    Get-ChildItem -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall' -ErrorAction SilentlyContinue |
        ForEach-Object {
            $item = Get-ItemProperty -Path $_.PSPath -ErrorAction SilentlyContinue
            if ($item.DisplayName -eq $DisplayName) {
                Remove-Item -LiteralPath $_.PSPath -Recurse -Force -ErrorAction SilentlyContinue
            }
        }

    if (Test-Path -LiteralPath $installDir) {
        Push-Location $env:TEMP
        try {
            Remove-Item -LiteralPath $installDir -Recurse -Force -ErrorAction SilentlyContinue
        } finally {
            Pop-Location
        }
    }
}

Remove-MercuryInstall -DisplayName 'Mercury Survey Programming' -InstallFolderName 'Mercury Survey Programming' -ExeName 'Mercury Survey Programming.exe'
Remove-MercuryInstall -DisplayName 'Mercury Survey Programming V2' -InstallFolderName 'Mercury Survey Programming V2' -ExeName 'Mercury Survey Programming V2.exe'
