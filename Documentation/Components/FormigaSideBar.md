# FormigaSideBar

- **Finalidade:** Navegação lateral versátil (fixada à esquerda, à direita ou flutuante e arrastável), com suporte a itens de navegação, badges, separadores, recolhimento/expansão, rolagem vertical e hospedagem de componentes filhos.
- **Namespace:** `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte:** `APIFormiga/Components/FormigaSideBar.cs`
- **Herança / Interfaces:** `FormigaSideBar : FormigaView` (`public sealed class`)

---

## Visão Geral

`FormigaSideBar` implementa uma barra lateral completa para aplicações desktop no FormigaPresentationView. Ela pode operar em três modos de posicionamento (`SideBarDockMode.Left`, `SideBarDockMode.Right` e `SideBarDockMode.Floating`), permitindo que o próprio usuário alterne o modo de fixação ou recolha/expanda a barra pelos botões do cabeçalho.

Quando em modo flutuante (`Floating`), a barra pode ser arrastada pelo cabeçalho dentro dos limites do contêiner. Além da lista clicável de `SideBarItem` (com ícones, badges, separadores e rolagem automática), `FormigaSideBar` também atua como contêiner para hospedar outros componentes `FormigaView` logo abaixo dos itens de navegação.

---

## Tipos Auxiliares, Opções e Enums

### Enum `SideBarDockMode`

Define o modo de fixação/posicionamento da barra lateral.

| Valor | Descrição |
| --- | --- |
| `Left` | Fixada na borda esquerda do contêiner. |
| `Right` | Fixada na borda direita do contêiner. |
| `Floating` | Flutuante e livremente reposicionável por clique-e-arraste no cabeçalho. |

### Enum `SideBarHeaderAction`

Representa os botões de controle rápido exibidos no cabeçalho da barra lateral.

| Valor | Descrição |
| --- | --- |
| `None` | Nenhuma ação de cabeçalho. |
| `DockLeft` | Fixar a barra lateral à esquerda. |
| `DockFloating` | Alternar a barra lateral para o modo flutuante. |
| `DockRight` | Fixar a barra lateral à direita. |
| `ToggleCollapse` | Recolher ou expandir a largura da barra lateral. |

### Classe `SideBarItem`

Item de navegação clicável (ou separador visual) exibido dentro da `FormigaSideBar`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Id` | `string` | `Guid.NewGuid().ToString("N")` | Identificador único do item. |
| `Text` | `string` | `string.Empty` | Texto principal exibido no item. |
| `Icon` | `string?` | `null` | Ícone opcional exibido antes do texto (e em destaque quando a barra está recolhida). |
| `Badge` | `string?` | `null` | Texto curto opcional de selo/contador exibido à direita do item. |
| `Tag` | `object?` | `null` | Dado arbitrário associado ao item. |
| `IsEnabled` | `bool` | `true` | Indica se o item pode ser clicado/selecionado. |
| `IsSeparator` | `bool` | `false` | Quando `true`, renderiza um separador horizontal não selecionável. |
| `OnClick` | `Action?` | `null` | Callback executado quando o item é selecionado. |

**Construtores e fábricas de `SideBarItem`:**
- `public SideBarItem()` — Cria um item vazio com valores padrão.
- `public SideBarItem(string text, string? icon = null, Action? onClick = null, string? badge = null, object? tag = null)` — Cria um item já configurado.
- `public static SideBarItem Separator()` — Retorna um novo `SideBarItem` configurado com `IsSeparator = true`.

### Classe `SideBarOptions`

