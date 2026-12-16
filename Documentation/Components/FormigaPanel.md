# FormigaPanel

- **Finalidade**: Contêiner visual e painel decorativo/rolável com suporte a hospedagem de componentes filhos, recorte (clipping), `OverflowX` e `OverflowY` e barras de rolagem interativas.
- **Namespace**: `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte**: `APIFormiga/Components/FormigaPanel.cs`
- **Herança / Interfaces**: `public sealed class FormigaPanel : FormigaView` (herda `IDisposable`)

---

## Visão Geral

`FormigaPanel` atua tanto como um cartão decorativo (com fundo, borda e cantos arredondados) quanto como um contêiner hierárquico completo capaz de hospedar outros componentes (`FormigaView`), inclusive painéis aninhados.

Quando configurado com `OverflowMode.Auto`, `OverflowMode.Scroll` ou `OverflowMode.Hidden`, o painel recorta automaticamente o conteúdo filho à sua área visível (`ClipsContent`), calcula as métricas de conteúdo (`ContentWidth`, `ContentHeight`, `MaxScrollX`, `MaxScrollY`) e exibe barras de rolagem horizontal e/ou vertical arrastáveis e responsivas à roda do mouse.

---

## Tipos Auxiliares / Opções / Enums

### OverflowMode

Enum que define como o conteúdo que excede as dimensões do painel é tratado nos eixos X e Y.

| Valor | Descrição |
| :--- | :--- |
| `Visible` | Conteúdo permanece visível mesmo fora dos limites do painel, sem recorte e sem barras de rolagem. |
| `Hidden` | Conteúdo é recortado aos limites do painel, sem exibir barras de rolagem. |
| `Auto` | Recorta o conteúdo e exibe a barra de rolagem automaticamente apenas quando o conteúdo excede a área visível. |
| `Scroll` | Recorta o conteúdo e exibe sempre a barra de rolagem correspondente. |

### PanelOptions

Opções avançadas usadas no construtor `FormigaPanel(PanelOptions)` e em `FormigaAPI.CreatePanel(page, options, parentPanel)`.

| Propriedade | Tipo | Valor Padrão | Descrição |
| :--- | :--- | :--- | :--- |
| `X` | `float` | `0f` | Posição horizontal (`Layout.X`). |
| `Y` | `float` | `0f` | Posição vertical (`Layout.Y`). |
| `Width` | `float` | `320f` | Largura do painel (`Layout.Width`). |
| `Height` | `float` | `180f` | Altura do painel (`Layout.Height`). |
| `HorizontalAlignment` | `HorizontalAlignment` | `HorizontalAlignment.Left` | Alinhamento horizontal no contêiner pai. |
| `VerticalAlignment` | `VerticalAlignment` | `VerticalAlignment.Top` | Alinhamento vertical no contêiner pai. |
| `Margin` | `Thickness` | `Thickness.Zero` | Margem externa do painel. |
| `Padding` | `Thickness` | `new Thickness(10f)` | Espaçamento interno aplicado aos filhos. |
| `BackgroundColor` | `FormigaColor?` | `null` | Cor de fundo do painel (usa o tema quando `null`). |
| `BorderColor` | `FormigaColor?` | `null` | Cor da borda do painel (usa o tema quando `null`). |
| `CornerRadius` | `float?` | `null` | Raio de arredondamento dos cantos. |
| `Opacity` | `float` | `1f` | Opacidade do painel (`0f` a `1f`). |
| `OverflowX` | `OverflowMode` | `OverflowMode.Visible` | Comportamento de overflow no eixo horizontal. |
| `OverflowY` | `OverflowMode` | `OverflowMode.Visible` | Comportamento de overflow no eixo vertical. |
| `ContentWidth` | `float?` | `null` | Largura explícita do conteúdo interno (opcional; calculada pelos filhos se nula). |
| `ContentHeight` | `float?` | `null` | Altura explícita do conteúdo interno (opcional; calculada pelos filhos se nula). |
| `MinContentWidth` | `float?` | `null` | Largura mínima virtual usada ao distribuir filhos percentuais. |
| `MinContentHeight` | `float?` | `null` | Altura mínima virtual usada ao distribuir filhos percentuais. |
| `ScrollbarThickness` | `float` | `12f` | Espessura das barras de rolagem em pixels lógicos (limitada entre `8f` e `24f`). |

---

## Construtores

### FormigaPanel(float x = 0, float y = 0, float width = 260, float height = 160)

```csharp
public FormigaPanel(float x = 0, float y = 0, float width = 260, float height = 160)
```

- **Parâmetros**:
  - `x`, `y` (`float`): coordenadas iniciais do painel (padrão `0`).
  - `width` (`float`): largura inicial (padrão `260`).
  - `height` (`float`): altura inicial (padrão `160`).
- **Explicação**: Cria um painel básico com `Layout.Padding = new Thickness(10f)` e overflow `Visible`.

### FormigaPanel(PanelOptions options)

```csharp
public FormigaPanel(PanelOptions options)
```

- **Parâmetros**:
  - `options` (`PanelOptions`): objeto obrigatório com todas as opções de layout, estilo, overflow e scrollbars. Lança `ArgumentNullException` se for `null`.
- **Explicação**: Configura layout, cores, opacidade, modos de overflow, dimensões explícitas/mínimas de conteúdo e espessura das barras de rolagem (`Math.Clamp(options.ScrollbarThickness, 8f, 24f)`).
- **Como usar**:

```csharp
// Via FormigaAPI com PanelOptions
var scrollPanel = api.CreatePanel(page, new PanelOptions
{
    X = 20,
    Y = 20,
    Width = 400,
    Height = 250,
    OverflowY = OverflowMode.Auto,
    OverflowX = OverflowMode.Hidden,
    CornerRadius = 10f
});

