#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Gera os tres pacotes oficiais de distribuicao do FormigaPresentationView (Windows, macOS e Linux)
    dentro da pasta Output/, prontos para download no Formiga Website.

.DESCRIPTION
    Para cada plataforma (Windows, macOS, Linux), este script:
      1. Compila FormigaPresentationView.dll em modo Standalone otimizado para os RIDs nativos daquela plataforma.
      2. Valida que todos os binarios gerenciados e nativos esperados estao embutidos na DLL.
      3. Monta um projeto inicial completo e independente de IDE (CLI, VS Code, Visual Studio, Rider, Neovim, etc.).
      4. Inclui o template oficial `dotnet new formiga` + scripts nativos (install, uninstall, new-project, run).
      5. Compacta cada plataforma em Output/FormigaPresentationView-<Plataforma>.zip preservando permissoes +x em .sh.
      6. Gera Output/SHA256SUMS.txt com os hashes dos arquivos compactados.
#>
param(
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$RepoRoot = Split-Path -Parent $PSScriptRoot
$Csproj = Join-Path $RepoRoot "FormigaPresentationView.csproj"
$LicenseFile = Join-Path $RepoRoot "LICENSE.txt"
$OutputRoot = Join-Path $RepoRoot "Output"

$Utf8NoBom = New-Object System.Text.UTF8Encoding($false)

function Write-TextFile {
    param(
        [string]$Path,
        [string]$Content,
        [ValidateSet("LF", "CRLF")]
        [string]$LineEnding = "LF"
    )
    $parent = Split-Path -Parent $Path
    if (-not (Test-Path $parent)) {
        New-Item -ItemType Directory -Force -Path $parent | Out-Null
    }
    $normalized = $Content -replace "`r`n", "`n" -replace "`r", "`n"
    if ($LineEnding -eq "CRLF") {
        $normalized = $normalized -replace "`n", "`r`n"
    }
    [System.IO.File]::WriteAllText($Path, $normalized, $Utf8NoBom)
}

function Get-CsprojContent {
    param(
        [string]$OutputType,
        [bool]$ExcludeTemplate
    )
    $excludeLine = if ($ExcludeTemplate) { "`n    <DefaultItemExcludes>`$(DefaultItemExcludes);template/**</DefaultItemExcludes>" } else { "" }
    return @"
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>$OutputType</OutputType>
    <TargetFramework>net9.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>$excludeLine
  </PropertyGroup>

  <ItemGroup>
    <Reference Include="FormigaPresentationView">
      <HintPath>libs/FormigaPresentationView.dll</HintPath>
    </Reference>
  </ItemGroup>

</Project>
"@
}

function Get-SlnContent {
    param([string]$ProjectName)
    return @"

Microsoft Visual Studio Solution File, Format Version 12.00
# Visual Studio Version 17
VisualStudioVersion = 17.0.31903.59
MinimumVisualStudioVersion = 10.0.40219.1
Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "$ProjectName", "$ProjectName.csproj", "{B4C1F5A0-9E2B-4F3A-8C1D-2A7E9F01B3C4}"
EndProject
Global
	GlobalSection(SolutionConfigurationPlatforms) = preSolution
		Debug|Any CPU = Debug|Any CPU
		Release|Any CPU = Release|Any CPU
	EndGlobalSection
	GlobalSection(ProjectConfigurationPlatforms) = postSolution
		{B4C1F5A0-9E2B-4F3A-8C1D-2A7E9F01B3C4}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
		{B4C1F5A0-9E2B-4F3A-8C1D-2A7E9F01B3C4}.Debug|Any CPU.Build.0 = Debug|Any CPU
		{B4C1F5A0-9E2B-4F3A-8C1D-2A7E9F01B3C4}.Release|Any CPU.ActiveCfg = Release|Any CPU
		{B4C1F5A0-9E2B-4F3A-8C1D-2A7E9F01B3C4}.Release|Any CPU.Build.0 = Release|Any CPU
	EndGlobalSection
	GlobalSection(SolutionProperties) = preSolution
		HideSolutionNode = FALSE
	EndGlobalSection
EndGlobal
"@
}

function Get-ProgramCsContent {
    param([string]$Namespace)
    return @"
using $Namespace;

var app = new App();
app.Run();
"@
}

function Get-AppCsContent {
    param(
        [string]$Namespace,
        [string]$InitialTheme,
        [string]$PlatformLabel
    )
    return @"
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.ThemeManager;
using $Namespace.app.Page;

namespace $Namespace;

/// <summary>
/// Ponto de configuracao principal do aplicativo Formiga ($PlatformLabel).
/// </summary>
public sealed class App
{
    public void Run()
    {
        using var api = new FormigaAPI(new FormigaAppConfig
        {
            DevMode = false,
            HideConsoleOnStart = true,
            InitialTheme = ThemePreset.$InitialTheme
        });

        api.ShowSplashScreen(new SplashScreenOptions
        {
            Title = "$Namespace",
            Subtitle = "Carregando aplicativo ($PlatformLabel)...",
            VersionText = "v1.3.0",
            DurationSeconds = 1.6f,
            AutoAdvance = true,
            AutoCloseOnComplete = true
        });

        MainPage.Create(api);
        api.StartApp();
    }
}
"@
}

function Get-MainPageCsContent {
    param(
        [string]$Namespace,
        [string]$PlatformLabel
    )
    return @"
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;

namespace $Namespace.app.Page;

/// <summary>
/// Tela inicial do projeto. Edite livremente para construir sua aplicacao.
/// </summary>
public static class MainPage
{
    public static FormigaPage Create(FormigaAPI api)
    {
        FormigaPage mainPage = api.CreatePage(new PageOptions
        {
            Title = "Formiga Presentation View ($PlatformLabel)",
            Width = 820,
            Height = 500
        });

        api.CreatePanel(mainPage, new PanelOptions
        {
            Width = 600,
            Height = 310,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });

        FormigaText title = api.CreateText(mainPage, new TextOptions
        {
            Text = "Bem-vindo ao Formiga Presentation View!",
            Y = -92,
            Width = 560,
            Height = 40,
            FontSize = 24,
            Bold = true,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });

        string bundleInfo = FormigaAPI.IsStandaloneBundle
            ? "Biblioteca Standalone ativa ($PlatformLabel) - zero dependencias externas."
            : "Biblioteca FormigaPresentationView carregada.";

        api.CreateText(mainPage, new TextOptions
        {
            Text = bundleInfo,
            Y = -46,
            Width = 560,
            Height = 28,
            FontSize = 14,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });

        api.CreateButton(mainPage, new ButtonOptions
        {
            Text = "Abrir Janela Secundaria",
            Y = 12,
            Width = 230,
            Height = 42,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            OnClick = () => OpenSampleModal(api, mainPage)
        });

        api.CreateButton(mainPage, new ButtonOptions
        {
            Text = "Tema Glass",
            X = -170,
            Y = 82,
            Width = 150,
            Height = 36,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            OnClick = () =>
            {
                api.ThemeApp(ThemePreset.Glass);
                title.Text = "Tema ativo: Glass";
            }
        });

        api.CreateButton(mainPage, new ButtonOptions
        {
            Text = "Tema Light",
            X = 0,
            Y = 82,
            Width = 150,
            Height = 36,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            OnClick = () =>
            {
                api.ThemeApp(ThemePreset.Light);
                title.Text = "Tema ativo: Light";
            }
        });

        api.CreateButton(mainPage, new ButtonOptions
        {
            Text = "Tema Dark",
            X = 170,
            Y = 82,
            Width = 150,
            Height = 36,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            OnClick = () =>
            {
                api.ThemeApp(ThemePreset.Dark);
                title.Text = "Tema ativo: Dark";
            }
        });

        return mainPage;
    }

    private static void OpenSampleModal(FormigaAPI api, FormigaPage parent)
    {
        FormigaPage modal = api.CreatePage(new PageOptions
        {
            Title = "Janela Secundaria",
            Width = 360,
            Height = 200,
            Parent = parent,
            Outside = false
        });

        api.CreateText(modal, new TextOptions
        {
            Text = "Seu projeto Formiga esta pronto!",
            Y = -24,
            Width = 320,
            Height = 32,
            FontSize = 16,
            Bold = true,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });

        api.CreateButton(modal, new ButtonOptions
        {
            Text = "OK",
            Y = 36,
            Width = 110,
            Height = 36,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            OnClick = () => api.DeletePage(modal)
        });
    }
}
"@
}

function Get-TemplateJsonContent {
    param([string]$PlatformName)
    return @"
{
  "`$schema": "http://json.schemastore.org/template",
  "author": "Formiga Team",
  "classifications": [ "Desktop", "GUI", "Cross-Platform", "Formiga" ],
  "identity": "FormigaPresentationView.Starter.$PlatformName",
  "name": "Formiga Presentation View App ($PlatformName)",
  "shortName": "formiga",
  "sourceName": "FormigaProject",
  "preferNameDirectory": true,
  "tags": {
    "language": "C#",
    "type": "project"
  }
}
"@
}

function Get-WindowsScripts {
    $installPs1 = @'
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
'@

    $installBat = @'
@echo off
setlocal
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0install.ps1"
if errorlevel 1 (
    echo.
    echo A instalacao falhou. Verifique as mensagens acima.
    pause
    exit /b 1
)
echo.
pause
'@

    $uninstallPs1 = @'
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
'@

    $uninstallBat = @'
@echo off
setlocal
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0uninstall.ps1"
if errorlevel 1 (
    echo.
    echo A desinstalacao falhou. Verifique as mensagens acima.
    pause
    exit /b 1
)
echo.
pause
'@

    $newProjectPs1 = @'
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
'@

    $newProjectBat = @'
@echo off
setlocal
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0new-project.ps1" %*
if errorlevel 1 (
    echo.
    pause
    exit /b 1
)
'@

    $runPs1 = @'
$ErrorActionPreference = "Stop"
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Host "[ERRO] .NET 9 SDK nao encontrado. Instale em https://dotnet.microsoft.com/download/dotnet/9.0" -ForegroundColor Red
    exit 1
}
Set-Location $PSScriptRoot
dotnet run --project "FormigaApp.csproj"
'@

    $runBat = @'
@echo off
setlocal
cd /d "%~dp0"
dotnet run --project "FormigaApp.csproj"
if errorlevel 1 (
    echo.
    echo Erro ao executar o projeto. Verifique se o .NET 9 SDK esta instalado.
    pause
    exit /b 1
)
'@

    return @{
        "install.ps1"     = $installPs1
        "install.bat"     = $installBat
        "uninstall.ps1"   = $uninstallPs1
        "uninstall.bat"   = $uninstallBat
        "new-project.ps1" = $newProjectPs1
        "new-project.bat" = $newProjectBat
        "run.ps1"         = $runPs1
        "run.bat"         = $runBat
    }
}

