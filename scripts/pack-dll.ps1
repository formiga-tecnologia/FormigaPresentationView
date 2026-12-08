#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Empacota o projeto FormigaPresentationView como DLL pronta para importação em novos projetos.

.DESCRIPTION
    Gera três saídas organizadas em ./dist:
      1. dist/standalone/FormigaPresentationView.dll (+ .xml)
         DLL única autocontida (com SDL3-CS, SkiaSharp e nativos multiplataforma embutidos).
         Basta adicionar <Reference Include="...\FormigaPresentationView.dll" /> no novo projeto.
      2. dist/nuget/FormigaPresentationView.<version>.nupkg
         Pacote NuGet padrão com dependências transitivas para uso via `dotnet add package`.
      3. dist/lib/
         DLL modular + SDL3-CS.dll + SkiaSharp.dll + runtimes/ + FormigaPresentationView.targets.

.PARAMETER Configuration
    Configuração de compilação (padrão: Release).

.PARAMETER Rids
    Lista de RIDs nativos embutidos na DLL standalone (separados por '+').
    Padrão: win-x64+win-x86+win-arm64+linux-x64+linux-arm64+osx-x64+osx-arm64+osx
#>
param(
    [string]$Configuration = "Release",
    [string]$Rids = "win-x64+win-x86+win-arm64+linux-x64+linux-arm64+osx-x64+osx-arm64+osx"
)

$ErrorActionPreference = "Stop"
$RepoRoot = Split-Path -Parent $PSScriptRoot
$Csproj = Join-Path $RepoRoot "FormigaPresentationView.csproj"
$DistRoot = Join-Path $RepoRoot "dist"
$StandaloneDir = Join-Path $DistRoot "standalone"
$NugetDir = Join-Path $DistRoot "nuget"
$LibDir = Join-Path $DistRoot "lib"

Write-Host "==> Limpando pasta dist..." -ForegroundColor Cyan
if (Test-Path $DistRoot) { Remove-Item -Recurse -Force $DistRoot }
New-Item -ItemType Directory -Force -Path $StandaloneDir, $NugetDir, $LibDir | Out-Null

Write-Host "==> [1/3] Gerando DLL modular + runtimes em dist/lib..." -ForegroundColor Cyan
dotnet build $Csproj -c $Configuration -o $LibDir -p:FormigaBundleDependencies=false
if ($LASTEXITCODE -ne 0) { throw "Falha ao compilar biblioteca modular." }

# Gera arquivo .targets para quem preferir importar dist/lib via MSBuild
$TargetsContent = @'
<Project>
  <ItemGroup>
    <Reference Include="FormigaPresentationView">
      <HintPath>$(MSBuildThisFileDirectory)FormigaPresentationView.dll</HintPath>
    </Reference>
    <Reference Include="SDL3-CS">
      <HintPath>$(MSBuildThisFileDirectory)SDL3-CS.dll</HintPath>
    </Reference>
    <Reference Include="SkiaSharp">
      <HintPath>$(MSBuildThisFileDirectory)SkiaSharp.dll</HintPath>
    </Reference>
    <None Include="$(MSBuildThisFileDirectory)runtimes\**\*">
      <Link>runtimes\%(RecursiveDir)%(Filename)%(Extension)</Link>
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
      <Visible>false</Visible>
    </None>
  </ItemGroup>
</Project>
'@
Set-Content -Path (Join-Path $LibDir "FormigaPresentationView.targets") -Value $TargetsContent -Encoding UTF8

Write-Host "==> [2/3] Gerando pacote NuGet (.nupkg) em dist/nuget..." -ForegroundColor Cyan
dotnet pack $Csproj -c $Configuration -o $NugetDir -p:FormigaBundleDependencies=false
if ($LASTEXITCODE -ne 0) { throw "Falha ao gerar pacote NuGet." }

Write-Host "==> [3/3] Gerando DLL standalone (arquivo unico) em dist/standalone..." -ForegroundColor Cyan
$TempStandaloneOut = Join-Path $RepoRoot "obj\formiga-standalone-out"
if (Test-Path $TempStandaloneOut) { Remove-Item -Recurse -Force $TempStandaloneOut }

dotnet build $Csproj -c $Configuration -o $TempStandaloneOut -p:FormigaBundleDependencies=true "-p:FormigaBundleRids=$Rids" --no-incremental
if ($LASTEXITCODE -ne 0) { throw "Falha ao gerar DLL standalone." }

Copy-Item (Join-Path $TempStandaloneOut "FormigaPresentationView.dll") $StandaloneDir -Force
if (Test-Path (Join-Path $TempStandaloneOut "FormigaPresentationView.xml")) {
    Copy-Item (Join-Path $TempStandaloneOut "FormigaPresentationView.xml") $StandaloneDir -Force
}
if (Test-Path (Join-Path $TempStandaloneOut "FormigaPresentationView.pdb")) {
    Copy-Item (Join-Path $TempStandaloneOut "FormigaPresentationView.pdb") $StandaloneDir -Force
}
Remove-Item -Recurse -Force $TempStandaloneOut -ErrorAction SilentlyContinue

$StandaloneDll = Get-Item (Join-Path $StandaloneDir "FormigaPresentationView.dll")
$SizeMB = [math]::Round($StandaloneDll.Length / 1MB, 2)

Write-Host ""
Write-Host "Empacotamento concluido com sucesso!" -ForegroundColor Green
Write-Host "  - DLL Standalone (arquivo unico): $($StandaloneDll.FullName) ($SizeMB MB)"
Write-Host "  - Pacote NuGet:                   $NugetDir"
Write-Host "  - DLL Modular + .targets:         $LibDir"
