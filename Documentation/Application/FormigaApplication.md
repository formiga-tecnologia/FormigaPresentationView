# FormigaApplication

- **Finalidade:** Núcleo de execução e orquestração do framework `FormigaPresentationView`, responsável por gerenciar o ciclo de vida SDL3, o loop principal, os subsistemas internos, diálogos nativos, fila da thread principal e SplashScreen.
- **Namespace:** `FormigaPresentationView.APIFormiga.Application`
- **Arquivo fonte:** `APIFormiga/Application/FormigaApplication.cs`
- **Herança / Interfaces:** `public sealed class FormigaApplication : IDisposable`

---

## Visão Geral

`FormigaApplication` é o motor central por trás de `FormigaAPI`. Enquanto `FormigaAPI` oferece a fachada simplificada para criar páginas e componentes, `FormigaApplication` instancia e conecta todos os módulos do framework:

- Adaptação de plataforma (`IPlatformAdapter`) e diálogos nativos de arquivo (`IFileDialogService`)
- Motor de layout (`LayoutEngine`), gerenciador de eventos (`EventManager`), temas (`ThemeManager`) e janelas (`WindowManager`)
- Motor de animações (`AnimationEngine`), renderizador (`SkiaRenderer`), entrada (`InputManager`), ferramentas de desenvolvimento (`DevModeManager`) e limpeza em segundo plano (`LifecycleCleanupService`)

Durante `StartApp()`, ela inicializa o subsistema de vídeo do **SDL3**, associa `NativeWindowHost` a cada página nativa (ou apenas ao `ActiveSplashScreen`, se existir), inicia o `CleanupService` e entra no loop principal (~60 FPS com `SDL.Delay(12u)` quando ativo / `16u` em repouso), processando eventos SDL3 (mouse, teclado, texto UTF-8, toque, redimensionamento, arraste de janela sem borda e Drag and Drop de arquivos), executando ações agendadas na thread principal, avançando animações e renderizando quadros SkiaSharp.

Ao encerrar a janela principal ou chamar `StopApp()`, realiza o desligamento limpo de todos os hosts nativos, fecha páginas, encerra `SDL.Quit()` e restaura o console compartilhado no Windows se tiver sido ocultado automaticamente.

---

## Construtores

### `FormigaApplication(...)`

```csharp
public FormigaApplication(
    IPlatformAdapter? platform = null,
    FormigaAppConfig? config = null,
    IClipboardService? clipboard = null,
    IFileDialogService? fileDialogService = null)
```

- **Parâmetros:**
  - `platform` (`IPlatformAdapter?`, padrão `null`): Adaptador de sistema operacional (ex.: Windows/Linux/macOS). Se `null`, é resolvido via `PlatformFactory.CreateCurrent()`.
  - `config` (`FormigaAppConfig?`, padrão `null`): Configurações iniciais da aplicação (`HideConsoleOnStart`, `DevMode`, `HideStandartMenu`, `InitialTheme`). Se `InitialTheme` for `null`, usa `ThemePreset.Light`.
  - `clipboard` (`IClipboardService?`, padrão `null`): Serviço de área de transferência compartilhado entre `DevModeManager` e `InputManager`.
  - `fileDialogService` (`IFileDialogService?`, padrão `null`): Serviço de diálogos nativos de abrir/salvar arquivos. Se `null`, instancia `SdlFileDialogService(EnqueueMainThreadAction)`.
- **Efeitos colaterais:** Instancia todos os módulos do framework e assina os eventos `ThemeManager.ThemeChanged`, `WindowManager.PageCreated`, `WindowManager.PageClosed` e `WindowManager.MainPageClosed`.

```csharp
var config = new FormigaAppConfig { InitialTheme = ThemePreset.Dark, DevMode = false };
using var app = new FormigaApplication(config: config);
```

---

## Propriedades e Eventos

