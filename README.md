# FormigaPresentationView

Biblioteca/framework desktop multiplataforma em **C# (.NET 9)** empacotada como **DLL (`FormigaPresentationView.dll`)** e **pacote NuGet**, projetada para construir interfaces gráficas modernas e customizáveis para **Windows, Linux e macOS** utilizando **SDL3** (janelas e eventos) e **SkiaSharp** (renderização vetorial 2D de alta definição).

---

## Principais Recursos

- **Empacotado como DLL pronta para reuso**: basta importar `FormigaPresentationView.dll` (modo standalone de arquivo único, sem precisar instalar manualmente SDL3 ou SkiaSharp) ou o pacote NuGet `FormigaPresentationView.<versão>.nupkg` em qualquer novo projeto .NET 9.
- **Multiplataforma nativo**: funciona em Windows, Linux e macOS com uma única API, sem alterar configurações do sistema operacional.
- **Visual clássico e moderno**: temas prontos inspirados em **macOS Mojave** (Claro e Escuro) e **Windows Vista Aero**, além de customização completa via `ThemeApp` e `ThemeView`.
- **Janelas principais e secundárias (hierarquia pai/filho)**:
  - Por padrão (`Outside = false`), janelas secundárias abrem **dentro** da janela pai, podendo ser arrastadas, minimizadas, maximizadas e fechadas sem sair da área da janela principal.
  - Com `Outside = true`, abrem como **janelas nativas independentes** que podem ser movidas livremente para fora da janela principal.
  - Ao fechar uma janela pai (ou a janela principal), todas as janelas filhas abertas a partir dela são encerradas automaticamente em cascata.
- **Atualização em tempo de execução**: alterar textos, cores, tamanhos ou temas redesenha automaticamente a interface.
- **Sistema de layout cartesiano e responsivo**: suporte a coordenadas `X` e `Y`, largura/altura fixas ou percentuais (`WidthPercent` / `HeightPercent`), alinhamentos, margens, espaçamentos e redimensionamento automático.
- **Sistema de eventos e limpeza em segundo plano**: `OnClick`, `OnHover`, `OnHoverExit`, `OnFocus`, `OnBlur` e `OnKeyDown`, acompanhados por `LifecycleCleanupService` para eliminar eventos e recursos de janelas/componentes já fechados.
- **Modo Desenvolvimento (`DevMode = true`)**: realça componentes em azul ao passar o mouse, permite clicar e arrastar qualquer elemento para reposicioná-lo e abre a janela externa **DevMode** com coordenadas atualizadas em tempo real, botões de copiar/colar posições e ocultar/mostrar componentes.

---

## Pré-requisitos

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) ou superior.
- Sistema operacional desktop: **Windows 10/11**, **Linux (X11/Wayland)** ou **macOS**.

---

## Empacotando a DLL (`FormigaPresentationView.dll`)

No diretório raiz do repositório:

**Windows (PowerShell):**
```powershell
.\scripts\pack-dll.ps1
```

**Linux / macOS (Bash):**
```bash
./scripts/pack-dll.sh
```

O empacotamento gera automaticamente em `dist/`:

| Pasta | Conteúdo | Quando usar |
|---|---|---|
| `dist/standalone/FormigaPresentationView.dll` (+ `.xml`) | **DLL única autocontida** com `APIFormiga`, `SDL3-CS`, `SkiaSharp` e binários nativos (Windows, Linux e macOS) embutidos | Copiar e importar **apenas a DLL** em um novo projeto (`<Reference Include="..." />`) sem instalar pacotes extras |
| `dist/nuget/FormigaPresentationView.1.0.0.nupkg` | Pacote NuGet padrão com dependências transitivas | Instalar via `dotnet add package FormigaPresentationView --source ./dist/nuget` |
| `dist/lib/` | DLL modular + `SDL3-CS.dll` + `SkiaSharp.dll` + `runtimes/` + `FormigaPresentationView.targets` | Importar via `<Import Project="...\FormigaPresentationView.targets" />` |

