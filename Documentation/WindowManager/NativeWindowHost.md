# NativeWindowHost

- **Finalidade:** Hospedeiro interno de janela nativa multiplataforma baseado em **SDL3** acoplado a uma superfície **SkiaSharp** de alta definição (HiDPI), responsável por criar a janela do sistema operacional, sincronizar propriedades reativas da `FormigaPage`, gerenciar bordas customizadas (`HideStandartMenu`), hit-test nativo/fallback de arraste e apresentar quadros renderizados.
- **Namespace:** `FormigaPresentationView.APIFormiga.WindowManager`
- **Arquivo fonte:** `APIFormiga/WindowManager/NativeWindowHost.cs`
- **Visibilidade:** `internal sealed class NativeWindowHost : IDisposable`

---

## Visão Geral (Finalidade Arquitetural)

`NativeWindowHost` é a ponte de baixo nível entre o modelo lógico do framework (`FormigaPage` + `SkiaRenderer`) e o sistema de janelas nativo do sistema operacional (Windows, Linux X11/Wayland e macOS) via **SDL3**.

Por ser uma classe **`internal`**, desenvolvedores que consomem o framework não a instanciam diretamente — ela é criada, mantida e descartada automaticamente por `FormigaApplication` (`AttachNativeHost` / `DetachNativeHost`) para toda `FormigaPage` com `IsNativeWindow == true` (janela principal, janelas secundárias com `Outside = true`, `SplashScreen` e a janela externa do `DevMode`).

Suas responsabilidades arquiteturais centrais são:
1. **Criação e sincronização da janela SDL3**: cria a janela com `SDL.WindowFlags.HighPixelDensity` (além de `Resizable`, `Borderless`, `Maximized` ou `Minimized` conforme a `FormigaPage`), ativa VSync (`SDL.SetRenderVSync(..., 1)`), habilita entrada de texto (`SDL.StartTextInput`), define tamanho mínimo e escuta os eventos internos da `FormigaPage` (`TitleChanged`, `SizeChanged`, `ResizableChanged`, `DisplayModeChanged`, `HideStandartMenuChanged`, `MinimizeRequested`).
2. **Suporte HiDPI e Back-buffer SkiaSharp**: compara o tamanho lógico (`SDL.GetWindowSize`) com o tamanho físico em pixels (`SDL.GetWindowSizeInPixels`), calcula `DpiScale` e mantém sincronizados um `SKSurface` (`SKColorType.Bgra8888`, `SKAlphaType.Premul`) e uma `SDL_Texture` (`SDL.TextureAccess.Streaming`) com formato compatível com a endianness da máquina (`ARGB8888` em little-endian, `BGRA8888` em big-endian).
3. **Janela sem barra de título padrão (`HideStandartMenu = true`)**: remove a moldura padrão do SO (`SDL.SetWindowBordered(..., false)`) e registra um callback `SDL.HitTest` (mantendo referência forte em `_hitTestDelegate` para evitar coleta pelo GC) que identifica bordas/cantos de redimensionamento e a área arrastável do `FormigaMenuBar`. Quando o gerenciador de janelas do SO não suporta `SDL_SetWindowHitTest`, disponibiliza um mecanismo completo de **arraste manual fallback** (`BeginManualDrag`, `UpdateManualDrag`, `EndManualDrag`).
4. **Apresentação de quadros (`RenderFrame`)**: monta `RenderContext`, chama `SkiaRenderer.RenderRootPage`, copia os pixels via `SKSurface.PeekPixels()` para a textura SDL3 (`SDL.UpdateTexture`) e apresenta na tela (`SDL.RenderPresent`).

---

## Construtores

### `NativeWindowHost(FormigaPage page, Func<float>? getEmbeddedTitleBarHeight = null)` (`internal` — classe `internal`)

```csharp
public NativeWindowHost(FormigaPage page, Func<float>? getEmbeddedTitleBarHeight = null)
```

- **Parâmetros:**
  - `page` (`FormigaPage`): Página nativa que será hospedada (lança `ArgumentNullException` se nulo).
  - `getEmbeddedTitleBarHeight` (`Func<float>?`, padrão `null`): Função opcional para obter dinamicamente a altura da barra de título de janelas internas (usada no hit-test para não interceptar cliques sobre filhas embarcadas). Quando `null`, assume `34f`.
- **Efeitos colaterais:**
  - Cria `SDL_Window` e `SDL_Renderer` com VSync ativado; lança `InvalidOperationException` em caso de falha SDL3.
  - Posiciona a janela caso `page.X > 0 || page.Y > 0`.
  - Inicia `SDL.StartTextInput`, aplica `MinWidth`/`MinHeight` e modo de borda/hit-test (`ApplyWindowChromeMode`).
  - Assina os eventos internos de `page` e inicializa o back-buffer SkiaSharp/SDL (`EnsureBackBuffer`).

---

## Propriedades e Eventos