| Nome | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `Platform` | `IPlatformAdapter` | `PlatformFactory.CreateCurrent()` (`get;`) | Adaptador específico da plataforma atual (fonte padrão, ocultamento/exibição de console, etc.). |
| `FileDialogService` | `IFileDialogService` | `SdlFileDialogService` (`get;`) | Serviço usado para abrir diálogos nativos de seleção e salvamento de arquivos. |
| `LayoutEngine` | `LayoutEngine` | Nova instância (`get;`) | Motor de cálculo responsivo de retângulos e contenção dentro da janela pai. |
| `EventManager` | `EventManager` | Nova instância (`get;`) | Barramento de assinatura e despacho de eventos de `FormigaView`. |
| `ThemeManager` | `ThemeManager` | Tema `Light` ou `config.InitialTheme` (`get;`) | Gerenciador global de tema da aplicação e estilos individuais por view. |
| `WindowManager` | `WindowManager` | Nova instância (`get;`) | Gerenciador de páginas principais, filhas internas e janelas externas. |
| `AnimationEngine` | `AnimationEngine` | Nova instância (`get;`) | Motor de animações de transição, hover e animações `from -> to`. |
| `Renderer` | `SkiaRenderer` | Nova instância (`get;`) | Renderizador vetorial SkiaSharp utilizado pelos `NativeWindowHost`. |
| `InputManager` | `InputManager` | Nova instância (`get;`) | Processador de entrada de ponteiro, teclado, texto, roda do mouse e Drag and Drop. |
| `DevModeManager` | `DevModeManager` | Nova instância (`get;`) | Gerenciador do Modo Desenvolvimento e da janela externa de inspeção `"DevMode"`. |
| `CleanupService` | `LifecycleCleanupService` | Nova instância (`get;`) | Serviço periódico em segundo plano para limpeza de eventos, páginas, animações e entrada. |
| `ActiveSplashScreen` | `FormigaSplashScreen?` | `null` (`get; private set;`) | Referência à tela de inicialização (SplashScreen) atualmente ativa, se houver. |
| `DevMode` | `bool` | `false` (`get; set;`) | Ativa ou desativa o Modo Desenvolvimento (delega para `DevModeManager.IsEnabled`). |
| `HideConsoleOnStart` | `bool` | `true` (`get; set;`) | Indica se o console deve ser ocultado automaticamente ao iniciar a aplicação via `StartApp()`. |
| `HideStandartMenu` | `bool` | `false` (`get; set;`) | Oculta a barra de título padrão do SO nas janelas nativas (exceto janelas `IsDevToolWindow`). Atualiza `WindowManager.DefaultHideStandartMenu` e aplica imediatamente às páginas nativas já abertas. |
| `IsRunning` | `bool` | `false` (`get;`) | Indica se o loop principal da aplicação está em execução. |

---

## Métodos

### `StartApp`

```csharp
public void StartApp()
```

- **Para que serve:** Inicia a aplicação: oculta o console se `HideConsoleOnStart` for `true`, inicializa `SDL.Init(SDL.InitFlags.Video)`, cria hosts nativos SDL3 (apenas para o `ActiveSplashScreen` caso exista, ou para todas as páginas nativas abertas), invalida o layout de todas as páginas, inicia o `CleanupService` e entra no loop principal bloqueante (`RunMainLoop()`). Ao sair do loop (ou em caso de exceção), garante o desligamento completo em `finally`.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Exceções:**
  - `ObjectDisposedException`: se a instância já foi descartada.
  - `InvalidOperationException`: se não houver nenhuma `MainPage` nem `ActiveSplashScreen` registrados antes de iniciar, ou se `SDL.Init(SDL.InitFlags.Video)` falhar.
- **Como usar:**

```csharp
using var api = new FormigaAPI();
api.CreatePage("Minha App");
api.Application.StartApp(); // ou api.StartApp();
```

---

### `StopApp`

```csharp
public void StopApp()
```

