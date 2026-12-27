<#
.SYNOPSIS
    Installs, updates, or uninstalls Battery Life on Windows (no administrator rights required).

.DESCRIPTION
    Downloads the latest Battery Life release bundle (EXE, Sound files, and resources) from
    GitHub Releases—or installs directly from the current folder when -Local is specified—and
    configures Start Menu shortcut and optional startup entry.

.EXAMPLE
    irm https://github.com/tharun-kumar-r/Battery-Life/releases/latest/download/install.ps1 | iex

.EXAMPLE
    .\install.ps1 -Version v2.0.1 -NoAutoStart

.EXAMPLE
    .\install.ps1 -Uninstall
#>
[CmdletBinding()]
param(
    [string]$Repo = "tharun-kumar-r/Battery-Life",
    [string]$Version = "latest",
    [string]$InstallDir = (Join-Path $env:LOCALAPPDATA "Programs\Battery Life"),
    [switch]$Local,
    [switch]$NoAutoStart,
    [switch]$NoLaunch,
    [switch]$Uninstall
)

$ErrorActionPreference = "Stop"
$AppName = "Battery Life"
$ExeName = "Battery Life.exe"
$RunKeyPath = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
$StartMenuShortcut = Join-Path ([Environment]::GetFolderPath("Programs")) "$AppName.lnk"

function Stop-RunningApp {
    Get-Process -Name "Battery Life" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 300
}

function Assert-RequiredFiles([string]$RootPath) {
    $required = @(
        "Battery Life.exe",
        "Sound\charged.wav",
        "Sound\uncharged.wav"
    )

    foreach ($rel in $required) {
        $fullPath = Join-Path $RootPath $rel
        if (-not (Test-Path $fullPath) -or (Get-Item $fullPath).Length -eq 0) {
            throw "Required file missing or empty: $rel"
        }
    }
}

if ($Uninstall) {
    Write-Host "Uninstalling $AppName..." -ForegroundColor Cyan
    Stop-RunningApp

    if (Test-Path $RunKeyPath) {
        Remove-ItemProperty -Path $RunKeyPath -Name $AppName -ErrorAction SilentlyContinue
    }
    if (Test-Path $StartMenuShortcut) {
        Remove-Item -Path $StartMenuShortcut -Force -ErrorAction SilentlyContinue
    }
    if (Test-Path $InstallDir) {
        Remove-Item -Path $InstallDir -Recurse -Force -ErrorAction SilentlyContinue
    }

    Write-Host "$AppName has been uninstalled." -ForegroundColor Green
    return
}

$tempDir = $null
try {
    $sourceDir = $null

    if ($Local -or (Test-Path (Join-Path $PSScriptRoot $ExeName))) {
        $sourceDir = $PSScriptRoot
        Write-Host "Installing from local package: $sourceDir" -ForegroundColor Cyan
    }
    else {
        $apiUrl = if ($Version -eq "latest") {
            "https://api.github.com/repos/$Repo/releases/latest"
        }
        else {
            "https://api.github.com/repos/$Repo/releases/tags/$Version"
        }

        Write-Host "Fetching release metadata from $apiUrl ..." -ForegroundColor Cyan
        $headers = @{ "User-Agent" = "Battery-Life-Installer" }
        $release = Invoke-RestMethod -Uri $apiUrl -Headers $headers

        $zipAsset = $release.assets | Where-Object { $_.name -like "Battery-Life-*-win-x64.zip" } | Select-Object -First 1
        if (-not $zipAsset) {
            throw "Could not find a Windows portable ZIP asset in release '$($release.tag_name)'."
        }

        $tempDir = Join-Path ([IO.Path]::GetTempPath()) ("battery-life-install-" + [Guid]::NewGuid().ToString("N"))
        $zipPath = Join-Path $tempDir $zipAsset.name
        $extractDir = Join-Path $tempDir "extracted"
        New-Item -ItemType Directory -Force -Path $tempDir | Out-Null

        Write-Host "Downloading $($zipAsset.name) ($($release.tag_name)) ..." -ForegroundColor Cyan
        Invoke-WebRequest -Uri $zipAsset.browser_download_url -OutFile $zipPath -Headers $headers -UseBasicParsing

        Write-Host "Extracting package..." -ForegroundColor Cyan
        Expand-Archive -Path $zipPath -DestinationPath $extractDir -Force
        $sourceDir = $extractDir
    }

    Assert-RequiredFiles $sourceDir

    Write-Host "Stopping any running instance of $AppName..." -ForegroundColor Cyan
    Stop-RunningApp

    Write-Host "Installing files to $InstallDir ..." -ForegroundColor Cyan
    New-Item -ItemType Directory -Force -Path $InstallDir | Out-Null
    Copy-Item -Path (Join-Path $sourceDir "*") -Destination $InstallDir -Recurse -Force

    Assert-RequiredFiles $InstallDir

    $installedExe = Join-Path $InstallDir $ExeName

    # Create Start Menu shortcut
    $shell = New-Object -ComObject WScript.Shell
    $shortcut = $shell.CreateShortcut($StartMenuShortcut)
    $shortcut.TargetPath = $installedExe
    $shortcut.WorkingDirectory = $InstallDir
    $shortcut.IconLocation = "$installedExe,0"
    $shortcut.Description = "Lightweight battery charging notifier by teraglob (https://teraglob.com/)"
    $shortcut.Save()

    # Register optional autostart at login (with --startup to defer disk I/O and keep login impact low)
    if (-not $NoAutoStart) {
        if (-not (Test-Path $RunKeyPath)) {
            New-Item -Path $RunKeyPath -Force | Out-Null
        }
        Set-ItemProperty -Path $RunKeyPath -Name $AppName -Value "`"$installedExe`" --startup"
    }

    Write-Host "$AppName by teraglob (https://teraglob.com/) installed successfully to $InstallDir" -ForegroundColor Green

    if (-not $NoLaunch) {
        Write-Host "Starting $AppName..." -ForegroundColor Cyan
        Start-Process -FilePath $installedExe -ArgumentList "--startup" -WorkingDirectory $InstallDir
    }
}
finally {
    if ($tempDir -and (Test-Path $tempDir)) {
        Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}
