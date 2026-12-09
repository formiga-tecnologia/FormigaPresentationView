<#
.SYNOPSIS
    Remove o template global `dotnet new formiga` do Windows.
#>
$ErrorActionPreference = "Stop"
$BaseInstallDir = Join-Path $env:LOCALAPPDATA "FormigaPresentationView"
$InstallRoot = Join-Path $BaseInstallDir "template"

Write-Host "==> Removendo template global 'dotnet new formiga'..." -ForegroundColor Cyan

if (Get-Command dotnet -ErrorAction SilentlyContinue) {
    try { dotnet new uninstall $InstallRoot 2>$null | Out-Null } catch {}
}

if (Test-Path $InstallRoot) {
    Write-Host "==> Removendo arquivos instalados em $InstallRoot..." -ForegroundColor Cyan
    Remove-Item -Recurse -Force $InstallRoot
}

if ((Test-Path $BaseInstallDir) -and -not (Get-ChildItem -Path $BaseInstallDir -Force)) {
    Remove-Item -Force $BaseInstallDir
}

Write-Host ""
Write-Host "Desinstalacao do FormigaPresentationView concluida com sucesso!" -ForegroundColor Green