function Get-UnixScripts {
    param([string]$PlatformName)

    $installSh = @'
#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
LIBS_DIR="$SCRIPT_DIR/libs"
TEMPLATE_SRC="$SCRIPT_DIR/template"

if ! command -v dotnet >/dev/null 2>&1; then
    echo "[ERRO] .NET 9 SDK nao encontrado no PATH."
    echo "Instale o .NET 9 SDK em: https://dotnet.microsoft.com/download/dotnet/9.0"
    exit 1
fi

INSTALL_ROOT="${XDG_DATA_HOME:-$HOME/.local/share}/FormigaPresentationView/template"

if [ -d "$INSTALL_ROOT" ]; then
    echo "==> Instalacao anterior detectada em $INSTALL_ROOT. Atualizando para a nova versao..."
    dotnet new uninstall "$INSTALL_ROOT" >/dev/null 2>&1 || true
    rm -rf "$INSTALL_ROOT"
fi

echo "==> Copiando biblioteca (__PLATFORM__) e template para $INSTALL_ROOT..."
mkdir -p "$INSTALL_ROOT/libs"
cp -R "$TEMPLATE_SRC/." "$INSTALL_ROOT/"
cp "$LIBS_DIR/FormigaPresentationView.dll" "$INSTALL_ROOT/libs/"
if [ -f "$LIBS_DIR/FormigaPresentationView.xml" ]; then
    cp "$LIBS_DIR/FormigaPresentationView.xml" "$INSTALL_ROOT/libs/"
fi

echo "==> Registrando template 'dotnet new formiga'..."
dotnet new install "$INSTALL_ROOT" --force

echo ""
echo "Instalacao concluida com sucesso!"
echo "Agora voce pode criar projetos do zero em qualquer pasta (independente de IDE):"
echo "  dotnet new formiga -n MeuApp"
echo "  cd MeuApp"
echo "  dotnet run"
'@.Replace("__PLATFORM__", $PlatformName)

    $uninstallSh = @'
#!/usr/bin/env bash
set -euo pipefail

INSTALL_ROOT="${XDG_DATA_HOME:-$HOME/.local/share}/FormigaPresentationView/template"

if command -v dotnet >/dev/null 2>&1; then
    dotnet new uninstall "$INSTALL_ROOT" || true
fi

rm -rf "$INSTALL_ROOT"
echo "Template FormigaPresentationView removido."
'@

    $newProjectSh = @'
#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
LIBS_DIR="$SCRIPT_DIR/libs"
TEMPLATE_SRC="$SCRIPT_DIR/template"

PROJECT_NAME="${1:-}"
DEST_ROOT="${2:-$(pwd)}"

if [ -z "$PROJECT_NAME" ]; then
    read -r -p "Digite o nome do novo projeto (ex: MeuAppFormiga): " PROJECT_NAME
fi

if [[ ! "$PROJECT_NAME" =~ ^[A-Za-z_][A-Za-z0-9_]*$ ]]; then
    echo "[ERRO] Use apenas letras, numeros e '_' comecando por letra (ex: MeuAppFormiga)."
    exit 1
fi

TARGET_DIR="$DEST_ROOT/$PROJECT_NAME"
if [ -e "$TARGET_DIR" ]; then
    echo "[ERRO] A pasta de destino ja existe: $TARGET_DIR"
    exit 1
fi

echo "==> Criando projeto '$PROJECT_NAME' em $TARGET_DIR..."
mkdir -p "$TARGET_DIR/app/Page" "$TARGET_DIR/libs"

sed "s/FormigaProject/$PROJECT_NAME/g" "$TEMPLATE_SRC/FormigaProject.csproj" > "$TARGET_DIR/$PROJECT_NAME.csproj"
sed "s/FormigaProject/$PROJECT_NAME/g" "$TEMPLATE_SRC/Program.cs"            > "$TARGET_DIR/Program.cs"
sed "s/FormigaProject/$PROJECT_NAME/g" "$TEMPLATE_SRC/App.cs"                > "$TARGET_DIR/App.cs"
sed "s/FormigaProject/$PROJECT_NAME/g" "$TEMPLATE_SRC/app/Page/MainPage.cs"  > "$TARGET_DIR/app/Page/MainPage.cs"

cp "$LIBS_DIR/FormigaPresentationView.dll" "$TARGET_DIR/libs/"
if [ -f "$LIBS_DIR/FormigaPresentationView.xml" ]; then
    cp "$LIBS_DIR/FormigaPresentationView.xml" "$TARGET_DIR/libs/"
fi

echo ""
echo "Projeto '$PROJECT_NAME' criado com sucesso!"
echo "Para executar agora (independente de IDE):"
echo "  cd \"$TARGET_DIR\""
echo "  dotnet run"
'@

    $runSh = @'
#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

if ! command -v dotnet >/dev/null 2>&1; then
    echo "[ERRO] .NET 9 SDK nao encontrado. Instale em https://dotnet.microsoft.com/download/dotnet/9.0"
    exit 1
fi

cd "$SCRIPT_DIR"
dotnet run --project "FormigaApp.csproj"
'@

    return @{
        "install.sh"     = $installSh
        "uninstall.sh"   = $uninstallSh
        "new-project.sh" = $newProjectSh
        "run.sh"         = $runSh
    }
}

