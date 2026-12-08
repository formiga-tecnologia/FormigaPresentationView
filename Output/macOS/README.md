# FormigaPresentationView - Kit Oficial para macOS

Biblioteca standalone (**arquivo unico `FormigaPresentationView.dll`**) e projeto inicial pronto para criar aplicativos desktop em **C# (.NET 9)** no **macOS (Apple Silicon ARM64 e Intel x64)** - **100% independente de IDE** (funciona com Terminal/CLI, VS Code, JetBrains Rider, Neovim, Emacs, etc.).

Todas as dependencias nativas (**SDL3** e **SkiaSharp**) para macOS ja estao embutidas dentro de `libs/FormigaPresentationView.dll`. Nao e necessario instalar pacotes NuGet extras nem configurar bibliotecas nativas manualmente.

---

## Pre-requisitos

- **.NET 9 SDK** (ou superior):
  `brew install --cask dotnet-sdk` ou baixe em https://dotnet.microsoft.com/download/dotnet/9.0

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
FormigaPresentationView-macOS/
|-- libs/
|   |-- FormigaPresentationView.dll   # Biblioteca standalone (SDL3 + SkiaSharp macOS embutidos)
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

---

## Observacoes macOS

- Se o macOS Gatekeeper bloquear a execucao apos baixar pelo navegador, remova o atributo de quarentena na pasta extraida:
  ```bash
  xattr -dr com.apple.quarantine .
  ```
- Suporte nativo a Macs **Apple Silicon (M1/M2/M3/M4)** e **Intel x64**.