Opções de criação da barra lateral via `new FormigaSideBar(options)` ou `api.CreateSideBar(page, options, parentPanel)`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Title` | `string` | `"Navegação"` | Título exibido no cabeçalho da barra. |
| `DockMode` | `SideBarDockMode` | `SideBarDockMode.Left` | Modo inicial de fixação. |
| `Width` | `float` | `230f` | Largura expandida (limitada entre `110f` e `600f`). |
| `CollapsedWidth` | `float` | `54f` | Largura recolhida (limitada entre `40f` e `120f`). |
| `FloatingHeight` | `float` | `360f` | Altura da barra no modo flutuante (limitada entre `120f` e `1400f`). |
| `FloatingX` | `float` | `24f` | Posição X inicial relativa ao contêiner no modo flutuante. |
| `FloatingY` | `float` | `84f` | Posição Y inicial relativa ao contêiner no modo flutuante. |
| `TopOffset` | `float` | `0f` | Deslocamento superior adicional no modo fixo (útil para abrir espaço abaixo de `FormigaMenuBar`/`FormigaToolBar`). |
| `BottomOffset` | `float` | `0f` | Deslocamento inferior adicional no modo fixo. |
| `IsCollapsed` | `bool` | `false` | Define se a barra inicia recolhida. |
| `ShowHeader` | `bool` | `true` | Exibe ou oculta o cabeçalho superior. |
| `ShowDockControls` | `bool` | `true` | Exibe ou oculta os botões de fixação (Esquerda / Flutuante / Direita) no cabeçalho. |
| `ShowCollapseButton` | `bool` | `true` | Exibe ou oculta o botão de recolher/expandir no cabeçalho. |
| `CanDragWhenFloating` | `bool` | `true` | Permite arrastar a barra pelo cabeçalho quando `DockMode == Floating`. |
| `ItemHeight` | `float` | `36f` | Altura de cada item clicável (limitada entre `26f` e `80f`). |
| `Items` | `List<SideBarItem>` | `new()` | Lista inicial de itens de navegação. |
| `SelectedIndex` | `int` | `-1` | Índice inicialmente selecionado (ignorado se fora da faixa ou se for separador). |
| `CornerRadius` | `float?` | `null` | Raio de arredondamento opcional das bordas. |
| `Opacity` | `float` | `1f` | Opacidade inicial da barra (`0f` a `1f`). |
| `BackgroundColor` | `FormigaColor?` | `null` | Cor de fundo customizada. |
| `HeaderBackgroundColor` | `FormigaColor?` | `null` | Cor de fundo customizada do cabeçalho. |
| `BorderColor` | `FormigaColor?` | `null` | Cor da borda customizada. |
| `AccentColor` | `FormigaColor?` | `null` | Cor de destaque para seleção/botões ativos. |
| `TextColor` | `FormigaColor?` | `null` | Cor de texto customizada. |
| `Margin` | `Thickness` | `Thickness.Zero` | Margem externa aplicada ao calcular limites. |
| `OnItemSelected` | `Action<SideBarItem, int>?` | `null` | Callback inscrito automaticamente no evento `OnItemSelected`. |
| `OnDockModeChanged` | `Action<SideBarDockMode>?` | `null` | Callback inscrito automaticamente no evento `OnDockModeChanged`. |
| `OnCollapsedChanged` | `Action<bool>?` | `null` | Callback inscrito automaticamente no evento `OnCollapsedChanged`. |

---

## Construtores

### `FormigaSideBar(SideBarOptions? options = null)`

```csharp
public FormigaSideBar(SideBarOptions? options = null)
```

- **Parâmetros:**
  - `options`: Objeto opcional com as configurações iniciais. Se `null`, utiliza os valores padrão internos.
- **Comportamento:** Aplica limites de segurança (`Math.Clamp` / `Math.Max`) para dimensões e offsets, configura `Layout.Width`, `Layout.Height` e `Layout.Margin`, copia os `Items`, aplica `SelectedIndex` (sem disparar evento) e inscreve os handlers `OnItemSelected`, `OnDockModeChanged` e `OnCollapsedChanged`.
- **Exemplo:**
```csharp
var sideBar = new FormigaSideBar(new SideBarOptions
{
    Title = "Menu Principal",
    DockMode = SideBarDockMode.Left,
    Width = 240f,
    TopOffset = 30f,
    Items =
    [
        new SideBarItem("Dashboard", icon: "home"),
        new SideBarItem("Relatórios", icon: "chart", badge: "3"),
        SideBarItem.Separator(),
        new SideBarItem("Configurações", icon: "settings")
    ],
    SelectedIndex = 0
});
```

---

## Constantes, Propriedades e Eventos

### Constantes

| Nome | Tipo | Valor | Descrição |
| --- | --- | --- | --- |
| `HeaderHeight` | `const float` | `40f` | Altura padrão do cabeçalho da barra lateral. |
| `ItemPadding` | `const float` | `8f` | Espaçamento interno usado ao posicionar itens e filhos. |

### Propriedades

| Nome | Tipo | Acesso / Padrão | Descrição |
| --- | --- | --- | --- |
| `CanFocus` | `bool` | `override get` (`true`) | Indica que a barra lateral pode receber foco de entrada. |
| `Title` | `string` | `get; set;` (`"Navegação"`) | Título exibido no cabeçalho; invalida a renderização ao alterar. |
| `DockMode` | `SideBarDockMode` | `get; set;` (`Left`) | Modo atual de fixação; ao mudar, solicita recálculo de layout e dispara `OnDockModeChanged`. |
| `ExpandedWidth` | `float` | `get; set;` (`230f`) | Largura expandida (clamp `[110f, 600f]`); solicita recálculo de layout. |
| `CollapsedWidth` | `float` | `get; set;` (`54f`) | Largura recolhida (clamp `[40f, 120f]`); solicita recálculo de layout. |
| `FloatingHeight` | `float` | `get; set;` (`360f`) | Altura no modo flutuante (clamp `[120f, 1400f]`); solicita recálculo de layout. |
| `FloatingX` | `float` | `get; set;` (`24f`) | Coordenada X flutuante relativa ao contêiner; solicita recálculo se estiver em `Floating`. |
| `FloatingY` | `float` | `get; set;` (`84f`) | Coordenada Y flutuante relativa ao contêiner; solicita recálculo se estiver em `Floating`. |
| `TopOffset` | `float` | `get; set;` (`0f`) | Deslocamento superior mínimo (`>= 0f`) no modo fixado. |
| `BottomOffset` | `float` | `get; set;` (`0f`) | Deslocamento inferior mínimo (`>= 0f`) no modo fixado. |
| `IsCollapsed` | `bool` | `get; set;` (`false`) | Estado recolhido; ao mudar, solicita recálculo de layout e dispara `OnCollapsedChanged`. |
| `ShowHeader` | `bool` | `get; set;` (`true`) | Controla exibição do cabeçalho; solicita recálculo de layout. |
| `ShowDockControls` | `bool` | `get; set;` (`true`) | Controla exibição dos botões de dock no cabeçalho. |
| `ShowCollapseButton` | `bool` | `get; set;` (`true`) | Controla exibição do botão recolher/expandir no cabeçalho. |
| `CanDragWhenFloating` | `bool` | `get; set;` (`true`) | Habilita ou desabilita arraste pelo cabeçalho em modo flutuante. |
| `ItemHeight` | `float` | `get; set;` (`36f`) | Altura de cada item (clamp `[26f, 80f]`); solicita recálculo de layout. |
| `CornerRadius` | `float?` | `get; set;` (`null`) | Raio de borda customizado. |
| `BackgroundColor` | `FormigaColor?` | `get; set;` (`null`) | Cor de fundo customizada. |
| `HeaderBackgroundColor` | `FormigaColor?` | `get; set;` (`null`) | Cor de fundo do cabeçalho. |
| `BorderColor` | `FormigaColor?` | `get; set;` (`null`) | Cor da borda. |
| `AccentColor` | `FormigaColor?` | `get; set;` (`null`) | Cor de destaque. |
| `TextColor` | `FormigaColor?` | `get; set;` (`null`) | Cor do texto. |
| `EffectiveWidth` | `float` | `get` | Retorna `CollapsedWidth` se `IsCollapsed` for `true`; caso contrário `ExpandedWidth`. |
| `Items` | `IReadOnlyList<SideBarItem>` | `get` | Lista somente leitura dos itens de navegação cadastrados. |
| `Children` | `IReadOnlyList<FormigaView>` | `get` | Lista somente leitura dos componentes filhos hospedados na barra. |
| `SelectedIndex` | `int` | `get; set;` (`-1`) | Índice selecionado; o setter delega para `SelectItem(value)`. |
| `SelectedItem` | `SideBarItem?` | `get` | Item atualmente selecionado ou `null`. |
| `HoveredItemIndex` | `int` | `get; internal set;` (`-1`) | Índice do item sob o cursor do mouse. |
| `HoveredHeaderAction` | `SideBarHeaderAction` | `get; internal set;` (`None`) | Botão de cabeçalho atualmente sob o cursor do mouse. |
| `ScrollY` | `float` | `get; set;` (`0f`) | Deslocamento vertical de rolagem dos itens (limitado entre `0f` e `MaxScrollY`). |
| `MaxScrollY` | `float` | `get; private set;` (`0f`) | Valor máximo de rolagem vertical calculado com base na viewport e conteúdo. |
| `HasVerticalScrollbar` | `bool` | `get` | Retorna `true` quando `MaxScrollY > 0.5f`. |

### Eventos

| Nome | Tipo | Descrição |
| --- | --- | --- |
| `OnItemSelected` | `event Action<SideBarItem, int>?` | Disparado quando um item habilitado e não separador é selecionado via `SelectItem`. |
| `OnDockModeChanged` | `event Action<SideBarDockMode>?` | Disparado quando `DockMode` muda de valor. |
| `OnCollapsedChanged` | `event Action<bool>?` | Disparado quando `IsCollapsed` muda de valor. |

---

## Métodos

### `ComputeDockedBounds`

```csharp
public RectF ComputeDockedBounds(RectF containerRect)
```

- **Para que serve:** Calcula o retângulo final da barra lateral dentro de `containerRect`, levando em conta `Layout.Margin`, `TopOffset`, `BottomOffset`, `EffectiveWidth` e `DockMode` (`Left`, `Right` ou `Floating` com contenção nos limites do contêiner).
- **Parâmetros:** `containerRect` — Retângulo do contêiner pai (página ou painel).
- **Retorno:** `RectF` com a posição e dimensões calculadas.
- **Como usar:**
```csharp
RectF pageArea = new(0, 0, page.Width, page.Height);
RectF finalBounds = sideBar.ComputeDockedBounds(pageArea);
```

---

### `MoveFloating`

```csharp
public void MoveFloating(float targetFloatingX, float targetFloatingY, RectF containerRect)
```

- **Para que serve:** Reposiciona `FloatingX` e `FloatingY` quando `DockMode == SideBarDockMode.Floating`, garantindo que a barra permaneça totalmente contida dentro de `containerRect`, e solicita recálculo de layout. Não faz nada se não estiver em modo flutuante.
- **Parâmetros:**
  - `targetFloatingX`: Nova coordenada X desejada relativa ao contêiner.
  - `targetFloatingY`: Nova coordenada Y desejada relativa ao contêiner.
  - `containerRect`: Retângulo delimitador do contêiner.
- **Retorno:** `void`.
- **Como usar:**
```csharp
sideBar.DockMode = SideBarDockMode.Floating;
sideBar.MoveFloating(120f, 90f, new RectF(0, 0, page.Width, page.Height));
```

---

### `GetHeaderRect`

```csharp
public RectF GetHeaderRect()
```

- **Para que serve:** Retorna o retângulo do cabeçalho da barra lateral (com altura `Math.Min(HeaderHeight, Bounds.Height)` se `ShowHeader` for `true`, ou altura `0f` se oculto).
- **Parâmetros:** Nenhum.
- **Retorno:** `RectF`.
- **Como usar:**
```csharp
RectF header = sideBar.GetHeaderRect();
```

---

### `GetHeaderActionRects`

```csharp
public (RectF LeftBtn, RectF FloatBtn, RectF RightBtn, RectF CollapseBtn) GetHeaderActionRects()
```

- **Para que serve:** Calcula os retângulos dos 4 botões de controle do cabeçalho (fixar à esquerda, flutuante, fixar à direita e recolher/expandir). Quando `IsCollapsed` é `true`, centraliza o botão de expandir e oculta os botões de dock.
- **Parâmetros:** Nenhum.
- **Retorno:** Tupla `(RectF LeftBtn, RectF FloatBtn, RectF RightBtn, RectF CollapseBtn)`.
- **Como usar:**
```csharp
var (leftBtn, floatBtn, rightBtn, collapseBtn) = sideBar.GetHeaderActionRects();
```

---

### `HitTestHeaderAction`

```csharp
public SideBarHeaderAction HitTestHeaderAction(float localX, float localY)
```

- **Para que serve:** Identifica qual botão de ação do cabeçalho contém o ponto `(localX, localY)`.
- **Parâmetros:** `localX`, `localY` — Coordenadas do ponteiro no mesmo espaço de `Bounds`.
- **Retorno:** `SideBarHeaderAction` correspondente, ou `SideBarHeaderAction.None`.
- **Como usar:**
```csharp
SideBarHeaderAction action = sideBar.HitTestHeaderAction(mouseX, mouseY);
if (action != SideBarHeaderAction.None)
    sideBar.ExecuteHeaderAction(action);