> Também é possível gerar a DLL standalone diretamente via CLI filtrando plataformas (ex.: apenas Windows x64):
> ```bash
> dotnet build FormigaPresentationView.csproj -c Release -p:FormigaBundleDependencies=true -p:FormigaBundleRids=win-x64
> ```

---

## Executando os Projetos de Amostra

No diretório raiz do repositório:

```bash
# Amostra completa (MainPage, ControlPage, TextStudioPage, temas, DevMode, etc.)
dotnet run --project Samples/FormigaPresentationView.Sample/FormigaPresentationView.Sample.csproj

# Exemplo mínimo consumindo diretamente a DLL FormigaPresentationView.dll
dotnet run --project Samples/FormigaDllExample/FormigaDllExample.csproj
```

O aplicativo de amostra completo (`Samples/FormigaPresentationView.Sample/App.cs`) abre a janela principal exibindo:
1. O texto **"Hello World"** e o botão **"Say HI"** (além de menu superior, barra de ferramentas e alternância de temas *macOS Mojave Light*, *Windows Vista Aero* e *macOS Mojave Dark*).
2. Ao clicar em **"Say HI"**, uma janela secundária interna é aberta exibindo **"Hello User"** e o botão **"OK"**.
3. Ao clicar em **"OK"** (ou pressionar `Esc` / botão fechar), a tela **"Hello User"** é encerrada via `DeletePage`, mantendo a janela principal aberta.

### Executando os Testes Automatizados

```bash
dotnet test FormigaPresentationView.sln
```

---

## Estrutura do Projeto (`FormigaPresentationView.sln`)

```text
FormigaPresentationView/
├── FormigaPresentationView.sln             # Solução principal (Biblioteca DLL + Amostras + Testes)
├── FormigaPresentationView.csproj          # Biblioteca Class Library (.NET 9) -> gera FormigaPresentationView.dll
├── APIFormiga/                             # Núcleo completo empacotado dentro da DLL
│   ├── Application/                        # FormigaAPI, FormigaApplication, FormigaAppConfig, LifecycleCleanupService
│   ├── WindowManager/                      # WindowManager, FormigaPage, PageOptions, NativeWindowHost
│   ├── Rendering/                          # SkiaRenderer, RenderContext, AnimationEngine
│   ├── InputManager/                       # InputManager, InputState (mouse, teclado, toque)
│   ├── Components/                         # FormigaView, FormigaButton, FormigaText, FormigaPanel, Inputs, etc.
│   ├── Layout/                             # LayoutEngine, LayoutConfig, LayoutTypes
│   ├── ThemeManager/                       # ThemeManager, FormigaTheme, ViewStyle, FormigaColor
│   ├── Events/                             # EventManager, ViewEventType, ViewEventArgs
│   ├── DevTools/                           # DevModeManager, IClipboardService
│   └── Platform/                           # FormigaRuntimeResolver, FileDialogService, win.cs, Linux.cs, macOs.cs
├── Samples/
│   ├── FormigaPresentationView.Sample/     # Aplicativo de amostra completo consumindo a biblioteca
│   │   ├── Program.cs
│   │   ├── App.cs
│   │   └── app/                            # Page/, View/, Event/, Assets/
│   └── FormigaDllExample/                  # Projeto mínimo consumindo apenas FormigaPresentationView.dll
├── scripts/
│   ├── pack-dll.ps1                        # Empacotamento completo da DLL (Windows)
│   └── pack-dll.sh                         # Empacotamento completo da DLL (Linux/macOS)
└── Tests/
    ├── FormigaPresentationView.Tests.csproj
    ├── FrameworkCoreTests.cs
    ├── ComponentsApiTests.cs
    ├── HideStandartMenuTests.cs
    ├── NewFeaturesTests.cs
    └── DllPackagingTests.cs                # Valida empacotamento DLL e consumo em projeto externo isolado
```