function Get-PlatformReadme {
    param(
        [string]$PlatformName,
        [string]$ArchSummary,
        [string]$InstallDotnetHint,
        [string]$ExtraNotes,
        [bool]$IsWindows
    )

    if ($IsWindows) {
        $tpl = @'
# FormigaPresentationView - Kit Oficial para __PLATFORM__

Biblioteca standalone (**arquivo unico `FormigaPresentationView.dll`**) e projeto inicial pronto para criar aplicativos desktop em **C# (.NET 9)** no **__PLATFORM__ (__ARCH__)** - **100% independente de IDE** (funciona com Terminal/CLI, Visual Studio, VS Code, JetBrains Rider, Neovim, etc.).

Todas as dependencias nativas (**SDL3** e **SkiaSharp**) para __PLATFORM__ ja estao embutidas dentro de `libs/FormigaPresentationView.dll`. Nao e necessario instalar pacotes NuGet extras nem configurar DLLs nativas manualmente.

---

## Pre-requisitos

- **.NET 9 SDK** (ou superior):
  __INSTALL_DOTNET__

---

## 1. Testar imediatamente (Projeto Pronto)

Voce pode executar o projeto inicial incluido nesta pasta imediatamente:

- **Duplo clique** em `run.bat`, ou
- Pelo terminal (PowerShell ou CMD):
  ```powershell
  dotnet run
  ```

---

## 2. Instalar o Template Oficial (`dotnet new formiga`)

Para iniciar novos projetos do zero a partir de **qualquer pasta do computador**, execute uma unica vez:

- **Duplo clique** em `install.bat`, ou via PowerShell:
  ```powershell
  .\install.ps1
  ```

Depois de instalado, crie e rode novos projetos de qualquer lugar:

```powershell
dotnet new formiga -n MeuApp
cd MeuApp
dotnet run
```

> Para desinstalar o template posteriormente, dê **duplo clique** em `uninstall.bat` ou execute `.\uninstall.ps1`.

---

## 3. Criar um Novo Projeto Sem Instalar Template Global

Voce tambem pode gerar um projeto limpo diretamente pelo script gerador:

```powershell
.\new-project.ps1 MeuApp
cd MeuApp
dotnet run
```

---

## 4. Usar Apenas a Biblioteca (`FormigaPresentationView.dll`) em um Projeto Existente

1. Copie `libs/FormigaPresentationView.dll` (e `libs/FormigaPresentationView.xml` para IntelliSense) para a pasta `libs/` do seu projeto `.NET 9`.
2. Adicione no seu arquivo `.csproj`:
   ```xml
   <ItemGroup>
     <Reference Include="FormigaPresentationView">
       <HintPath>libs/FormigaPresentationView.dll</HintPath>
     </Reference>
   </ItemGroup>
   ```
3. Execute `dotnet run`.

---

## Estrutura do Pacote

```text
FormigaPresentationView-__PLATFORM__/
|-- libs/
|   |-- FormigaPresentationView.dll   # Biblioteca standalone (SDL3 + SkiaSharp __PLATFORM__ embutidos)
|   |-- FormigaPresentationView.xml   # Documentacao XML (IntelliSense em qualquer IDE)
|   `-- FormigaPresentationView.pdb   # Simbolos de depuracao
|-- FormigaApp.csproj                 # Projeto inicial pronto (.NET 9)
|-- FormigaApp.sln                    # Solucao compativel com Visual Studio / Rider / VS Code
|-- Program.cs                        # Ponto de entrada
|-- App.cs                            # Configuracao da FormigaAPI
|-- app/Page/MainPage.cs              # Tela inicial de exemplo
|-- template/                         # Template para `dotnet new formiga`
|-- install.bat / install.ps1         # Instalador/atualizador do template global
|-- uninstall.bat / uninstall.ps1     # Desinstalador do template global
|-- new-project.bat / new-project.ps1 # Criador rapido de projetos do zero
`-- run.bat / run.ps1                 # Execucao imediata do projeto inicial
```
__EXTRA_NOTES__
'@
    }
    else {
        $tpl = @'
# FormigaPresentationView - Kit Oficial para __PLATFORM__

Biblioteca standalone (**arquivo unico `FormigaPresentationView.dll`**) e projeto inicial pronto para criar aplicativos desktop em **C# (.NET 9)** no **__PLATFORM__ (__ARCH__)** - **100% independente de IDE** (funciona com Terminal/CLI, VS Code, JetBrains Rider, Neovim, Emacs, etc.).

Todas as dependencias nativas (**SDL3** e **SkiaSharp**) para __PLATFORM__ ja estao embutidas dentro de `libs/FormigaPresentationView.dll`. Nao e necessario instalar pacotes NuGet extras nem configurar bibliotecas nativas manualmente.

---

## Pre-requisitos

- **.NET 9 SDK** (ou superior):
  __INSTALL_DOTNET__

---

## 1. Testar imediatamente (Projeto Pronto)

No terminal, dentro da pasta extraida:

```bash
./run.sh
```

Ou diretamente via CLI do .NET:

```bash
dotnet run
```

*(Caso o utilitario de extracao remova permissoes de execucao dos scripts, rode `chmod +x *.sh` uma vez.)*

---

## 2. Instalar o Template Oficial (`dotnet new formiga`)

Para iniciar novos projetos do zero a partir de **qualquer pasta do computador**, execute uma unica vez:

```bash
./install.sh
```

Depois de instalado, crie e rode novos projetos de qualquer lugar:

```bash
dotnet new formiga -n MeuApp
cd MeuApp
dotnet run
```

> Para desinstalar o template posteriormente, execute `./uninstall.sh`.

---

## 3. Criar um Novo Projeto Sem Instalar Template Global

Voce tambem pode gerar um projeto limpo diretamente pelo script gerador:

```bash
./new-project.sh MeuApp
cd MeuApp
dotnet run
```

---

## 4. Usar Apenas a Biblioteca (`FormigaPresentationView.dll`) em um Projeto Existente

1. Copie `libs/FormigaPresentationView.dll` (e `libs/FormigaPresentationView.xml` para IntelliSense) para a pasta `libs/` do seu projeto `.NET 9`.
2. Adicione no seu arquivo `.csproj`:
   ```xml
   <ItemGroup>
     <Reference Include="FormigaPresentationView">
       <HintPath>libs/FormigaPresentationView.dll</HintPath>
     </Reference>
   </ItemGroup>
   ```
3. Execute `dotnet run`.

---

## Estrutura do Pacote

```text
FormigaPresentationView-__PLATFORM__/
|-- libs/
|   |-- FormigaPresentationView.dll   # Biblioteca standalone (SDL3 + SkiaSharp __PLATFORM__ embutidos)
|   |-- FormigaPresentationView.xml   # Documentacao XML (IntelliSense em qualquer IDE)
|   `-- FormigaPresentationView.pdb   # Simbolos de depuracao
|-- FormigaApp.csproj                 # Projeto inicial pronto (.NET 9)
|-- FormigaApp.sln                    # Solucao compativel com Rider / VS Code / CLI
|-- Program.cs                        # Ponto de entrada
|-- App.cs                            # Configuracao da FormigaAPI
|-- app/Page/MainPage.cs              # Tela inicial de exemplo
|-- template/                         # Template para `dotnet new formiga`
|-- install.sh                        # Instalador do template global
|-- uninstall.sh                      # Desinstalador do template
|-- new-project.sh                    # Criador rapido de projetos do zero
`-- run.sh                            # Execucao imediata do projeto inicial
```
__EXTRA_NOTES__
'@
    }

    return $tpl.
        Replace("__PLATFORM__", $PlatformName).
        Replace("__ARCH__", $ArchSummary).
        Replace("__INSTALL_DOTNET__", $InstallDotnetHint).
        Replace("__EXTRA_NOTES__", $ExtraNotes)
}