- **Para que serve:** Solicita o encerramento limpo da aplicação, definindo `IsRunning = false` e fechando ordenadamente todas as janelas abertas via `WindowManager.CloseAllPages()`.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.Application.StopApp();
```

---

### `UpdateView`

```csharp
public void UpdateView()
```

- **Para que serve:** Força a invalidação e o recálculo imediato de layout em todas as páginas (`WindowManager.InvalidateAllPages()`). Caso a aplicação já esteja em execução com o SDL3 inicializado, renderiza imediatamente um novo quadro em todos os `NativeWindowHost` cujas páginas não estejam fechadas.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**

```csharp
api.Application.UpdateView();
```

---

### `EnqueueMainThreadAction`

```csharp
public void EnqueueMainThreadAction(Action action)
```

- **Para que serve:** Agenda uma ação para ser executada com segurança na thread principal da interface gráfica durante a próxima iteração do loop principal. Caso a aplicação ainda não esteja rodando (`!IsRunning`), executa `action()` imediatamente. Essencial ao atualizar componentes a partir de `Task.Run` ou callbacks assíncronos de SO.
- **Parâmetros:**
  - `action` (`Action`): Callback a ser executado na thread da UI (não pode ser `null`).
- **Retorno:** `void`.
- **Como usar:**

```csharp
Task.Run(async () =>
{
    await Task.Delay(1000);
    api.Application.EnqueueMainThreadAction(() =>
    {
        statusText.Text = "Carregamento assíncrono concluído!";
    });
});
```

---

### `ProcessPendingMainThreadActions`

```csharp
public int ProcessPendingMainThreadActions()
```

- **Para que serve:** Desenfileira e executa todas as ações atualmente pendentes na fila da thread principal (`_mainThreadQueue`). É chamado automaticamente a cada iteração do loop principal, podendo também ser invocado manualmente em testes automatizados.
- **Parâmetros:** Nenhum.
- **Retorno:** `int` — quantidade de ações executadas.
- **Como usar:**

```csharp
int executed = app.ProcessPendingMainThreadActions();
```

---

### `OpenFileDialog`

```csharp
public void OpenFileDialog(
    FormigaPage? ownerPage,
    OpenFileDialogOptions? options,
    Action<FileDialogResult> onResult)
```

- **Para que serve:** Abre o diálogo nativo do sistema operacional para seleção de um ou mais arquivos, associando-o ao handle nativo SDL3 da janela raiz de `ownerPage` (ou da `MainPage` caso `ownerPage` seja `null`).
- **Parâmetros:**
  - `ownerPage` (`FormigaPage?`): Janela proprietária opcional do diálogo.
  - `options` (`OpenFileDialogOptions?`): Opções do diálogo (título, filtros, seleção múltipla, pasta inicial). Quando `null`, usa `new OpenFileDialogOptions()`.
  - `onResult` (`Action<FileDialogResult>`): Callback disparado com o resultado (não pode ser `null`).
- **Retorno:** `void`.
- **Como usar:**

```csharp
app.OpenFileDialog(mainPage, new OpenFileDialogOptions { AllowMultiple = true }, result =>
{
    if (result.Success)
        Console.WriteLine($"Selecionados: {result.Files.Count}");
});
```

---

### `SaveFileDialog`

```csharp
public void SaveFileDialog(
    FormigaPage? ownerPage,
    SaveFileDialogOptions? options,
    Action<FileDialogResult> onResult)
```

- **Para que serve:** Abre o diálogo nativo do sistema operacional para o usuário escolher o destino de salvamento de um arquivo.
- **Parâmetros:**
  - `ownerPage` (`FormigaPage?`): Janela proprietária opcional do diálogo.
  - `options` (`SaveFileDialogOptions?`): Configurações do diálogo (nome padrão, filtros, extensão padrão). Quando `null`, usa `new SaveFileDialogOptions()`.
  - `onResult` (`Action<FileDialogResult>`): Callback com o caminho escolhido ou status de cancelamento (não pode ser `null`).
- **Retorno:** `void`.
- **Como usar:**

```csharp
app.SaveFileDialog(mainPage, new SaveFileDialogOptions { DefaultExtension = ".json" }, result =>
{
    if (result.Success)
        Console.WriteLine($"Salvar em: {result.FirstPath}");
});
```

---

### `ExportTextFile`

```csharp
public void ExportTextFile(
    FormigaPage? ownerPage,
    string content,
    SaveFileDialogOptions? options = null,
    Action<FileExportResult>? onCompleted = null,
    Encoding? encoding = null)
