# RenderContext

- **Finalidade:** Encapsula todos os dados de contexto necessários ao `SkiaRenderer` para desenhar um único quadro (frame) de uma janela.
- **Namespace:** `FormigaPresentationView.APIFormiga.Rendering`
- **Arquivo fonte:** `APIFormiga\Rendering\RenderContext.cs`
- **Herança / Interfaces:** `public sealed class RenderContext`

---

## Visão Geral

`RenderContext` é um objeto imutável por quadro (`init`-only) passado ao método `SkiaRenderer.RenderRootPage`. Ele reúne o alvo de desenho do SkiaSharp (`SKCanvas`), o tema visual ativo (`FormigaTheme` e `ThemeManager`), informações de escala DPI e dimensões lógicas da viewport, além dos estados transitórios de interação visual do **DevMode** e de operações de **Drag and Drop**.

Utilize `RenderContext` sempre que invocar `SkiaRenderer.RenderRootPage` manualmente (por exemplo, para renderização off-screen, exportação de imagens ou testes de renderização) ou ao integrar um host de janela customizado.

---

## Construtores

`RenderContext` utiliza o construtor padrão sem parâmetros combinado com inicializadores de objeto (`required` + `init`):

```csharp
public RenderContext()
```

- **Para que serve:** Instancia o contexto exigindo o preenchimento obrigatório das propriedades marcadas com `required` (`Canvas`, `Theme` e `ThemeManager`).
- **Como usar:**

```csharp
var context = new RenderContext
{
    Canvas = surface.Canvas,
    Theme = themeManager.CurrentTheme,
    ThemeManager = themeManager,
    DpiScale = 1.25f,
    LogicalWidth = 1024,
    LogicalHeight = 768
};
```

---

## Propriedades e Eventos

| Nome | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `Canvas` | `SKCanvas` | Obrigatório (`required`, `get; init;`) | Superfície de desenho 2D do SkiaSharp na qual o quadro será renderizado. |
| `Theme` | `FormigaTheme` | Obrigatório (`required`, `get; init;`) | Tema ativo utilizado para resolver cores, tipografia, sombras, bordas e estilo de janela. |
| `ThemeManager` | `ThemeManager` | Obrigatório (`required`, `get; init;`) | Gerenciador de temas usado pelo renderizador para consultar estilos individuais por componente (`GetViewStyle(view)`). |
| `DpiScale` | `float` | `1f` (`get; init;`) | Fator de escala DPI da janela (ex.: `1.0f`, `1.25f`, `2.0f`). Quando difere de `1f`, o `SkiaRenderer` aplica `canvas.Scale(DpiScale)`. |
| `LogicalWidth` | `int` | `0` (`get; init;`) | Largura lógica da janela em pixels independentes de DPI; utilizada para limitar posicionamento de tooltips e etiquetas do DevMode. |
| `LogicalHeight` | `int` | `0` (`get; init;`) | Altura lógica da janela em pixels independentes de DPI. |
| `DevModeEnabled` | `bool` | `false` (`get; init;`) | Indica se o Modo Desenvolvimento está ativo neste quadro, habilitando overlays azuis, alças de canto e etiquetas `X/Y`. |
| `DevDraggingView` | `FormigaView?` | `null` (`get; init;`) | Componente atualmente sendo arrastado no DevMode, recebendo destaque visual intensificado. |
| `DevSelectedView` | `FormigaView?` | `null` (`get; init;`) | Componente atualmente selecionado no DevMode, mantendo o contorno azul de seleção. |
| `DraggingCard` | `CardItem?` | `null` (`get; init;`) | Card atualmente sendo arrastado em uma operação de Drag and Drop de `FormigaCardList`. |
| `DraggingItemView` | `FormigaView?` | `null` (`get; init;`) | Componente genérico sendo arrastado em uma operação de Drag and Drop quando não há um `CardItem` explícito. |
| `DragPointer` | `PointF` | `default` (`(0, 0)`) (`get; init;`) | Posição atual do ponteiro do mouse usada para centralizar o desenho do card fantasma flutuante. |
| `DragGhostWidth` | `float` | `220f` (`get; init;`) | Largura sugerida do card fantasma durante o arraste (limitada pelo renderizador entre `140f` e `320f`). |
| `DragGhostHeight` | `float` | `54f` (`get; init;`) | Altura sugerida do card fantasma durante o arraste (limitada pelo renderizador entre `40f` e `84f`). |

`RenderContext` não possui eventos.

---

## Métodos

`RenderContext` é uma classe de transferência de estado (DTO de quadro) e não declara métodos próprios além dos herdados de `object`.

---

## Exemplo Completo

Exemplo criando um `RenderContext` completo com suporte a DPI, DevMode e estado de arraste para renderizar uma página com `SkiaRenderer`:

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.Rendering;
using FormigaPresentationView.APIFormiga.WindowManager;
using SkiaSharp;

using var api = new FormigaAPI();
api.DevMode = true;

FormigaPage page = api.CreatePage("Exemplo RenderContext", 800, 500);
var button = api.CreateButton(page, "Botão Inspecionado", x: 40, y: 40, width: 200, height: 44);
api.Application.WindowManager.RecalculateLayout(page);

float dpiScale = 2f;
int pixelW = (int)(page.Width * dpiScale);
int pixelH = (int)(page.Height * dpiScale);

using SKSurface surface = SKSurface.Create(new SKImageInfo(pixelW, pixelH));

var context = new RenderContext
{
    Canvas = surface.Canvas,
    Theme = api.Application.ThemeManager.CurrentTheme,
    ThemeManager = api.Application.ThemeManager,
    DpiScale = dpiScale,
    LogicalWidth = page.Width,
    LogicalHeight = page.Height,
    DevModeEnabled = api.Application.DevModeManager.IsEnabled,
    DevSelectedView = button,
    DevDraggingView = api.Application.DevModeManager.ActiveDragView,
    DragPointer = new PointF(200f, 150f),
    DragGhostWidth = 240f,
    DragGhostHeight = 56f
};

api.Application.Renderer.RenderRootPage(page, context);
```