function Compress-PlatformKit {
    param(
        [string]$SourceDir,
        [string]$ZipPath,
        [string]$RootFolderName
    )
    if (Test-Path $ZipPath) { Remove-Item -Force $ZipPath }

    $pythonCmd = Get-Command python -ErrorAction SilentlyContinue
    if ($pythonCmd) {
        $pyScript = @'
import os, sys, zipfile

src_dir, zip_path, root_name = sys.argv[1], sys.argv[2], sys.argv[3]

with zipfile.ZipFile(zip_path, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=9) as zf:
    for dirpath, dirnames, filenames in os.walk(src_dir):
        dirnames.sort()
        filenames.sort()
        for fname in filenames:
            full_path = os.path.join(dirpath, fname)
            rel_path = os.path.relpath(full_path, src_dir).replace("\\", "/")
            arc_name = f"{root_name}/{rel_path}"

            zi = zipfile.ZipInfo(arc_name)
            zi.compress_type = zipfile.ZIP_DEFLATED
            zi.create_system = 3  # Unix (preserves +x permissions on macOS/Linux)
            st = os.stat(full_path)
            import time
            t = time.localtime(st.st_mtime)
            zi.date_time = (max(t.tm_year, 1980), t.tm_mon, t.tm_mday, t.tm_hour, t.tm_min, t.tm_sec)
            if fname.endswith(".sh"):
                zi.external_attr = (0o100755 & 0xFFFF) << 16
            else:
                zi.external_attr = (0o100644 & 0xFFFF) << 16

            with open(full_path, "rb") as f:
                zf.writestr(zi, f.read())
'@
        $tempPy = Join-Path ([System.IO.Path]::GetTempPath()) "formiga_zip_$([Guid]::NewGuid().ToString('N')).py"
        try {
            Write-TextFile -Path $tempPy -Content $pyScript -LineEnding LF
            & $pythonCmd.Source $tempPy $SourceDir $ZipPath $RootFolderName
            if ($LASTEXITCODE -ne 0) { throw "Falha ao compactar $ZipPath via Python zipfile." }
        }
        finally {
            Remove-Item -Force $tempPy -ErrorAction SilentlyContinue
        }
    }
    else {
        # Fallback caso Python nao esteja instalado
        $stageDir = Join-Path ([System.IO.Path]::GetTempPath()) "formiga_stage_$([Guid]::NewGuid().ToString('N'))"
        try {
            $nested = Join-Path $stageDir $RootFolderName
            New-Item -ItemType Directory -Force -Path $nested | Out-Null
            Copy-Item -Recurse -Force (Join-Path $SourceDir "*") $nested
            Compress-Archive -Path $nested -DestinationPath $ZipPath -CompressionLevel Optimal -Force
        }
        finally {
            Remove-Item -Recurse -Force $stageDir -ErrorAction SilentlyContinue
        }
    }
}