```

- **Para que serve:** Combina `SaveFileDialog` com a gravação automática de texto em disco (`SdlFileDialogService.WriteTextToFile`), garantindo a aplicação de `options.DefaultExtension` (padrão `.txt`) e informando sucesso, cancelamento ou erro ao callback `onCompleted`.
- **Parâmetros:**
  - `ownerPage` (`FormigaPage?`): Janela proprietária opcional.
  - `content` (`string`): Conteúdo textual a ser gravado.
  - `options` (`SaveFileDialogOptions?`, padrão `null`): Opções do diálogo de salvamento.
  - `onCompleted` (`Action<FileExportResult>?`, padrão `null`): Callback opcional com o resultado da exportação.
  - `encoding` (`Encoding?`, padrão `null`): Codificação desejada para o arquivo (quando `null`, usa o padrão do serviço).
- **Retorno:** `void`.
- **Como usar:**

```csharp
app.ExportTextFile(
    mainPage,
    content: "Relatório gerado pelo Formiga",
    options: new SaveFileDialogOptions { DefaultExtension = ".txt" },
    onCompleted: res => Console.WriteLine(res.Success ? $"Salvo em {res.FilePath}" : res.ErrorMessage));
```

---

### `ExportBytesFile`

```csharp
public void ExportBytesFile(
    FormigaPage? ownerPage,
    byte[] data,
    SaveFileDialogOptions? options = null,
    Action<FileExportResult>? onCompleted = null)