| Nome | Tipo | Visibilidade / Acesso | Descrição |
| --- | --- | --- | --- |
| `Page` | `FormigaPage` | `public` (`get;`, em classe `internal`) | Página lógica associada a este host nativo. |
| `SdlWindowId` | `uint` | `public` (`get;`) | ID numérico da janela no SDL3 (`SDL.GetWindowID`), usado para rotear eventos SDL em `FormigaApplication`. |
| `SdlWindowHandle` | `IntPtr` | `internal` (`get;`) | Ponteiro nativo `SDL_Window*`, usado por diálogos nativos de arquivos (`ResolveNativeWindowHandle`). |
| `DpiScale` | `float` | `public` (`get; private set;`, padrão `1f`) | Fator de escala DPI atual (`pixelWidth / logicalWidth`) calculado em `EnsureBackBuffer()`. |
| `IsNativeHitTestActive` | `bool` | `public` (`get; private set;`) | Indica se o callback `SDL_SetWindowHitTest` foi aceito e está ativo no gerenciador de janelas atual. |
| `IsManualDragging` | `bool` | `public` (`get;`) | Indica se a janela está atualmente sendo arrastada pelo mecanismo de fallback manual. |

---

## Métodos

### `EvaluateWindowHitTest` (`internal static`)

```csharp
internal static SDL.HitTestResult EvaluateWindowHitTest(
    FormigaPage page,
    int x,
    int y,
    bool isMaximized,
    float embeddedTitleBarHeight = 34f)
```

- **Para que serve:** Avalia sem alocações qual papel uma coordenada lógica `(x, y)` exerce em uma janela nativa com `HideStandartMenu = true`:
  - Retorna `Normal` se a página estiver fechada, sem `HideStandartMenu`, com `ActiveContextMenu` aberto, se o ponto cair sobre uma janela interna embarcada, se algum `FormigaMenuBar` estiver expandido, ou se o clique atingir botões de controle da janela (`Minimizar`/`Maximizar`/`Fechar`) ou itens de topo do menu.
  - Se `page.Resizable && !isMaximized`, detecta bordas (`edge = 6`, `topEdge = 4`) e cantos (`corner = 12`) retornando `ResizeTopLeft`, `ResizeTopRight`, `ResizeBottomLeft`, `ResizeBottomRight`, `ResizeTop`, `ResizeBottom`, `ResizeLeft` ou `ResizeRight`.
  - Se o ponto estiver na área livre da barra de menu (`hitMenuBar.IsDragRegion(x, y)`), retorna `Draggable`.
- **Parâmetros:** `page` (`FormigaPage`), `x` (`int`), `y` (`int`), `isMaximized` (`bool`), `embeddedTitleBarHeight` (`float`, padrão `34f`).
- **Retorno:** `SDL.HitTestResult`.
- **Como usar (interno / testes unitários via `InternalsVisibleTo`):**

```csharp
SDL.HitTestResult hit = NativeWindowHost.EvaluateWindowHitTest(page, x: 400, y: 12, isMaximized: false);
```

---

### `SyncNativeDisplayMode`

```csharp
public void SyncNativeDisplayMode(WindowDisplayMode mode)
```

- **Para que serve:** Encaminha mudanças de estado de exibição vindas de eventos SDL (`WindowMaximized`, `WindowMinimized`) para `Page.SyncNativeDisplayMode(mode)` sem gerar loop de volta ao SO.
- **Parâmetros:** `mode` (`WindowDisplayMode`).
- **Retorno:** `void`.

---

### `SyncNativeWindowStateFromFlags`

```csharp
public void SyncNativeWindowStateFromFlags()
```

- **Para que serve:** Consulta `SDL.GetWindowFlags(_sdlWindow)` (usado em `SDL.EventType.WindowRestored`) e sincroniza `Page` para `Maximized`, `Minimized` ou `Normal`.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.

---

### `IsPointInMenuBarDragRegion`

```csharp
public bool IsPointInMenuBarDragRegion(float x, float y)
```

- **Para que serve:** Verifica se o ponto `(x, y)` pertence à região arrastável da barra de menu (`EvaluateWindowHitTest(...) == SDL.HitTestResult.Draggable`). Utilizado por `FormigaApplication` para acionar o fallback manual de arraste (ou duplo-clique para maximizar) quando `!IsNativeHitTestActive`.
- **Parâmetros:** `x` (`float`), `y` (`float`).
- **Retorno:** `bool`.

---

### `BeginManualDrag`, `UpdateManualDrag` e `EndManualDrag`

```csharp
public void BeginManualDrag()
public void UpdateManualDrag()
public void EndManualDrag()
```

- **Para que serve:** Implementam o arraste manual de janela sem borda quando o gerenciador de janelas do SO não suporta `SDL_SetWindowHitTest`:
  - `BeginManualDrag()`: registra a posição inicial da janela (`SDL.GetWindowPosition`) e do mouse global (`SDL.GetGlobalMouseState`) caso a janela não esteja maximizada.
  - `UpdateManualDrag()`: calcula o deslocamento do cursor global e move a janela com `SDL.SetWindowPosition`.
  - `EndManualDrag()`: encerra o estado `_isManualDragging = false`.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.

