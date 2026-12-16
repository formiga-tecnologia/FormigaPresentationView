# SkiaRenderer

- **Finalidade:** Renderização vetorial 2D multiplataforma baseada em SkiaSharp para janelas principais, janelas internas (MDI), sobreposições, animações visuais, modo desenvolvimento, componentes de interface e gráficos interativos.
- **Namespace:** `FormigaPresentationView.APIFormiga.Rendering`
- **Arquivos fonte:**
  - `APIFormiga\Rendering\SkiaRenderer.cs` (núcleo, janelas, transformações, DevMode, painel, botão, texto, cache de fontes e descarte)
  - `APIFormiga\Rendering\SkiaRenderer.Components.cs` (sobreposições, barras de rolagem, menus, toolbar, inputs, slider, richbox, imagem, card list, file picker, drag ghost e biblioteca de ícones vetoriais)
  - `APIFormiga\Rendering\SkiaRenderer.NewComponents.cs` (lista, sidebar, tab group e table view)
  - `APIFormiga\Rendering\SkiaRenderer.ExtendedComponents.cs` (progress bar, date/time picker, toasts, tree view e web browser)
  - `APIFormiga\Rendering\SkiaRenderer.Charts.cs` (gráficos de barras, pizza, linhas, dispersão, tooltips, filtro de gráfico e extensão `SkColorExtensions`)
- **Herança / Interfaces:** `public sealed partial class SkiaRenderer : IDisposable`

---

## Visão Geral

`SkiaRenderer` é o motor de renderização 2D do **FormigaPresentationView**, construído sobre **SkiaSharp** (`SKCanvas`, `SKPaint`, `SKFont`, `SKShader`, `SKImageFilter`, `SKPath`). Ele foi dividido em cinco arquivos `partial` para organizar o desenho de janelas, componentes padrão, componentes de navegação/dados, componentes estendidos e gráficos analíticos.

Durante o loop principal de `FormigaApplication`, cada janela nativa (`NativeWindowHost`) cria um `RenderContext` e chama `SkiaRenderer.RenderRootPage(rootPage, context)`.

### Arquitetura do Pipeline de Renderização

Ao renderizar uma janela raiz em `RenderRootPage`, o `SkiaRenderer` segue uma ordem Z determinística:

1. **Escala DPI:** aplica `canvas.Scale(context.DpiScale)` quando o fator DPI difere de `1.0`.
2. **Fundo da janela principal:** desenha cor sólida ou gradiente vertical (`DrawPageBackground`), respeitando `page.BackgroundColor`, `page.Style` ou o gradiente do tema atual.
3. **Árvore de componentes da página raiz:** percorre `rootPage.Views` (ignorando views descartadas ou invisíveis), aplicando transformações (`RenderOffsetX`, `RenderOffsetY`, `Scale`, `RotationDegrees`) e camadas de opacidade (`SaveLayer`) via `DrawView`. Quando `context.DevModeEnabled` está ativo (e não é a janela de ferramentas DevMode), desenha o destaque azul e a etiqueta `X/Y` com `DrawDevModeOverlay`.
4. **Sobreposições da página (`DrawPageOverlays`):** renderiza acima dos demais componentes:
   - Dropdowns abertos de `FormigaComboBox` e popups de `FormigaDateTimePicker`;
   - Dropdowns expandidos de `FormigaMenuBar`;
   - Tooltips em hover de `FormigaToolBar`.
5. **Janelas secundárias internas (MDI):** percorre `rootPage.ChildPages` onde `IsEmbeddedChild && !IsClosed` e desenha recursivamente com `DrawEmbeddedWindow` (incluindo backdrop escuro opcional `DimParentBackdrop`, animação de entrada com `AnimationEngine.EaseOutCubic`, sombra projetada, cantos arredondados, barra de título nos estilos `Minimal` ou `Classic`, conteúdo interno, sobreposições, sub-janelas aninhadas e alça de redimensionamento).
6. **Menu de contexto flutuante:** se `rootPage.ActiveContextMenu` estiver aberto, desenha-o no topo (`DrawContextMenu`).
7. **Fantasma de Drag and Drop:** se `context.DraggingCard` ou `context.DraggingItemView` não for nulo, desenha o card flutuante seguindo `context.DragPointer` (`DrawDragGhost`).
8. **Destaque de arraste de arquivos externos:** quando `rootPage.IsFileDragHovering` é `true`, desenha a borda tracejada ao redor da janela (`DrawPageFileDropHighlight`).
9. **Notificações Toast:** se `rootPage.ActiveToasts.Count > 0`, renderiza os toasts agrupados por `ToastPosition` com fade de opacidade e barra de tempo restante (`DrawToasts`).
10. **Borda externa para janelas sem moldura:** se `rootPage.IsNativeWindow && rootPage.HideStandartMenu && rootPage.DisplayMode != WindowDisplayMode.Maximized`, desenha uma borda sutil de `1px`.

---

## Organização da Partial Class (Renderizadores Especializados)

