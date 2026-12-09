# FormigaPresentationView - Kit Oficial para Windows

Biblioteca standalone (**arquivo unico `FormigaPresentationView.dll`**) e projeto inicial pronto para criar aplicativos desktop em **C# (.NET 9)** no **Windows (x64, x86 e ARM64)** - **100% independente de IDE** (funciona com Terminal/CLI, Visual Studio, VS Code, JetBrains Rider, Neovim, etc.).

Todas as dependencias nativas (**SDL3** e **SkiaSharp**) para Windows ja estao embutidas dentro de `libs/FormigaPresentationView.dll`. Nao e necessario instalar pacotes NuGet extras nem configurar DLLs nativas manualmente.

---

## Pre-requisitos

- **.NET 9 SDK** (ou superior):
  `winget install Microsoft.DotNet.SDK.9` ou baixe em https://dotnet.microsoft.com/download/dotnet/9.0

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

> Para desinstalar o template posteriormente, dÃª **duplo clique** em `uninstall.bat` ou execute `.\uninstall.ps1`.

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
FormigaPresentationView-Windows/
|-- libs/
|   |-- FormigaPresentationView.dll   # Biblioteca standalone (SDL3 + SkiaSharp Windows embutidos)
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

---

## Observacoes Windows

- O projeto usa `<OutputType>WinExe</OutputType>` para abrir sem piscar janela de console. Caso queira ver logs durante depuracao, chame `api.ShowConsole()` ou defina `HideConsoleOnStart = false`.