// Instanciação direta
var subPanel = new FormigaPanel(x: 10, y: 10, width: 340, height: 120);
api.AddToPanel(scrollPanel, subPanel);
```

---

## Propriedades e Eventos

### Propriedades

Além das propriedades herdadas de [`FormigaView`](./FormigaView.md), `FormigaPanel` expõe:

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `BackgroundColor` | `FormigaColor?` | `null` (`get; set`) | Cor de fundo do painel. Chama `Invalidate()`. |
| `BorderColor` | `FormigaColor?` | `null` (`get; set`) | Cor da borda do painel. Chama `Invalidate()`. |
| `CornerRadius` | `float?` | `null` (`get; set`) | Raio dos cantos arredondados. Chama `Invalidate()`. |
| `OverflowX` | `OverflowMode` | `OverflowMode.Visible` (`get; set`) | Modo de overflow horizontal. Recalcula métricas de scroll e chama `Invalidate()`. |
| `OverflowY` | `OverflowMode` | `OverflowMode.Visible` (`get; set`) | Modo de overflow vertical. Recalcula métricas de scroll e chama `Invalidate()`. |
| `ScrollbarThickness` | `float` | `12f` (`get; set`) | Espessura das barras de rolagem, limitada entre `8f` e `24f`. Atualiza métricas e invalida. |
| `ExplicitContentWidth` | `float?` | `null` (`get; set`) | Largura explícita do conteúdo interno; quando `null`, é calculada pelos filhos. |
| `ExplicitContentHeight` | `float?` | `null` (`get; set`) | Altura explícita do conteúdo interno; quando `null`, é calculada pelos filhos. |
| `MinContentWidth` | `float?` | `null` (`get; set`) | Largura mínima virtual usada na distribuição de filhos percentuais. |
| `MinContentHeight` | `float?` | `null` (`get; set`) | Altura mínima virtual usada na distribuição de filhos percentuais. |
| `ContentWidth` | `float` | `0f` (`get; private set`) | Largura total calculada do conteúdo interno. |
| `ContentHeight` | `float` | `0f` (`get; private set`) | Altura total calculada do conteúdo interno. |
| `ScrollX` | `float` | `0f` (`get; set`) | Deslocamento horizontal atual da rolagem, limitado entre `0f` e `MaxScrollX`. |
| `ScrollY` | `float` | `0f` (`get; set`) | Deslocamento vertical atual da rolagem, limitado entre `0f` e `MaxScrollY`. |
| `MaxScrollX` | `float` | `0f` (`get; private set`) | Limite máximo de rolagem horizontal. |
| `MaxScrollY` | `float` | `0f` (`get; private set`) | Limite máximo de rolagem vertical. |
| `HasHorizontalScrollbar` | `bool` | `false` (`get; private set`) | Indica se a barra de rolagem horizontal está visível no momento. |
| `HasVerticalScrollbar` | `bool` | `false` (`get; private set`) | Indica se a barra de rolagem vertical está visível no momento. |
| `ClipsContent` | `bool` | `false` (`get`) | Retorna `true` quando `OverflowX != Visible` ou `OverflowY != Visible`. |
| `IsVerticalScrollbarHovered` | `bool` | `false` (`get; internal set`) | Indica se o ponteiro está sobre a barra vertical. |
| `IsHorizontalScrollbarHovered` | `bool` | `false` (`get; internal set`) | Indica se o ponteiro está sobre a barra horizontal. |
| `Children` | `IReadOnlyList<FormigaView>` | Lista vazia (`get`) | Coleção somente leitura de componentes filhos hospedados no painel. |

### Eventos

Utiliza os eventos herdados de `FormigaView` (como `OnClick`, `OnHover`, `OnDrop`, `OnFileDrop`).

---

## Métodos

### AddChild

```csharp
public void AddChild(FormigaView child)
```

- **Para que serve**: Adiciona um componente filho ao painel. Se o componente já pertencia diretamente à página (`OwnerPage`) ou a outro `FormigaPanel`, ele é removido do antigo contêiner e movido para este painel. Marca `OwnerPage.NeedsLayout = true` e chama `Invalidate()`. Ignora se o painel ou filho estiver descartado ou se `child` for o próprio painel.
- **Parâmetros**:
  - `child` (`FormigaView`): componente filho a ser hospedado. Lança `ArgumentNullException` se `null`.
- **Retorno**: `void`.
- **Como usar**:

```csharp
var label = new FormigaText(new TextOptions { Text = "Item 1", X = 10, Y = 10 });
panel.AddChild(label);