$Platforms = @(
    @{
        Name              = "Windows"
        Rids              = "win-x64+win-x86+win-arm64"
        ExpectedResources = @(
            "FormigaBundle.managed.SDL3-CS.dll.gz",
            "FormigaBundle.managed.SkiaSharp.dll.gz",
            "FormigaBundle.native.win-x64.SDL3.dll.gz",
            "FormigaBundle.native.win-x64.libSkiaSharp.dll.gz",
            "FormigaBundle.native.win-x86.SDL3.dll.gz",
            "FormigaBundle.native.win-x86.libSkiaSharp.dll.gz",
            "FormigaBundle.native.win-arm64.SDL3.dll.gz",
            "FormigaBundle.native.win-arm64.libSkiaSharp.dll.gz"
        )
        OutputType        = "WinExe"
        InitialTheme      = "Glass"
        ArchSummary       = "x64, x86 e ARM64"
        InstallDotnetHint = '`winget install Microsoft.DotNet.SDK.9` ou baixe em https://dotnet.microsoft.com/download/dotnet/9.0'
        ExtraNotes        = @'

---

## Observacoes Windows

- O projeto usa `<OutputType>WinExe</OutputType>` para abrir sem piscar janela de console. Caso queira ver logs durante depuracao, chame `api.ShowConsole()` ou defina `HideConsoleOnStart = false`.
'@
        IsWindows         = $true
    },
    @{
        Name              = "macOS"
        Rids              = "osx-arm64+osx-x64+osx"
        ExpectedResources = @(
            "FormigaBundle.managed.SDL3-CS.dll.gz",
            "FormigaBundle.managed.SkiaSharp.dll.gz",
            "FormigaBundle.native.osx-arm64.libSDL3.dylib.gz",
            "FormigaBundle.native.osx-x64.libSDL3.dylib.gz",
            "FormigaBundle.native.osx.libSkiaSharp.dylib.gz"
        )
        OutputType        = "Exe"
        InitialTheme      = "Light"
        ArchSummary       = "Apple Silicon ARM64 e Intel x64"
        InstallDotnetHint = '`brew install --cask dotnet-sdk` ou baixe em https://dotnet.microsoft.com/download/dotnet/9.0'
        ExtraNotes        = @'

---

## Observacoes macOS

- Se o macOS Gatekeeper bloquear a execucao apos baixar pelo navegador, remova o atributo de quarentena na pasta extraida:
  ```bash
  xattr -dr com.apple.quarantine .
  ```
- Suporte nativo a Macs **Apple Silicon (M1/M2/M3/M4)** e **Intel x64**.
'@
        IsWindows         = $false
    },
    @{
        Name              = "Linux"
        Rids              = "linux-x64+linux-arm64"
        ExpectedResources = @(
            "FormigaBundle.managed.SDL3-CS.dll.gz",
            "FormigaBundle.managed.SkiaSharp.dll.gz",
            "FormigaBundle.native.linux-x64.libSDL3.so.gz",
            "FormigaBundle.native.linux-x64.libSkiaSharp.so.gz",
            "FormigaBundle.native.linux-arm64.libSDL3.so.gz",
            "FormigaBundle.native.linux-arm64.libSkiaSharp.so.gz"
        )
        OutputType        = "Exe"
        InitialTheme      = "Light"
        ArchSummary       = "x64 e ARM64 - X11/Wayland"
        InstallDotnetHint = 'Instale via gerenciador da sua distro (`apt`/`dnf`/`pacman`) ou em https://dotnet.microsoft.com/download/dotnet/9.0'
        ExtraNotes        = @'

---

## Observacoes Linux

- Compativel com sessoes graficas **X11** e **Wayland** em arquiteturas **x64** e **ARM64**.
- Em ambientes minimos sem fontes do sistema, instale `fontconfig` (ex.: `sudo apt install libfontconfig1`).
'@
        IsWindows         = $false
    }
)