---

## Como Criar um Novo Projeto Apenas Importando a DLL

### 1. Gerar a DLL (no repositório `FormigaPresentationView`)

```powershell
.\scripts\pack-dll.ps1
```

### 2. Criar um novo projeto em C#

```bash
dotnet new console -n MeuAppFormiga -f net9.0
cd MeuAppFormiga
```

### 3. Importar `FormigaPresentationView.dll` no `.csproj`

Copie `dist/standalone/FormigaPresentationView.dll` (e opcionalmente `FormigaPresentationView.xml` para IntelliSense) para uma pasta `libs/` do seu novo projeto e adicione **apenas** a referência da DLL no `MeuAppFormiga.csproj`:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net9.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <Reference Include="libs\FormigaPresentationView.dll" />
  </ItemGroup>
</Project>
```

> **Alternativa via NuGet local:** se preferir usar o `.nupkg` gerado em `dist/nuget/`, execute:
> ```bash
> dotnet add package FormigaPresentationView --source C:\caminho\para\FormigaPresentationView\dist\nuget
> ```

### 4. Escrever `Program.cs` usando `FormigaAPI`

Forma rápida com `FormigaAPI.Run`:

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;

FormigaAPI.Run(api =>
{
    FormigaPage mainPage = api.CreatePage(new PageOptions
    {
        Title = "Meu Aplicativo Formiga",
        Width = 800,
        Height = 500
    });

    api.CreateText(mainPage, new TextOptions
    {
        Text = "Olá, Formiga via DLL!",
        Y = -30,
        Width = 360,
        Height = 40,
        FontSize = 26,
        Bold = true,
        TextAlignment = TextAlignment.Center,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center
    });

    api.CreateButton(mainPage, new ButtonOptions
    {
        Text = "Abrir Janela",
        Y = 35,
        Width = 170,
        Height = 42,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        OnClick = () =>
        {
            FormigaPage modal = api.CreatePage(new PageOptions
            {
                Title = "Aviso",
                Width = 320,
                Height = 180,
                Parent = mainPage,
                Outside = false
            });

            api.CreateText(modal, new TextOptions
            {
                Text = "Janela secundária ativa!",
                Y = -20,
                Width = 260,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });

            api.CreateButton(modal, new ButtonOptions
            {
                Text = "Fechar",
                Y = 36,
                Width = 110,
                Height = 36,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                OnClick = () => api.DeletePage(modal)
            });
        }
    });
}, new FormigaAppConfig
{
    InitialTheme = ThemePreset.WindowsVistaAero,
    HideConsoleOnStart = true
});
```

> Você também pode continuar usando a estrutura tradicional (`App.cs` + pastas `app/Page`, `app/View`, `app/Event`) instanciando `using var api = new FormigaAPI(...);` e chamando `api.StartApp();`.

### 5. Executar seu novo projeto

```bash
dotnet run
```

---

## Referência da API Pública (`FormigaAPI`)

### `CreatePage`
Cria uma janela principal (primeira chamada) ou secundária (chamadas seguintes).

```csharp
// Janela secundária interna (não sai da janela pai)
FormigaPage interna = api.CreatePage(new PageOptions
{
    Title = "Configurações",
    Width = 420,
    Height = 300,
    DisplayMode = WindowDisplayMode.Normal,
    BackgroundColor = FormigaColor.FromHex("#F7F9FC"),
    Parent = mainPage,
    Outside = false
});

// Janela secundária independente (pode ser movida para fora da janela principal)
FormigaPage externa = api.CreatePage(
    title: "Inspetor",
    width: 360,
    height = 420,
    outside: true,
    parent: mainPage);
```

### `CreateButton`
Cria um botão com dimensões, cores, alinhamento e ação de clique.