// Ou via FormigaAPI (recalcula layout e notifica DevMode automaticamente):
api.AddToPanel(panel, new FormigaButton(new ButtonOptions { Text = "Ação", X = 10, Y = 45 }));
```

---

### RemoveChild

```csharp
public bool RemoveChild(FormigaView child)
```

- **Para que serve**: Remove um componente filho específico do painel, limpa `child.ParentPanel = null`, marca a página para recálculo de layout e invalida a renderização.
- **Parâmetros**:
  - `child` (`FormigaView`): componente a remover.
- **Retorno**: `bool` — `true` se o componente estava presente e foi removido; caso contrário, `false`.
- **Como usar**:

```csharp
bool removido = panel.RemoveChild(botaoAntigo);
```

---

### ClearChildren

```csharp
public void ClearChildren()
```

- **Para que serve**: Remove todos os filhos da coleção do painel, define `ParentPanel = null` em cada um deles, recalcula as métricas de rolagem (`UpdateScrollMetrics()`) e chama `Invalidate()`. Não chama `Dispose()` nos filhos removidos.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
panel.ClearChildren();
```

---

### GetViewportRect

```csharp
public RectF GetViewportRect()
```

- **Para que serve**: Retorna o retângulo da área visível interna do painel, descontando a espessura (`ScrollbarThickness`) das barras de rolagem que estiverem ativas.
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF` com a área de visualização efetiva do conteúdo.
- **Como usar**:

```csharp
RectF viewport = panel.GetViewportRect();
Console.WriteLine($"Área útil do painel: {viewport.Width}x{viewport.Height}");
```

---

### GetVerticalScrollbarTrackRect

```csharp
public RectF GetVerticalScrollbarTrackRect()
```

- **Para que serve**: Retorna o retângulo da trilha da barra de rolagem vertical em coordenadas de tela. Se `HasVerticalScrollbar` for `false`, retorna `new RectF(0, 0, 0, 0)`.
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF` representando a trilha vertical.
- **Como usar**:

```csharp
RectF trilhaV = panel.GetVerticalScrollbarTrackRect();
```

---

### GetVerticalScrollbarThumbRect

```csharp
public RectF GetVerticalScrollbarThumbRect()
```

- **Para que serve**: Calcula o retângulo do polegar (thumb) arrastável da barra de rolagem vertical, proporcional à razão `viewportH / contentH` (altura mínima de `24f`) e posicionado conforme `ScrollY / MaxScrollY`. Retorna `RectF(0, 0, 0, 0)` se a barra vertical não estiver visível.
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF` representando o thumb vertical.
- **Como usar**:

```csharp
RectF thumbV = panel.GetVerticalScrollbarThumbRect();
```

---

### GetHorizontalScrollbarTrackRect

```csharp
public RectF GetHorizontalScrollbarTrackRect()
```

- **Para que serve**: Retorna o retângulo da trilha da barra de rolagem horizontal em coordenadas de tela, descontando a barra vertical caso ambas estejam ativas. Retorna `RectF(0, 0, 0, 0)` se `HasHorizontalScrollbar` for `false`.
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF` representando a trilha horizontal.
- **Como usar**:

