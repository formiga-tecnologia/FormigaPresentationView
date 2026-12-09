<#
.SYNOPSIS
    Instala o template global `dotnet new formiga` no Windows (independente de IDE).
#>
$ErrorActionPreference = "Stop"
$KitRoot = $PSScriptRoot
$LibsDir = Join-Path $KitRoot "libs"
$TemplateSrc = Join-Path $KitRoot "template"

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Host "[ERRO] .NET 9 SDK nao encontrado no PATH." -ForegroundColor Red
    Write-Host "Instale em: https://dotnet.microsoft.com/download/dotnet/9.0" -ForegroundColor Yellow
    Write-Host "Ou via winget: winget install Microsoft.DotNet.SDK.9" -ForegroundColor Yellow
    exit 1
}

$InstallRoot = Join-Path $env:LOCALAPPDATA "FormigaPresentationView\template"
$IsUpgrade = Test-Path $InstallRoot
if ($IsUpgrade) {
    Write-Host "==> Instalacao anterior detectada em $InstallRoot. Atualizando para a nova versao..." -ForegroundColor Yellow
    try { dotnet new uninstall $InstallRoot 2>$null | Out-Null } catch {}
    Remove-Item -Recurse -Force $InstallRoot
}

Write-Host "==> Copiando biblioteca e template para $InstallRoot..." -ForegroundColor Cyan
New-Item -ItemType Directory -Force -Path (Join-Path $InstallRoot "libs") | Out-Null
Copy-Item -Recurse -Force (Join-Path $TemplateSrc "*") $InstallRoot
Copy-Item -Force (Join-Path $LibsDir "FormigaPresentationView.dll") (Join-Path $InstallRoot "libs")
if (Test-Path (Join-Path $LibsDir "FormigaPresentationView.xml")) {
    Copy-Item -Force (Join-Path $LibsDir "FormigaPresentationView.xml") (Join-Path $InstallRoot "libs")
}
if (Test-Path (Join-Path $LibsDir "FormigaPresentationView.pdb")) {
    Copy-Item -Force (Join-Path $LibsDir "FormigaPresentationView.pdb") (Join-Path $InstallRoot "libs")
}

Write-Host "==> Registrando template 'dotnet new formiga'..." -ForegroundColor Cyan
dotnet new install $InstallRoot --force
if ($LASTEXITCODE -ne 0) {
    throw "Falha ao instalar o template dotnet."
}

Write-Host ""
if ($IsUpgrade) {
    Write-Host "Atualizacao para a nova versao concluida com sucesso!" -ForegroundColor Green
} else {
    Write-Host "Instalacao concluida com sucesso!" -ForegroundColor Green
}
Write-Host "Agora voce pode criar projetos do zero em qualquer pasta (sem precisar de IDE):" -ForegroundColor White
Write-Host "  dotnet new formiga -n MeuApp" -ForegroundColor Yellow
Write-Host "  cd MeuApp" -ForegroundColor Yellow
Write-Host "  dotnet run" -ForegroundColor Yellow