<#
.SYNOPSIS
    Builds Bookmarker in Release mode and installs or updates it on this machine, through
    install-on-program-files.ps1.
    Automatically re-launches as administrator if not already elevated.
    The build is framework-dependent: this machine needs the .NET 10 Desktop Runtime and the
    ASP.NET Core 10 Runtime, which the .NET SDK includes.
#>

# Self-elevate if not running as administrator
if (-not ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Start-Process pwsh -ArgumentList @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $PSCommandPath) -Verb RunAs
    exit
}

$RepoRoot    = Split-Path $PSScriptRoot -Parent
$ProjectPath = Join-Path $RepoRoot "src\Bookmarker\Bookmarker.csproj"
$PublishDir  = Join-Path $RepoRoot "release\dev-publish"

Write-Host ""
Write-Host "=== Bookmarker Dev Install ===" -ForegroundColor Cyan
Write-Host ""

Write-Host "Building in Release mode..."

dotnet publish $ProjectPath -c Release -r win-x64 --self-contained false `
    -p:PublishSingleFile=true `
    -o $PublishDir | Out-Null

if ($LASTEXITCODE -ne 0) {
    Write-Error "Build failed. Aborting."
    exit 1
}

Write-Host "Build succeeded." -ForegroundColor Green

# The appsettings.json of the build is where the installer reads the port from.
& (Join-Path $PSScriptRoot "install-on-program-files.ps1") -SourceDir $PublishDir
$installExit = $LASTEXITCODE

# Cleanup
Remove-Item -Recurse -Force $PublishDir

exit $installExit