| Arquivo Partial | Componentes e Recursos Renderizados |
| --- | --- |
| `SkiaRenderer.cs` | Pipeline raiz (`RenderRootPage`), chrome de janelas internas (`GetChromeButtonRects`, `DrawEmbeddedWindow`, `DrawEmbeddedTitleBar`), transformações e opacidade (`DrawView`), overlay do DevMode (`DrawDevModeOverlay`), `FormigaPanel`, `FormigaButton`, `FormigaText`, cache de `SKTypeface` (`CreateFont`), utilitários de cor (`Lighten`/`Darken`) e `Dispose`. |
| `SkiaRenderer.Components.cs` | `DrawPageOverlays`, barras de rolagem de painel, `FormigaMenuBar` (incluindo botões de controle da janela quando `HasWindowControls` está ativo e dropdowns), `FormigaContextMenu`, `FormigaToolBar` + tooltips, `FormigaCheckBox`, `FormigaRadioButton`, `FormigaComboBox` + dropdown, `FormigaInput` (texto, seleção, cursor, senha com olho, stepper numérico, ícone de data), `FormigaSlider`, `FormigaRichBox` (quebra de linha, seleção multilinha, scrollbar), `FormigaImage` (modos `Contain`, `Cover`, `Stretch`, `None`, rotação e placeholder), `FormigaCardList` (drag-and-drop, indicador de inserção), `FormigaFilePicker`, `DrawDragGhost`, `DrawPageFileDropHighlight` e `DrawVectorIcon` (23+ ícones vetoriais embutidos: `new`, `open`, `save`, `controls`/`settings`, `theme`, `refresh`/`reset`, `zoom-in`, `zoom-out`, `image`, `info`, `check`, `trash`, `copy`, `eye`, `eye-off`, `calendar`, `upload`, `file`, `list`, `sidebar`, `tabs`, `table`). |
| `SkiaRenderer.NewComponents.cs` | `FormigaList` (seleção simples/múltipla, ícones, subtítulos, badges, zebrado), `FormigaSideBar` (modos `Left`, `Right`, `Floating`, recolhível, controles de fixação no cabeçalho e views filhas), `FormigaTabGroup` (guias horizontais/verticais, botão fechar, badge e painel de conteúdo ativo) e `FormigaTableView` (cabeçalhos ordenáveis com indicadores `▲`/`▼`, células estilizadas por coluna/linha/célula, linhas de grade horizontais/verticais configuráveis e scrollbars X/Y). |
| `SkiaRenderer.ExtendedComponents.cs` | `FormigaProgressBar` (gradiente, listras animadas, percentual e rótulo), `FormigaDateTimePicker` (campo + calendário popup de 42 células, seletor de hora/minuto e botões Hoje/OK), `FormigaToast` (agrupamento por posição, faixa lateral de tipo, timer bar, fade/slide), `FormigaTreeView` (hierarquia indentada, linhas conectoras, chevron expansível, ícones e badges) e `FormigaWebBrowser` (barra de navegação, caixa de URL, renderização de blocos HTML/CSS `Heading1..3`, parágrafos, listas, citações, blocos de código, links clicáveis, divisores, imagens em cache e barra de status). |
| `SkiaRenderer.Charts.cs` | `FormigaChart` nos modos `ChartType.Bar` (barras com gradiente vertical), `ChartType.Pie` (fatias com efeito explode ao selecionar/hover e legenda lateral), `ChartType.Line` (séries múltiplas com área translúcida e nós circulares) e `ChartType.Scatter` (dispersão X/Y colorida por categoria), tooltips flutuantes (`DrawChartTooltip`), grade cartesiana e eixos, além de `FormigaChartFilter` (chips de categoria, botão "Todos", controle de valor mínimo `Mín` e botão "Limpar"). |

---

## Tipos Auxiliares

### `SkColorExtensions` (`internal static`)

Definida em `APIFormiga\Rendering\SkiaRenderer.Charts.cs`, provê conversão de `SKColor` do SkiaSharp para `FormigaColor`.

| Método | Visibilidade | Assinatura | Descrição |
| --- | --- | --- | --- |
| `ToFormigaColor` | `internal` (classe `internal static`, método `public static`) | `public static FormigaColor ToFormigaColor(this SKColor c)` | Converte um `SKColor` (`Red`, `Green`, `Blue`, `Alpha`) em uma instância equivalente de `FormigaColor`. |

---

## Construtores

`SkiaRenderer` utiliza o construtor padrão sem parâmetros gerado pelo compilador:

```csharp
public SkiaRenderer()
```

- **Para que serve:** Cria uma instância do renderizador com o cache interno de fontes (`_typefaceCache`) inicialmente vazio.
- **Como usar:**

```csharp
using var renderer = new SkiaRenderer();
```

---

## Propriedades e Eventos

`SkiaRenderer` não expõe propriedades ou eventos públicos. Seu estado interno é composto exclusivamente pelo cache de tipografias `Dictionary<(string Family, bool Bold), SKTypeface>` gerenciado automaticamente e liberado em `Dispose()`.

---

## Métodos

### RenderRootPage

```csharp
public void RenderRootPage(FormigaPage rootPage, RenderContext context)
```