```

---

### `IsPointInFloatingDragHeader`

```csharp
public bool IsPointInFloatingDragHeader(float localX, float localY)
```

- **Para que serve:** Verifica se o ponto informado está sobre a área arrastável do cabeçalho em modo flutuante (ou seja, `DockMode == Floating`, `CanDragWhenFloating == true`, `ShowHeader == true`, dentro do cabeçalho e fora dos botões de ação).
- **Parâmetros:** `localX`, `localY` — Coordenadas do ponto.
- **Retorno:** `bool` indicando se o ponto pode iniciar o arraste da barra.
- **Como usar:**
```csharp
if (sideBar.IsPointInFloatingDragHeader(mouseX, mouseY))
{
    // Iniciar arraste flutuante
}
```

---

### `GetItemsViewportRect`

```csharp
public RectF GetItemsViewportRect()
```

- **Para que serve:** Retorna o retângulo da área de visualização abaixo do cabeçalho onde os itens da barra são exibidos.
- **Parâmetros:** Nenhum.
- **Retorno:** `RectF`.
- **Como usar:**
```csharp
RectF viewport = sideBar.GetItemsViewportRect();
```

---

### `GetItemsContentHeight`

```csharp
public float GetItemsContentHeight()
```

- **Para que serve:** Calcula a altura total ocupada pelos itens de navegação (considerando `ItemPadding`, `12f` por separador e `ItemHeight + 4f` por item normal).
- **Parâmetros:** Nenhum.
- **Retorno:** `float` com a altura acumulada.
- **Como usar:**
```csharp
float contentH = sideBar.GetItemsContentHeight();
```

---

### `GetItemRect`

```csharp
public RectF GetItemRect(int index)
```

- **Para que serve:** Calcula o retângulo renderizado do item no índice `index`, considerando o deslocamento atual `ScrollY`.
- **Parâmetros:** `index` — Índice baseado em zero na lista `Items`.
- **Retorno:** `RectF` do item ou `RectF(0, 0, 0, 0)` se o índice for inválido.
- **Como usar:**
```csharp
RectF firstItemRect = sideBar.GetItemRect(0);
```

---

### `HitTestItem`

```csharp
public int HitTestItem(float localX, float localY)
```

- **Para que serve:** Retorna o índice do item clicável (ignorando separadores) sob o ponto `(localX, localY)` dentro da viewport de itens.
- **Parâmetros:** `localX`, `localY` — Coordenadas do ponteiro.
- **Retorno:** Índice do item encontrado ou `-1`.
- **Como usar:**
```csharp
int idx = sideBar.HitTestItem(mouseX, mouseY);
if (idx >= 0)
    sideBar.SelectItem(idx);