```

- **Para que serve:** Abre o diálogo nativo de salvar arquivo e grava um vetor de bytes (`data`) no caminho selecionado pelo usuário via `SdlFileDialogService.WriteBytesToFile`.
- **Parâmetros:**
  - `ownerPage` (`FormigaPage?`): Janela proprietária opcional.
  - `data` (`byte[]`): Conteúdo binário a ser salvo.
  - `options` (`SaveFileDialogOptions?`, padrão `null`): Opções do diálogo de salvamento.
  - `onCompleted` (`Action<FileExportResult>?`, padrão `null`): Callback opcional com o resultado da operação.
- **Retorno:** `void`.
- **Como usar:**

```csharp
byte[] payload = System.Text.Encoding.UTF8.GetBytes("dados binários");
app.ExportBytesFile(mainPage, payload, new SaveFileDialogOptions { DefaultExtension = ".bin" });
```

---

### `CreateSplashScreen`

```csharp
public FormigaSplashScreen CreateSplashScreen(SplashScreenOptions options)
```

- **Para que serve:** Cria e registra uma tela de inicialização sem bordas (`Outside = true`, `Resizable = false`, `HideStandartMenu = true`, `IsSplashScreen = true`) com gradiente, logo opcional, título, subtítulo, versão opcional, texto de status e barra de progresso integrada. Caso já haja um `ActiveSplashScreen` aberto, fecha o anterior primeiro. Ao concluir, dispara `CompleteSplashScreen`, invocando `MainPageFactory` (se configurado), fechando o splash e anexando os hosts nativos das páginas principais pendentes.
- **Parâmetros:**
  - `options` (`SplashScreenOptions`): Configurações visuais e comportamentais do SplashScreen (não pode ser `null`).
- **Retorno:** `FormigaSplashScreen` — controlador da tela de inicialização criada.
- **Como usar:**

```csharp
var splash = app.CreateSplashScreen(new SplashScreenOptions
{
    Title = "Formiga Studio",
    Subtitle = "Carregando módulos...",
    DurationSeconds = 2.5f,
    AutoAdvance = true,
    MainPageFactory = () => api.CreatePage("Janela Principal")
});
```

---

### `HideConsole`

```csharp
public void HideConsole()
```

- **Para que serve:** Define `HideConsoleOnStart = true` e solicita imediatamente ao adaptador de plataforma (`Platform.HideConsole()`) que oculte a janela do console, quando suportado pelo sistema operacional.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**

```csharp
app.HideConsole();
```

---

### `ShowConsole`

```csharp
public void ShowConsole()
```

- **Para que serve:** Define `HideConsoleOnStart = false`, desativa a restauração automática interna de console e exibe novamente a janela do console via `Platform.ShowConsole()`.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**

```csharp
app.ShowConsole();
```

---

### `Dispose`

```csharp
public void Dispose()
```

- **Para que serve:** Encerra e libera todos os recursos gerenciados e nativos da aplicação de forma idempotente: executa `ShutdownInternal()` (para o `CleanupService`, fecha todas as páginas, descarta todos os `NativeWindowHost`, chama `SDL.Quit()` e restaura console compartilhado no Windows se aplicável), descarta `CleanupService` e descarta `Renderer`.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**

```csharp
using var app = new FormigaApplication();
// ...
// Dispose() é chamado automaticamente ao final do bloco using
```

---

### Métodos Internos Relevantes (`internal`)

Estes métodos são `internal` e fazem parte da integração arquitetural entre `FormigaAPI`, componentes e o subsistema nativo SDL3:

#### `BindFilePicker` (`internal`)

```csharp
internal void BindFilePicker(FormigaFilePicker picker)
```

- **Para que serve:** Conecta o evento `picker.RequestOpenDialogHandler` ao método `OpenFileDialog`, encaminhando automaticamente os arquivos selecionados no diálogo nativo do SO para `picker.ApplyReceivedFiles(...)` ou reportando erros em `picker.StatusMessage`.

#### `BindWebBrowser` (`internal`)

```csharp
internal void BindWebBrowser(FormigaWebBrowser browser)
```

- **Para que serve:** Associa `browser.DispatchToMainThread` ao método `EnqueueMainThreadAction`, permitindo que operações assíncronas do navegador embarcado atualizem a UI com segurança na thread principal.

#### `ResolveNativeWindowHandle` (`internal`)

```csharp
internal IntPtr ResolveNativeWindowHandle(FormigaPage? page)
```

- **Para que serve:** Resolve o ponteiro nativo `SDL_Window*` (`IntPtr`) correspondente à janela nativa raiz (`page.GetRootNativePage()` ou `WindowManager.MainPage`). Retorna `IntPtr.Zero` se nenhum host nativo estiver associado.

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.ThemeManager;

var config = new FormigaAppConfig
{
    InitialTheme = ThemePreset.Dark,
    HideConsoleOnStart = false
};

using var api = new FormigaAPI(config);
FormigaApplication app = api.Application;

var page = api.CreatePage("Orquestração FormigaApplication", width: 720, height: 420);
var status = api.CreateText(page, "Pronto para tarefa em background.", x: 24, y: 24, width: 650);

api.CreateButton(page, "Executar Tarefa Assíncrona", x: 24, y: 80, width: 240, onClick: () =>
{
    status.Text = "Processando em thread secundária...";
    Task.Run(async () =>
    {
        await Task.Delay(1500);
        app.EnqueueMainThreadAction(() =>
        {
            status.Text = $"Concluído! Varreduras do CleanupService: {app.CleanupService.TotalSweepCount}";
        });
    });
});

api.CreateButton(page, "Exportar Relatório (.txt)", x: 280, y: 80, width: 220, onClick: () =>
{
    app.ExportTextFile(page, status.Text, onCompleted: result =>
    {
        if (result.Success)
            status.Text = $"Exportado para: {result.FilePath}";
    });
});

app.StartApp();
```
