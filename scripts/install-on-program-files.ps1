#Requires -RunAsAdministrator
<#
.SYNOPSIS
    Copies Bookmarker to C:\Program Files\Bookmarker and starts it at every logon of the current user,
    through a Task Scheduler task. Safe to run again to update: the running instance is stopped,
    the files are copied over, the task is registered again and started.
    Run this from the folder where you extracted the release zip.

    Bookmarker is a tray app, so it needs the user's desktop and cannot be a Windows Service (a
    service runs in session 0, where no tray icon can be shown). A Bookmarker service left from an
    earlier version is stopped and removed.
.PARAMETER SourceDir
    The folder to copy from. Defaults to the folder this script is in.
.PARAMETER Uninstall
    Stops Bookmarker and removes the logon task and any old service. The files and the bookmark
    config in C:\Program Files\Bookmarker are left alone.
#>
param(
    [string] $SourceDir = $PSScriptRoot,
    [switch] $Uninstall
)

$Name        = "Bookmarker"
$InstallDir  = "C:\Program Files\Bookmarker"
$ExePath     = Join-Path $InstallDir "Bookmarker.exe"
$User        = "$env:USERDOMAIN\$env:USERNAME"

# Read port from appsettings.json in the source folder
$AppSettings = Join-Path $SourceDir "appsettings.json"
$Port        = 5069
if (Test-Path $AppSettings) {
    $urls = (Get-Content $AppSettings | ConvertFrom-Json).Urls
    if ($urls -match ':(\d+)') { $Port = $Matches[1] }
}

function Stop-Bookmarker {
    Stop-ScheduledTask -TaskName $Name -ErrorAction SilentlyContinue
    # Not by name alone: only the copy installed here.
    Get-Process -Name $Name -ErrorAction SilentlyContinue |
        Where-Object { $_.Path -eq $ExePath } |
        ForEach-Object { $_.Kill(); $_.WaitForExit(10000) | Out-Null }
}

function Remove-OldService {
    $service = Get-Service -Name $Name -ErrorAction SilentlyContinue
    if (-not $service) { return $false }

    if ($service.Status -ne "Stopped") {
        Stop-Service -Name $Name -Force
        $service.WaitForStatus("Stopped", [TimeSpan]::FromSeconds(15))
    }
    sc.exe delete $Name | Out-Null
    return $true
}

Write-Host ""
Write-Host "=== Bookmarker Installer ===" -ForegroundColor Cyan
Write-Host ""

if ($Uninstall) {
    Stop-Bookmarker
    $removedService = Remove-OldService
    $task = Get-ScheduledTask -TaskName $Name -ErrorAction SilentlyContinue
    if ($task) { Unregister-ScheduledTask -TaskName $Name -Confirm:$false }

    Write-Host "Stopped Bookmarker. Logon task removed: $([bool] $task). Old service removed: $removedService."
    Write-Host "The files in '$InstallDir' were left in place."
    Write-Host ""
    return
}

# ── Step 1: Stop the running instance, remove the old service ───────────────
Write-Host "[1/4] Stopping Bookmarker..." -ForegroundColor Yellow
Stop-Bookmarker
if (Remove-OldService) {
    Write-Host "      Removed the old Windows Service '$Name' (Bookmarker now runs in your session, with a tray icon)." -ForegroundColor Green
} else {
    Write-Host "      No old service found." -ForegroundColor Gray
}

# ── Step 2: Copy files to Program Files ─────────────────────────────────────
Write-Host ""
Write-Host "[2/4] Copying files to '$InstallDir'..."

if (-not (Test-Path $InstallDir)) {
    New-Item -ItemType Directory -Path $InstallDir -Force | Out-Null
    # Bookmarker runs as you, not as an administrator or SYSTEM, and creates its default bookmark
    # files here on first run.
    icacls $InstallDir /grant "${User}:(OI)(CI)M" | Out-Null
    Write-Host "      Created directory: $InstallDir (you can write to it)" -ForegroundColor Green
} else {
    Write-Host "      Directory already exists: $InstallDir"
}

foreach ($file in Get-ChildItem -Path $SourceDir -File) {
    Copy-Item -Path $file.FullName -Destination $InstallDir -Force
    Write-Host "      Copied: $($file.Name)"
}

if (-not (Test-Path $ExePath)) {
    Write-Error "Bookmarker.exe not found at: $ExePath"
    exit 1
}
Write-Host "      All files copied." -ForegroundColor Green

# ── Step 3: Register the logon task ──────────────────────────────────────────
# The task starts the exe directly: no wrapper, no console. It runs in the user's interactive
# session, which is what a tray icon needs, and only while that user is logged on.
Write-Host ""
Write-Host "[3/4] Registering the logon task '$Name' for $User..."

Register-ScheduledTask -TaskName $Name -Force `
    -Description "Bookmarker - self-hosted start page, with a tray icon." `
    -Action (New-ScheduledTaskAction -Execute $ExePath -WorkingDirectory $InstallDir) `
    -Trigger (New-ScheduledTaskTrigger -AtLogOn -User $User) `
    -Principal (New-ScheduledTaskPrincipal -UserId $User -LogonType Interactive -RunLevel Limited) `
    -Settings (New-ScheduledTaskSettingsSet -RestartCount 3 -RestartInterval (New-TimeSpan -Minutes 1) `
        -ExecutionTimeLimit ([TimeSpan]::Zero) -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries `
        -StartWhenAvailable -MultipleInstances IgnoreNew) | Out-Null

Write-Host "      Task registered. It starts at every logon of $User." -ForegroundColor Green

# ── Step 4: Start it now ─────────────────────────────────────────────────────
Write-Host ""
Write-Host "[4/4] Starting Bookmarker..."
Start-ScheduledTask -TaskName $Name

$healthy = $false
foreach ($attempt in 1..10) {
    Start-Sleep -Seconds 1
    try {
        $healthy = (Invoke-WebRequest "http://localhost:$Port/" -UseBasicParsing -TimeoutSec 2).StatusCode -eq 200
    } catch {
        $healthy = $false
    }
    if ($healthy) { break }
}

if ($healthy) {
    Write-Host "      Bookmarker is running." -ForegroundColor Green
} else {
    Write-Warning "Bookmarker did not answer on port $Port."
    Write-Host "      Check $env:LOCALAPPDATA\Bookmarker\errors.log for the reason."
    exit 1
}

# ── Summary ──────────────────────────────────────────────────────────────────
Write-Host ""
Write-Host "=== Done ===" -ForegroundColor Cyan
Write-Host ""
Write-Host "  Installed to : $InstallDir"
Write-Host "  Logon task   : $Name (starts at logon of $User)"
Write-Host "  URL          : http://localhost:$Port"
Write-Host ""
Write-Host "Use the tray icon (it may be under the ^ arrow) to open the page or to exit."
Write-Host "To uninstall, run: install-on-program-files.ps1 -Uninstall"
Write-Host ""