```csharp
FormigaButton btn = api.CreateButton(mainPage, new ButtonOptions
{
    Text = "Say HI",
    X = 0,
    Y = 40,
    Width = 160,
    Height = 42,
    BackgroundColor = FormigaColor.FromHex("#0A84FF"),
    FontColor = FormigaColor.White,
    HorizontalAlignment = HorizontalAlignment.Center,
    VerticalAlignment = VerticalAlignment.Center,
    OnClick = () => Console.WriteLine("Botão clicado!")
});
```

### `CreateText`
Cria um texto estático ou atualizável em tempo de execução.

```csharp
FormigaText titulo = api.CreateText(mainPage, new TextOptions
{
    Text = "Hello World",
    FontSize = 28,
    Bold = true,
    FontColor = FormigaColor.FromHex("#1D222B"),
    TextAlignment = TextAlignment.Center,
    HorizontalAlignment = HorizontalAlignment.Center,
    VerticalAlignment = VerticalAlignment.Top,
    Margin = new Thickness(0, 40, 0, 0)
});

// Atualização automática em tempo de execução:
titulo.Text = "Texto atualizado!";
```

### `CreatePanel`
Cria um painel/cartão decorativo com bordas arredondadas e sombra.

```csharp
FormigaPanel card = api.CreatePanel(
    mainPage,
    width: 440,
    height: 240,
    horizontalAlignment: HorizontalAlignment.Center,
    verticalAlignment: VerticalAlignment.Center);
```

### `OnEvent`
Associa eventos (`OnClick`, `OnHover`, `OnHoverExit`, `OnFocus`, `OnBlur`, `OnKeyDown`) a qualquer componente existente.

```csharp
api.OnEvent(btn, ViewEventType.OnHover, args =>
{
    titulo.Text = "Mouse sobre o botão!";
});

api.OnEvent(btn, ViewEventType.OnFocus, args =>
{
    Console.WriteLine("Botão recebeu foco.");
});
```

### `DeletePage` e `DeleteView`
Encerram janelas (em cascata com todas as filhas) ou removem componentes individuais, revogando automaticamente seus eventos.

```csharp
api.DeleteView(btn);      // Remove o botão da tela e cancela seus eventos
api.DeletePage(interna);  // Fecha a janela e todas as janelas abertas a partir dela
```

### `UpdateView`
Força recálculo de layout e redesenho imediato em todas as janelas abertas (o framework já faz isso automaticamente em alterações de propriedade).

```csharp
api.UpdateView();
```

### `ThemeApp` e `ThemeView`
Configuram temas globais da aplicação ou estilos específicos por componente/página.

```csharp
// Tema global pronto
api.ThemeApp(ThemePreset.WindowsVistaAero);
api.ThemeApp(ThemePreset.MacOsMojaveLight);
api.ThemeApp(ThemePreset.MacOsMojaveDark);

// Tema personalizado para um único componente
api.ThemeView(btn, new ViewStyle
{
    BackgroundColor = FormigaColor.FromHex("#2E7D32"),
    HoverBackgroundColor = FormigaColor.FromHex("#388E3C"),
    ForegroundColor = FormigaColor.White,
    CornerRadius = 12f
});
```

### `StartApp`, `StopApp`, `HideConsole` e `ShowConsole`
Controlam o ciclo de vida da aplicação e a visibilidade do console.

> **Comportamento padrão:** Por padrão, `HideConsoleOnStart` é `true` na `FormigaAPI` — ao chamar `StartApp()`, o console é ocultado automaticamente para que apenas a aplicação gráfica apareça ao usuário. Caso deseje exibir o console (por exemplo, para depuração), chame `api.ShowConsole()` ou defina `api.HideConsoleOnStart = false`.

```csharp
api.StartApp();    // Oculta o console por padrão, inicia as janelas e entra no loop principal
api.ShowConsole(); // Opcional: exibe o console caso queira visualizar logs
api.HideConsole(); // Oculta novamente o console
api.StopApp();     // Fecha todas as janelas e encerra a aplicação
```