- **Para que serve:** Renderiza uma janela nativa raiz completa no `SKCanvas` fornecido em `context`, incluindo fundo, componentes, overlays (dropdowns/tooltips), janelas internas (MDI) em ordem Z, menu de contexto ativo, fantasma de arraste (Drag and Drop), indicador de arraste de arquivos externos, notificações toast e borda externa de janelas sem moldura. Caso `rootPage.IsClosed` seja `true`, retorna imediatamente sem desenhar.
- **Parâmetros:**
  - `rootPage` (`FormigaPage`): página raiz a ser renderizada.
  - `context` (`RenderContext`): contexto contendo o `SKCanvas`, tema atual, `ThemeManager`, escala DPI, dimensões lógicas e estados de DevMode / Drag and Drop.
- **Retorno:** `void`.
- **Como usar:**

```csharp
using var surface = SKSurface.Create(new SKImageInfo(800, 600));
var context = new RenderContext
{
    Canvas = surface.Canvas,
    Theme = api.Application.ThemeManager.CurrentTheme,
    ThemeManager = api.Application.ThemeManager,
    DpiScale = 1f,
    LogicalWidth = page.Width,
    LogicalHeight = page.Height,
    DevModeEnabled = api.DevMode
};

api.Application.Renderer.RenderRootPage(page, context);
```

---

### GetChromeButtonRects

```csharp
public static (RectF CloseRect, RectF MinimizeRect, RectF MaximizeRect) GetChromeButtonRects(
    FormigaPage embeddedPage,
    FormigaTheme theme)
```

- **Para que serve:** Calcula as áreas clicáveis (`RectF`) dos três botões da barra de título de uma janela interna (MDI): **Fechar**, **Minimizar** e **Maximizar**. Utilizado tanto pelo próprio `SkiaRenderer` ao desenhar a barra de título quanto pelo `InputManager` para hit-testing de cliques na barra de título.
  - No estilo `WindowChromeStyle.Minimal`: posiciona três botões circulares (estilo semáforo, `12×12`) à esquerda da barra de título.
  - No estilo `WindowChromeStyle.Classic`: posiciona três botões retangulares (`28×20`) à direita da barra de título (Fechar na extremidade direita, seguido por Maximizar e Minimizar).
- **Parâmetros:**
  - `embeddedPage` (`FormigaPage`): janela interna embarcada (`IsEmbeddedChild == true`).
  - `theme` (`FormigaTheme`): tema ativo, usado para obter `TitleBarHeight` e `ChromeStyle`.
- **Retorno:** Tupla `(RectF CloseRect, RectF MinimizeRect, RectF MaximizeRect)` com os retângulos em coordenadas lógicas da janela pai.
- **Como usar:**

```csharp
FormigaTheme theme = api.Application.ThemeManager.CurrentTheme;
var (closeRect, minimizeRect, maximizeRect) = SkiaRenderer.GetChromeButtonRects(childPage, theme);

if (closeRect.Contains(mousePoint))
{
    api.DeletePage(childPage);
}
```

---

### Dispose

```csharp
public void Dispose()
```

- **Para que serve:** Libera todos os objetos nativos `SKTypeface` armazenados no cache interno `_typefaceCache` e limpa o dicionário, evitando vazamentos de memória nativa ao encerrar a aplicação ou descartar um renderizador manual.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**

```csharp
using var renderer = new SkiaRenderer();
// ... chamadas a RenderRootPage ...
// Dispose() é chamado automaticamente ao sair do escopo using.
```

---

## Exemplo Completo

Exemplo demonstrando a renderização off-screen de uma `FormigaPage` para um arquivo PNG usando `SkiaRenderer` e `RenderContext` diretamente (útil para exportação de snapshots, geração de relatórios visuais ou testes automatizados de renderização):

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Rendering;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;
using SkiaSharp;

using var api = new FormigaAPI();
api.ThemeApp(ThemePreset.Dark);

FormigaPage page = api.CreatePage("Snapshot", width: 640, height: 360);
api.CreateText(page, "Relatório Renderizado via SkiaRenderer", x: 24, y: 24, fontSize: 20, bold: true);
api.CreateButton(page, "Ação Principal", x: 24, y: 80, width: 180, height: 42);

// Garante que o layout esteja calculado antes de renderizar off-screen
api.Application.WindowManager.RecalculateLayout(page);

var info = new SKImageInfo(page.Width, page.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
using SKSurface surface = SKSurface.Create(info);

var renderContext = new RenderContext
{
    Canvas = surface.Canvas,
    Theme = api.Application.ThemeManager.CurrentTheme,
    ThemeManager = api.Application.ThemeManager,
    DpiScale = 1f,
    LogicalWidth = page.Width,
    LogicalHeight = page.Height,
    DevModeEnabled = false
};

api.Application.Renderer.RenderRootPage(page, renderContext);

using SKImage snapshot = surface.Snapshot();
using SKData pngData = snapshot.Encode(SKEncodedImageFormat.Png, 100);
using FileStream fs = File.OpenWrite("snapshot.png");
pngData.SaveTo(fs);
```