```csharp
RectF trilhaH = panel.GetHorizontalScrollbarTrackRect();
```

---

### GetHorizontalScrollbarThumbRect

```csharp
public RectF GetHorizontalScrollbarThumbRect()
```

- **Para que serve**: Calcula o retângulo do thumb arrastável da barra de rolagem horizontal, proporcional à razão `viewportW / contentW` (largura mínima de `24f`) e posicionado conforme `ScrollX / MaxScrollX`. Retorna `RectF(0, 0, 0, 0)` se a barra horizontal não estiver visível.
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF` representando o thumb horizontal.
- **Como usar**:

```csharp
RectF thumbH = panel.GetHorizontalScrollbarThumbRect();
```

---

### ScrollBy

```csharp
public void ScrollBy(float deltaX, float deltaY)
```

- **Para que serve**: Desloca a rolagem horizontal e/ou vertical do painel pelos incrementos informados, respeitando os limites `[0, MaxScrollX]` e `[0, MaxScrollY]`. Invalida a renderização somente se houver alteração efetiva (`> 0.01f`).
- **Parâmetros**:
  - `deltaX` (`float`): deslocamento horizontal em pixels lógicos (positivo rola para a direita).
  - `deltaY` (`float`): deslocamento vertical em pixels lógicos (positivo rola para baixo).
- **Retorno**: `void`.
- **Como usar**:

```csharp
// Rola 60 pixels para baixo
panel.ScrollBy(0f, 60f);

// Volta ao topo diretamente via propriedade
panel.ScrollY = 0f;
```

---

### UpdateScrollMetrics (`internal`)

```csharp
internal void UpdateScrollMetrics()
```

- **Para que serve**: Recalcula `ContentWidth`, `ContentHeight`, visibilidade das barras (`HasHorizontalScrollbar`, `HasVerticalScrollbar` em duas passadas para considerar redução mútua do viewport), limites `MaxScrollX`/`MaxScrollY` e reajusta `_scrollX`/`_scrollY` aos novos limites.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar** *(interno ao assembly)*:

```csharp
// Chamado pelo motor de layout após posicionar os filhos do painel
panel.UpdateScrollMetrics();
```

---

### SyncOwnerPage (`internal`)

```csharp
internal void SyncOwnerPage(WindowManager.FormigaPage? page)
```

- **Para que serve**: Propaga recursivamente a referência de `OwnerPage` para todos os filhos do painel, incluindo subcontêineres (`FormigaPanel`, `FormigaSideBar` e `FormigaTabGroup`).
- **Parâmetros**:
  - `page` (`FormigaPage?`): página proprietária a associar.
- **Retorno**: `void`.
- **Como usar** *(interno ao assembly)*:

```csharp
panel.SyncOwnerPage(page);
```

---

### Dispose

```csharp
public override void Dispose()
```

- **Para que serve**: Descarta recursivamente todos os filhos hospedados em `_children`, esvazia a lista e executa `base.Dispose()`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
panel.Dispose();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.ThemeManager;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Exemplo FormigaPanel", width: 700, height: 460);

    var painel = api.CreatePanel(page, new PanelOptions
    {
        X = 24,
        Y = 24,
        Width = 420,
        Height = 300,
        OverflowX = OverflowMode.Hidden,
        OverflowY = OverflowMode.Auto,
        BackgroundColor = FormigaColor.FromHex("#111827"),
        BorderColor = FormigaColor.FromHex("#334155"),
        CornerRadius = 10f,
        ScrollbarThickness = 12f
    });

    // Adiciona múltiplos itens que excedem a altura do painel para ativar o scroll vertical
    for (int i = 0; i < 12; i++)
    {
        int numero = i + 1;
        var btn = new FormigaButton(new ButtonOptions
        {
            Text = $"Item #{numero}",
            X = 10,
            Y = 10 + (i * 46),
            Width = 360,
            Height = 38,
            OnClick = () => Console.WriteLine($"Clicou no Item #{numero}")
        });
        api.AddToPanel(painel, btn);
    }

    // Controles externos de rolagem programática
    api.CreateButton(page, "Descer", x: 470, y: 24, width: 140, height: 38,
        onClick: () => painel.ScrollBy(0f, 80f));

    api.CreateButton(page, "Ir ao Topo", x: 470, y: 74, width: 140, height: 38,
        onClick: () => painel.ScrollY = 0f);
});
```