Write-Host "==> Limpando pasta Output..." -ForegroundColor Cyan
if (Test-Path $OutputRoot) { Remove-Item -Recurse -Force $OutputRoot }
New-Item -ItemType Directory -Force -Path $OutputRoot | Out-Null

$Checksums = @()

foreach ($plat in $Platforms) {
    $name = $plat.Name
    $platDir = Join-Path $OutputRoot $name
    $libsDir = Join-Path $platDir "libs"
    $templateDir = Join-Path $platDir "template"
    $tempBuildOut = Join-Path $RepoRoot "obj\formiga-release-$name"

    Write-Host ""
    Write-Host "==> [$name] Compilando DLL Standalone ($($plat.Rids))..." -ForegroundColor Cyan
    if (Test-Path $tempBuildOut) { Remove-Item -Recurse -Force $tempBuildOut }
    New-Item -ItemType Directory -Force -Path $libsDir, (Join-Path $platDir "app\Page"), (Join-Path $templateDir ".template.config"), (Join-Path $templateDir "app\Page") | Out-Null

    dotnet build $Csproj -c $Configuration -o $tempBuildOut -p:FormigaBundleDependencies=true "-p:FormigaBundleRids=$($plat.Rids)" --no-incremental
    if ($LASTEXITCODE -ne 0) { throw "Falha ao compilar DLL Standalone para $name." }

    Copy-Item -Force (Join-Path $tempBuildOut "FormigaPresentationView.dll") $libsDir
    if (Test-Path (Join-Path $tempBuildOut "FormigaPresentationView.xml")) {
        Copy-Item -Force (Join-Path $tempBuildOut "FormigaPresentationView.xml") $libsDir
    }
    if (Test-Path (Join-Path $tempBuildOut "FormigaPresentationView.pdb")) {
        Copy-Item -Force (Join-Path $tempBuildOut "FormigaPresentationView.pdb") $libsDir
    }
    Remove-Item -Recurse -Force $tempBuildOut -ErrorAction SilentlyContinue

    # Valida recursos embutidos na DLL gerada
    $dllPath = Join-Path $libsDir "FormigaPresentationView.dll"
    $asm = [System.Reflection.Assembly]::Load([System.IO.File]::ReadAllBytes($dllPath))
    $embeddedNames = $asm.GetManifestResourceNames()
    foreach ($expected in $plat.ExpectedResources) {
        if ($embeddedNames -notcontains $expected) {
            throw "[$name] Recurso esperado nao encontrado em FormigaPresentationView.dll: $expected"
        }
    }
    $dllSizeMB = [math]::Round((Get-Item $dllPath).Length / 1MB, 2)
    Write-Host "    DLL validada: $dllSizeMB MB ($($embeddedNames.Count) recursos embutidos)" -ForegroundColor Green

    $eol = if ($plat.IsWindows) { "CRLF" } else { "LF" }

    # Projeto inicial pronto na raiz da pasta da plataforma
    Write-TextFile -Path (Join-Path $platDir "FormigaApp.csproj") -Content (Get-CsprojContent -OutputType $plat.OutputType -ExcludeTemplate $true) -LineEnding $eol
    Write-TextFile -Path (Join-Path $platDir "FormigaApp.sln") -Content (Get-SlnContent -ProjectName "FormigaApp") -LineEnding $eol
    Write-TextFile -Path (Join-Path $platDir "Program.cs") -Content (Get-ProgramCsContent -Namespace "FormigaApp") -LineEnding $eol
    Write-TextFile -Path (Join-Path $platDir "App.cs") -Content (Get-AppCsContent -Namespace "FormigaApp" -InitialTheme $plat.InitialTheme -PlatformLabel $name) -LineEnding $eol
    Write-TextFile -Path (Join-Path $platDir "app\Page\MainPage.cs") -Content (Get-MainPageCsContent -Namespace "FormigaApp" -PlatformLabel $name) -LineEnding $eol

    # Template oficial `dotnet new formiga`
    Write-TextFile -Path (Join-Path $templateDir ".template.config\template.json") -Content (Get-TemplateJsonContent -PlatformName $name) -LineEnding LF
    Write-TextFile -Path (Join-Path $templateDir "FormigaProject.csproj") -Content (Get-CsprojContent -OutputType $plat.OutputType -ExcludeTemplate $false) -LineEnding $eol
    Write-TextFile -Path (Join-Path $templateDir "Program.cs") -Content (Get-ProgramCsContent -Namespace "FormigaProject") -LineEnding $eol
    Write-TextFile -Path (Join-Path $templateDir "App.cs") -Content (Get-AppCsContent -Namespace "FormigaProject" -InitialTheme $plat.InitialTheme -PlatformLabel $name) -LineEnding $eol
    Write-TextFile -Path (Join-Path $templateDir "app\Page\MainPage.cs") -Content (Get-MainPageCsContent -Namespace "FormigaProject" -PlatformLabel $name) -LineEnding $eol

    # Scripts nativos da plataforma
    $scripts = if ($plat.IsWindows) { Get-WindowsScripts } else { Get-UnixScripts -PlatformName $name }
    foreach ($entry in $scripts.GetEnumerator()) {
        $scriptEol = if ($plat.IsWindows) { "CRLF" } else { "LF" }
        Write-TextFile -Path (Join-Path $platDir $entry.Key) -Content $entry.Value -LineEnding $scriptEol
    }

    # README e LICENSE
    $readme = Get-PlatformReadme -PlatformName $name -ArchSummary $plat.ArchSummary -InstallDotnetHint $plat.InstallDotnetHint -ExtraNotes $plat.ExtraNotes -IsWindows $plat.IsWindows
    Write-TextFile -Path (Join-Path $platDir "README.md") -Content $readme -LineEnding $eol
    if (Test-Path $LicenseFile) {
        Copy-Item -Force $LicenseFile (Join-Path $platDir "LICENSE.txt")
    }

    # Compactacao oficial para download no Formiga Website
    $zipName = "FormigaPresentationView-$name.zip"
    $zipPath = Join-Path $OutputRoot $zipName
    Write-Host "==> [$name] Compactando $zipName..." -ForegroundColor Cyan
    Compress-PlatformKit -SourceDir $platDir -ZipPath $zipPath -RootFolderName "FormigaPresentationView-$name"

    $zipSizeMB = [math]::Round((Get-Item $zipPath).Length / 1MB, 2)
    $hash = (Get-FileHash -Path $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
    $Checksums += "$hash  $zipName"
    Write-Host "    Arquivo pronto: Output\$zipName ($zipSizeMB MB | SHA256: $($hash.Substring(0, 12))...)" -ForegroundColor Green
}

Write-TextFile -Path (Join-Path $OutputRoot "SHA256SUMS.txt") -Content (($Checksums -join "`n") + "`n") -LineEnding LF

Write-Host ""
Write-Host "Todos os 3 pacotes oficiais foram gerados em Output/ com sucesso!" -ForegroundColor Green
Get-ChildItem $OutputRoot | Format-Table Name, Length, LastWriteTime -AutoSize
