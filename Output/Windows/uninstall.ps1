<#
.SYNOPSIS
    Remove o template global `dotnet new formiga` do Windows.
#>
$ErrorActionPreference = "Stop"
$InstallRoot = Join-Path $env:LOCALAPPDATA "FormigaPresentationView\template"

if (Get-Command dotnet -ErrorAction SilentlyContinue) {
    try { dotnet new uninstall $InstallRoot } catch {}
}

if (Test-Path $InstallRoot) {
    Remove-Item -Recurse -Force $InstallRoot
}

Write-Host "Template FormigaPresentationView removido." -ForegroundColor Green