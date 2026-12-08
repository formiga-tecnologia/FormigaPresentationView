<#
.SYNOPSIS
    Cria um novo projeto FormigaPresentationView do zero em qualquer pasta (sem precisar de IDE).
.EXAMPLE
    .\new-project.ps1 MeuApp
    .\new-project.ps1 MeuApp C:\Projetos
#>
param(
    [Parameter(Position = 0)]
    [string]$ProjectName,

    [Parameter(Position = 1)]
    [string]$DestinationRoot = (Get-Location).Path
)

$ErrorActionPreference = "Stop"
$KitRoot = $PSScriptRoot
$LibsDir = Join-Path $KitRoot "libs"
$TemplateSrc = Join-Path $KitRoot "template"

if ([string]::IsNullOrWhiteSpace($ProjectName)) {
    $ProjectName = Read-Host "Digite o nome do novo projeto (ex: MeuAppFormiga)"
}
$ProjectName = $ProjectName.Trim()
if ([string]::IsNullOrWhiteSpace($ProjectName)) {
    throw "Nome do projeto invalido."
}
if ($ProjectName -notmatch '^[A-Za-z_][A-Za-z0-9_]*$') {
    throw "Use apenas letras, numeros e '_' comecando por letra (ex: MeuAppFormiga)."
}

$TargetDir = Join-Path $DestinationRoot $ProjectName
if (Test-Path $TargetDir) {
    throw "A pasta de destino ja existe: $TargetDir"
}

Write-Host "==> Criando projeto '$ProjectName' em $TargetDir..." -ForegroundColor Cyan
New-Item -ItemType Directory -Force -Path (Join-Path $TargetDir "app\Page"), (Join-Path $TargetDir "libs") | Out-Null

$Utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$filesToTransform = @(
    @{ Src = "FormigaProject.csproj"; Dst = "$ProjectName.csproj" },
    @{ Src = "Program.cs";            Dst = "Program.cs" },
    @{ Src = "App.cs";                Dst = "App.cs" },
    @{ Src = "app\Page\MainPage.cs";  Dst = "app\Page\MainPage.cs" }
)

foreach ($item in $filesToTransform) {
    $content = [System.IO.File]::ReadAllText((Join-Path $TemplateSrc $item.Src))
    $content = $content.Replace("FormigaProject", $ProjectName)
    [System.IO.File]::WriteAllText((Join-Path $TargetDir $item.Dst), $content, $Utf8NoBom)
}

Copy-Item -Force (Join-Path $LibsDir "FormigaPresentationView.dll") (Join-Path $TargetDir "libs")
if (Test-Path (Join-Path $LibsDir "FormigaPresentationView.xml")) {
    Copy-Item -Force (Join-Path $LibsDir "FormigaPresentationView.xml") (Join-Path $TargetDir "libs")
}

Write-Host ""
Write-Host "Projeto '$ProjectName' criado com sucesso!" -ForegroundColor Green
Write-Host "Para executar agora (independente de IDE):" -ForegroundColor White
Write-Host "  cd `"$TargetDir`"" -ForegroundColor Yellow
Write-Host "  dotnet run" -ForegroundColor Yellow