```

---

### `GetChildrenContainerRect`

```csharp
public RectF GetChildrenContainerRect()
```

- **Para que serve:** Calcula o retângulo disponível abaixo da lista de itens para hospedar e posicionar os componentes filhos adicionados em `Children`.
- **Parâmetros:** Nenhum.
- **Retorno:** `RectF` da área de filhos.
- **Como usar:**
```csharp
RectF childArea = sideBar.GetChildrenContainerRect();
```

---

### `AddItem`

```csharp
public SideBarItem AddItem(SideBarItem item)
public SideBarItem AddItem(string text, string? icon = null, Action? onClick = null, string? badge = null, object? tag = null)
```

- **Para que serve:** Adiciona um novo item à lista de navegação da barra lateral e solicita recálculo de layout. A sobrecarga com parâmetros cria o `SideBarItem` automaticamente.
- **Parâmetros:**
  - Sobrecarga 1: `item` (`SideBarItem`, não nulo).
  - Sobrecarga 2: `text`, `icon`, `onClick`, `badge`, `tag`.
- **Retorno:** A instância de `SideBarItem` adicionada.
- **Como usar:**
```csharp
sideBar.AddItem("Pedidos", icon: "box", badge: "12", onClick: () => Console.WriteLine("Pedidos"));
sideBar.AddItem(SideBarItem.Separator());
```

---

### `SelectItem`

```csharp
public void SelectItem(int index)
```

- **Para que serve:** Seleciona o item no índice informado. Se `index` estiver fora dos limites, limpa a seleção (`-1`). Ignora itens marcados como `IsSeparator` ou com `IsEnabled == false`. Ao selecionar com sucesso, invalida a view e invoca `item.OnClick` e `OnItemSelected`.
- **Parâmetros:** `index` — Índice do item a selecionar (ou `-1` para limpar).
- **Retorno:** `void`.
- **Como usar:**
```csharp
sideBar.SelectItem(1);
```

---

### `AddChild`

```csharp
public void AddChild(FormigaView child)
```

- **Para que serve:** Adiciona um componente `FormigaView` como filho interno da barra lateral. Se o componente já pertencia diretamente à página ou a um `FormigaPanel`, ele é desvinculado da origem anterior, recebe o mesmo `OwnerPage` e solicita recálculo de layout. (Prefira `api.AddToSideBar(sideBar, child)` quando estiver usando `FormigaAPI` para também vincular cliques pendentes e atualizar DevMode.)
- **Parâmetros:** `child` — Componente filho não nulo.
- **Retorno:** `void`.
- **Como usar:**
```csharp
var statusText = new FormigaText(new TextOptions { Text = "Online", Width = 180, Height = 24 });
api.AddToSideBar(sideBar, statusText);
// ou diretamente:
// sideBar.AddChild(statusText);
```

---

### `RemoveChild`

```csharp
public bool RemoveChild(FormigaView child)
```

- **Para que serve:** Remove um componente filho anteriormente adicionado à barra lateral e solicita recálculo de layout.
- **Parâmetros:** `child` — Componente a remover.
- **Retorno:** `true` se o componente estava presente e foi removido; caso contrário `false`.
- **Como usar:**
```csharp
bool removed = sideBar.RemoveChild(statusText);
```

---

### `ExecuteHeaderAction`

```csharp
public void ExecuteHeaderAction(SideBarHeaderAction action)
```

- **Para que serve:** Executa programaticamente uma ação de cabeçalho (`DockLeft`, `DockFloating`, `DockRight` ou `ToggleCollapse`), atualizando `DockMode` ou `IsCollapsed` e disparando os eventos correspondentes.
- **Parâmetros:** `action` — Ação a executar.
- **Retorno:** `void`.
- **Como usar:**
```csharp
sideBar.ExecuteHeaderAction(SideBarHeaderAction.ToggleCollapse);
```

---

### `ScrollBy`

```csharp
public void ScrollBy(float deltaY)
```

- **Para que serve:** Desloca a rolagem vertical dos itens em `deltaY` pixels, caso haja conteúdo excedente (`MaxScrollY > 0f`).
- **Parâmetros:** `deltaY` — Delta vertical (positivo rola para baixo, negativo para cima).
- **Retorno:** `void`.
- **Como usar:**
```csharp
sideBar.ScrollBy(40f);
```

---

### `UpdateScrollBounds` *(internal)*

```csharp
internal void UpdateScrollBounds()
```

- **Para que serve:** Recalcula `MaxScrollY` comparando a altura total dos itens (`GetItemsContentHeight() + ItemPadding`) com a altura da viewport e mantém `ScrollY` dentro de `[0f, MaxScrollY]`.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.

---

### `SyncOwnerPage` *(internal)*

```csharp
internal void SyncOwnerPage(FormigaPage? page)
```

- **Para que serve:** Propaga recursivamente a referência de `OwnerPage` para todos os componentes filhos hospedados (incluindo sub-painéis `FormigaPanel`, sub-sidebars `FormigaSideBar` e `FormigaTabGroup`).
- **Parâmetros:** `page` — Nova página proprietária.
- **Retorno:** `void`.

---

### `Dispose`

```csharp
public override void Dispose()
```

- **Para que serve:** Descarta todos os componentes filhos hospedados, limpa `_children` e `_items`, remove assinantes de `OnItemSelected`, `OnDockModeChanged` e `OnCollapsedChanged`, e chama `base.Dispose()`.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**
```csharp
sideBar.Dispose();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Painel Administrativo", width: 1000, height: 640);
    var statusLabel = api.CreateText(page, "Seção atual: Visão Geral", x: 260, y: 24, fontSize: 18f, bold: true);

    var sideBar = api.CreateSideBar(page, new SideBarOptions
    {
        Title = "Navegação",
        DockMode = SideBarDockMode.Left,
        Width = 230f,
        CollapsedWidth = 56f,
        ShowDockControls = true,
        ShowCollapseButton = true,
        SelectedIndex = 0,
        Items =
        [
            new SideBarItem("Visão Geral", icon: "home"),
            new SideBarItem("Relatórios", icon: "chart", badge: "4"),
            SideBarItem.Separator(),
            new SideBarItem("Configurações", icon: "settings")
        ],
        OnItemSelected = (item, index) =>
        {
            statusLabel.Text = $"Seção atual: {item.Text} (índice {index})";
        },
        OnDockModeChanged = mode =>
        {
            api.ShowToast(page, $"Barra lateral alterada para modo: {mode}", ToastType.Info, 2.5f);
        },
        OnCollapsedChanged = collapsed =>
        {
            statusLabel.Layout.X = collapsed ? 80f : 260f;
            api.UpdateView();
        }
    });

    // Adicionando um botão auxiliar dentro da própria barra lateral
    var btnFloat = new FormigaButton(new ButtonOptions
    {
        Text = "Modo Flutuante",
        Width = 190f,
        Height = 32f,
        OnClick = () => sideBar.ExecuteHeaderAction(SideBarHeaderAction.DockFloating)
    });
    api.AddToSideBar(sideBar, btnFloat);
});
```