---

### `HandleNativeResize`

```csharp
public void HandleNativeResize()
```

- **Para que serve:** Chamado por `FormigaApplication` em resposta a `WindowResized`, `WindowPixelSizeChanged`, `WindowExposed`, `WindowMaximized` e `WindowRestored`. Lê o tamanho lógico atual do SDL3, atualiza `Page.SyncNativeSize`, recria o back-buffer SkiaSharp/SDL caso o tamanho em pixels tenha mudado (`EnsureBackBuffer`) e marca a página como suja (`Page.MarkDirty()`).
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.

---

### `GetWindowPosition`

```csharp
public (int X, int Y)? GetWindowPosition()
```

- **Para que serve:** Consulta `SDL.GetWindowPosition` e retorna a posição atual `(X, Y)` da janela nativa na tela, ou `null` se descartada ou indisponível. Usado por `FormigaApplication.ResolveDevModeWindowPosition()` para posicionar a janela `"DevMode"` ao lado da janela principal.
- **Parâmetros:** Nenhum.
- **Retorno:** `(int X, int Y)?`.

---

### `RenderFrame`

```csharp
public void RenderFrame(
    SkiaRenderer renderer,
    ThemeManager.ThemeManager themeManager,
    DevModeManager? devModeManager = null,
    InputState? inputState = null)
```

- **Para que serve:** Executa o pipeline completo de renderização de um quadro:
  1. Garante que `_skSurface` e `_sdlTexture` correspondem à resolução física atual (`EnsureBackBuffer`).
  2. Monta `RenderContext` com `Canvas`, `Theme`, `DpiScale`, dimensões lógicas, estado do `DevMode` e fantasma de Drag and Drop (`DraggingCard`, `DragPointer`, dimensões do ghost).
  3. Invoca `renderer.RenderRootPage(Page, ctx)` e `_skSurface.Canvas.Flush()`.
  4. Copia os pixels diretamente via `_skSurface.PeekPixels()` para `_sdlTexture` (`SDL.UpdateTexture`).
  5. Limpa o renderizador SDL, desenha a textura e chama `SDL.RenderPresent(_sdlRenderer)`.
  6. Limpa `Page.IsDirty = false`.
- **Parâmetros:**
  - `renderer` (`SkiaRenderer`): Renderizador SkiaSharp.
  - `themeManager` (`ThemeManager`): Gerenciador de temas atual.
  - `devModeManager` (`DevModeManager?`, padrão `null`): Estado de realce/seleção do Modo Desenvolvimento.
  - `inputState` (`InputState?`, padrão `null`): Estado de entrada (ex.: card sendo arrastado).
- **Retorno:** `void`.

---

### `Dispose`

```csharp
public void Dispose()
```

- **Para que serve:** Libera todos os recursos gerenciados e nativos de forma idempotente: desassina todos os eventos internos de `Page`, remove o callback `SDL_SetWindowHitTest` se ativo, descarta `_skSurface` e destrói `_sdlTexture`, `_sdlRenderer` e `_sdlWindow` no SDL3.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.

---

## Exemplo Completo (Uso Indireto via `FormigaAPI` / `FormigaApplication`)

Como `NativeWindowHost` é `internal`, aplicações finais interagem com ele indiretamente por meio de `FormigaAPI` e `FormigaPage`:

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.WindowManager;

// Ativando HideStandartMenu, o NativeWindowHost remove a moldura nativa do SO
// e habilita hit-test nativo (ou fallback manual) para arrastar e redimensionar a janela.
var config = new FormigaAppConfig
{
    HideStandartMenu = true
};

FormigaAPI.Run(api =>
{
    var mainPage = api.CreatePage(new PageOptions
    {
        Title = "Janela Nativa Sem Moldura",
        Width = 920,
        Height = 560,
        Resizable = true,
        MinWidth = 480,
        MinHeight = 320
    });

    // A barra de menu recebe automaticamente os botões Minimizar, Maximizar e Fechar
    // e sua área livre vira a região arrastável avaliada por NativeWindowHost.EvaluateWindowHitTest.
    api.CreateMenuBar(mainPage, new MenuBarOptions
    {
        Items =
        {
            new MenuBarTopItem
            {
                Label = "Janela",
                Items =
                {
                    new MenuBarOptionItem
                    {
                        Label = "Alternar Moldura Nativa",
                        OnClick = () => mainPage.HideStandartMenu = !mainPage.HideStandartMenu
                    },
                    new MenuBarOptionItem
                    {
                        Label = "Sair",
                        OnClick = () => api.StopApp()
                    }
                }
            }
        }
    });

    api.CreateText(mainPage, "Arraste pela área livre da barra superior ou redimensione pelas bordas.", x: 24, y: 64, width: 700);
}, config);
```