> **Dica para novos projetos no Windows:** Se quiser evitar até o rápido piscar inicial do console antes do `Main()`, defina `<OutputType>WinExe</OutputType>` no `.csproj` (continua multiplataforma para Windows, Linux e macOS, e `api.ShowConsole()` continua funcionando sob demanda).

### Modo Desenvolvimento (`DevMode`)
Permite inspecionar e ajustar visualmente o layout da aplicação em tempo de execução. Por padrão vem desativado (`DevMode = false`) e **só entra em ação quando habilitado**.

### Ocultar Barra Padrão do SO (`HideStandartMenu`)
Configurável via `FormigaAppConfig { HideStandartMenu = true }`, `api.HideStandartMenu = true` ou por janela em `PageOptions { HideStandartMenu = true }` (funciona em **Windows, Linux e macOS**):
- Oculta a barra de título padrão do sistema operacional (`SDL.WindowFlags.Borderless`), mantendo visível apenas o menu superior (`FormigaMenuBar`) e o conteúdo abaixo.
- Exibe os botões **Minimizar**, **Maximizar/Restaurar** e **Fechar** integrados ao final da barra de menu superior.
- Permite **clicar e arrastar** a área livre da barra de menu para mover a janela (e duplo clique para maximizar/restaurar), além de redimensionar pelas bordas nativamente em qualquer sistema operacional.

```csharp
// Via objeto de configuração inicial:
using var api = new FormigaAPI(new FormigaAppConfig
{
    DevMode = true
});

// Ou diretamente pela propriedade da API:
api.DevMode = true;
```

Quando `DevMode = true`:
- **Destaque azul no hover**: ao passar o mouse sobre qualquer componente (botão, texto, painel), ele fica destacado em azul com borda, alças de canto e etiqueta flutuante com `X` e `Y`.
- **Clique e arraste**: clicar e arrastar um componente move sua posição em tempo real sem disparar acidentalmente o `OnClick` (cliques simples continuam funcionando normalmente).
- **Janela externa `DevMode`**: ao iniciar o arraste, uma janela independente fora do programa chamada **DevMode** é aberta automaticamente exibindo todas as páginas e componentes com suas posições atualizadas em tempo real.
- **Copiar, Colar e Ocultar**:
  - **Copiar** / **Copiar Tudo**: envia as coordenadas formatadas em C# (`X = ...f, Y = ...f, ...`) para a área de transferência para colar direto no código.
  - **Colar**: aplica coordenadas da área de transferência (ex.: `X = 120, Y = 45` ou snippet copiado) diretamente em um componente.
  - **Ocultar** / **Mostrar** / **Mostrar Todos**: oculta ou reexibe componentes em tempo real durante os testes de layout.

---

## Sistema de Coordenadas e Layout Responsivo

Cada componente possui um objeto `Layout` (`LayoutConfig`) operando no plano cartesiano `(X, Y)`:

- **Posição absoluta**: `X`, `Y`, `Width`, `Height`.
- **Alinhamento**: `HorizontalAlignment` (`Left`, `Center`, `Right`, `Stretch`) e `VerticalAlignment` (`Top`, `Center`, `Bottom`, `Stretch`).
- **Margens e espaçamentos**: `Margin` e `Padding` via `Thickness`.
- **Responsividade**: `WidthPercent` / `HeightPercent` (de `0.0f` a `1.0f`), `MinWidth`, `MaxWidth`, `AutoSize`. Sempre que a janela é redimensionada, o `LayoutEngine` recalcula todas as posições automaticamente.

---

## Atalhos de Teclado Integrados

- `Tab`: alterna o foco entre os botões da janela ativa.
- `Enter` ou `Espaço`: aciona `OnClick` no botão em foco.
- `Esc`: fecha a janela secundária interna no topo.
