# FormigaTabGroup

- **Finalidade**: Agrupamento de guias (abas) com alternância dinâmica entre orientação horizontal (topo) e vertical (lateral esquerda), suporte a fechamento de guias e painel gerenciado (`FormigaPanel`) para o conteúdo de cada guia.
- **Namespace**: `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte**: `APIFormiga/Components/FormigaTabGroup.cs`
- **Herança / Interfaces**: `FormigaView` (`IDisposable`)

---

## Visão Geral

`FormigaTabGroup` organiza múltiplos conjuntos de componentes em abas selecionáveis. Cada aba é representada por um `TabPageItem`, que possui seu próprio `FormigaPanel` interno (`ContentPanel`) já configurado com rolagem automática (`OverflowMode.Auto`) e padding de `12f`. Apenas o `ContentPanel` da guia atualmente selecionada permanece visível (`IsVisible = true`).

O componente suporta alternar a propriedade `Orientation` em tempo de execução entre `TabOrientation.Horizontal` (faixa superior) e `TabOrientation.Vertical` (faixa à esquerda), além de guias fecháveis (`CanClose`), ícones, badges, guias desabilitadas (`IsEnabled`) e navegação circular (`SelectNextTab` / `SelectPreviousTab`).

---

## Tipos Auxiliares, Opções e Enums

### `TabOrientation` (enum)

Define o posicionamento da faixa de cabeçalhos das guias.

| Valor | Descrição |
| --- | --- |
| `Horizontal` | Guias alinhadas horizontalmente no topo do `FormigaTabGroup`. |
| `Vertical` | Guias empilhadas verticalmente na lateral esquerda do `FormigaTabGroup`. |

### `TabPageItem` (class)

Representa uma guia individual dentro de um `FormigaTabGroup`.

| Propriedade | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `Id` | `Guid` | `Guid.NewGuid()` (`public get`) | Identificador único da guia. |
| `Title` | `string` | `"Guia"` (`public get/set`) | Título exibido na aba. |
| `Icon` | `string?` | `null` (`public get/set`) | Ícone/símbolo textual exibido antes do título. |
| `Badge` | `string?` | `null` (`public get/set`) | Etiqueta/contador exibido na aba. |
| `IsEnabled` | `bool` | `true` (`public get/set`) | Quando `false`, impede que a guia seja selecionada. |
| `CanClose` | `bool` | `false` (`public get/set`) | Exibe o botão de fechar (`×`) na aba. |
| `Tag` | `object?` | `null` (`public get/set`) | Dados arbitrários associados à guia. |
| `ContentPanel` | `FormigaPanel` | Criado no construtor (`public get`) | Painel interno (com padding `12f`, fundo e borda transparentes e `CornerRadius = 0f`) que hospeda os componentes filhos desta guia. |
| `Children` | `IReadOnlyList<FormigaView>` | `ContentPanel.Children` (`public get`) | Lista somente leitura dos componentes inseridos nesta guia. |

**Construtores e Métodos de `TabPageItem`**:
- `public TabPageItem() : this("Guia")`
- `public TabPageItem(string title, string? icon = null, string? badge = null, bool canClose = false, object? tag = null, OverflowMode overflowY = OverflowMode.Auto, OverflowMode overflowX = OverflowMode.Auto)`
- `public void AddChild(FormigaView child)` — delega para `ContentPanel.AddChild(child)`.
- `public bool RemoveChild(FormigaView child)` — delega para `ContentPanel.RemoveChild(child)`.

### `TabGroupOptions` (class)

Opções de criação utilizadas em `FormigaAPI.CreateTabGroup` ou no construtor de `FormigaTabGroup`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Orientation` | `TabOrientation` | `TabOrientation.Horizontal` | Orientação inicial das guias (`Horizontal` ou `Vertical`). |
| `Tabs` | `List<TabPageItem>` | `new()` | Lista inicial de guias. |
| `SelectedIndex` | `int` | `0` | Índice inicial selecionado (limitado a `0..Tabs.Count - 1` quando há guias). |
| `TabHeaderHeight` | `float` | `38f` | Altura da faixa de guias no modo `Horizontal` (`28f..72f`). |
| `VerticalTabWidth` | `float` | `156f` | Largura da faixa lateral no modo `Vertical` (`84f..340f`). |
| `VerticalTabItemHeight` | `float` | `38f` | Altura de cada aba no modo `Vertical` (`28f..72f`). |
| `X` | `float` | `0f` | Coordenada X do componente. |
| `Y` | `float` | `0f` | Coordenada Y do componente. |
| `Width` | `float` | `520f` | Largura inicial. |
| `Height` | `float` | `320f` | Altura inicial. |
| `CornerRadius` | `float?` | `null` | Raio dos cantos arredondados. |
| `FontSize` | `float?` | `null` | Tamanho da fonte dos títulos das guias. |
| `Opacity` | `float` | `1f` | Opacidade (`0f` a `1f`). |
| `BackgroundColor` | `FormigaColor?` | `null` | Cor de fundo da área de conteúdo. |
| `TabStripBackgroundColor` | `FormigaColor?` | `null` | Cor de fundo da faixa de guias. |
| `ActiveTabColor` | `FormigaColor?` | `null` | Cor de fundo da guia ativa. |
| `InactiveTabColor` | `FormigaColor?` | `null` | Cor de fundo das guias inativas. |
| `BorderColor` | `FormigaColor?` | `null` | Cor da borda externa e divisores. |
| `AccentColor` | `FormigaColor?` | `null` | Cor do indicador de destaque da guia ativa. |
| `TextColor` | `FormigaColor?` | `null` | Cor do texto das guias. |
| `HorizontalAlignment` | `HorizontalAlignment` | `HorizontalAlignment.Left` | Alinhamento horizontal. |
| `VerticalAlignment` | `VerticalAlignment` | `VerticalAlignment.Top` | Alinhamento vertical. |
| `Margin` | `Thickness` | `Thickness.Zero` | Margens externas. |
| `OnTabChanged` | `Action<TabPageItem, int>?` | `null` | Callback disparado ao mudar a guia ativa. |
| `OnTabClosed` | `Action<TabPageItem, int>?` | `null` | Callback disparado ao fechar uma guia. |

---

## Construtores

### `FormigaTabGroup(TabGroupOptions? options = null)`

```csharp
public FormigaTabGroup(TabGroupOptions? options = null)
```

- **Parâmetros**:
  - `options` (`TabGroupOptions?`, padrão `null`): Configurações iniciais de orientação, guias, dimensões, cores, layout e callbacks.
- **Comportamento**: Aplica opções visuais e de layout, adiciona `options.Tabs`, inscreve `OnTabChanged` e `OnTabClosed`, seleciona a guia inicial (`SelectedIndex`) quando houver abas e sincroniza a visibilidade de todos os `ContentPanel`.
- **Exemplo**:

```csharp
// Via FormigaAPI
var tabs = api.CreateTabGroup(page, new TabGroupOptions
{
    X = 20,
    Y = 20,
    Width = 560,
    Height = 320,
    Orientation = TabOrientation.Horizontal,
    Tabs =
    [
        new TabPageItem("Geral", "⚙"),
        new TabPageItem("Aparência", "🎨"),
        new TabPageItem("Logs", "📜", badge: "3", canClose: true)
    ],
    OnTabChanged = (tab, idx) => Console.WriteLine($"Guia ativa: [{idx}] {tab.Title}")
});

// Adicionar componentes nas guias via FormigaAPI (recomendado para vincular cliques e layout):
api.AddToTab(tabs, 0, new FormigaText(new TextOptions { Text = "Configurações gerais", X = 8, Y = 8 }));
```

---

## Propriedades e Eventos

### Propriedades

| Nome | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `CanFocus` | `bool` | `true` (`public override get`) | Indica que o agrupamento de guias pode receber foco. |
| `Orientation` | `TabOrientation` | `TabOrientation.Horizontal` (`public get/set`) | Orientação da faixa de guias (`Horizontal` ou `Vertical`). Solicita recálculo de layout ao alterar. |
| `TabHeaderHeight` | `float` | `38f` (`public get/set`) | Altura da faixa de guias no modo `Horizontal` (`28f..72f`). Recalcula layout. |
| `VerticalTabWidth` | `float` | `156f` (`public get/set`) | Largura da faixa lateral no modo `Vertical` (`84f..340f`). Recalcula layout. |
| `VerticalTabItemHeight` | `float` | `38f` (`public get/set`) | Altura de cada aba no modo `Vertical` (`28f..72f`). Recalcula layout. |
| `CornerRadius` | `float?` | `null` (`public get/set`) | Raio dos cantos arredondados. |
| `FontSize` | `float?` | `null` (`public get/set`) | Tamanho da fonte dos rótulos das abas. |
| `BackgroundColor` | `FormigaColor?` | `null` (`public get/set`) | Cor de fundo da área de conteúdo. |
| `TabStripBackgroundColor` | `FormigaColor?` | `null` (`public get/set`) | Cor de fundo da faixa de guias. |
| `ActiveTabColor` | `FormigaColor?` | `null` (`public get/set`) | Cor da aba selecionada. |
| `InactiveTabColor` | `FormigaColor?` | `null` (`public get/set`) | Cor das abas não selecionadas. |
| `BorderColor` | `FormigaColor?` | `null` (`public get/set`) | Cor da borda. |
| `AccentColor` | `FormigaColor?` | `null` (`public get/set`) | Cor de destaque da aba ativa. |
| `TextColor` | `FormigaColor?` | `null` (`public get/set`) | Cor do texto das abas. |
| `Tabs` | `IReadOnlyList<TabPageItem>` | Vazia (`public get`) | Lista somente leitura das guias cadastradas. |
| `SelectedIndex` | `int` | `-1` (`public get/set`) | Índice da guia selecionada (`-1` quando sem guias). Atribuir chama `SelectTab(value)`. |
| `SelectedTab` | `TabPageItem?` | `null` (`public get`) | Referência à guia selecionada atualmente, ou `null`. |
| `HoveredTabIndex` | `int` | `-1` (`public get; internal set`) | Índice da aba sob o ponteiro do mouse. |
| `HoveredCloseTabIndex` | `int` | `-1` (`public get; internal set`) | Índice da aba cujo botão de fechar (`×`) está sob o ponteiro do mouse. |

### Eventos

| Nome | Tipo | Acesso | Descrição |
| --- | --- | --- | --- |
| `OnTabChanged` | `Action<TabPageItem, int>?` | `public event` | Disparado quando a guia ativa muda (por seleção ou após fechamento de outra guia quando ainda restam guias). |
| `OnTabClosed` | `Action<TabPageItem, int>?` | `public event` | Disparado ao fechar uma guia via `CloseTab`, antes de descartar `tab.ContentPanel`. |

---

## Métodos

### `GetTabStripRect`

```csharp
public RectF GetTabStripRect()
```

- **Para que serve**: Calcula o retângulo ocupado pela faixa de abas conforme `Orientation` (faixa esquerda no modo `Vertical` limitada a `45%` da largura; faixa superior no modo `Horizontal` limitada a `40%` da altura).
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF`.
- **Como usar**:

```csharp
RectF strip = tabGroup.GetTabStripRect();
```

---

### `GetContentRect`

```csharp
public RectF GetContentRect()
```

- **Para que serve**: Retorna o retângulo restante destinado ao `ContentPanel` da guia ativa (à direita da faixa no modo `Vertical` ou abaixo dela no modo `Horizontal`).
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF`.
- **Como usar**:

```csharp
RectF contentRect = tabGroup.GetContentRect();
```

---

### `GetTabHeaderRect`

```csharp
public RectF GetTabHeaderRect(int index)
```

- **Para que serve**: Calcula o retângulo individual da aba no índice informado. No modo `Horizontal`, distribui a largura entre `72f` e `190f` por aba; no modo `Vertical`, empilha verticalmente com altura `VerticalTabItemHeight`. Retorna retângulo zerado se o índice for inválido.
- **Parâmetros**:
  - `index` (`int`): Índice da guia.
- **Retorno**: `RectF`.
- **Como usar**:

```csharp
RectF tab0Rect = tabGroup.GetTabHeaderRect(0);
```

---

### `GetTabCloseButtonRect`

```csharp
public RectF GetTabCloseButtonRect(int index)
```

- **Para que serve**: Retorna o retângulo `16×16` do botão de fechar (`×`) posicionado à direita do cabeçalho da guia `index`, ou retângulo zerado se o índice for inválido ou `CanClose == false`.
- **Parâmetros**:
  - `index` (`int`): Índice da guia.
- **Retorno**: `RectF`.
- **Como usar**:

```csharp
RectF closeBtn = tabGroup.GetTabCloseButtonRect(2);
```

---

### `HitTestTabHeader`

```csharp
public int HitTestTabHeader(float localX, float localY)
```

- **Para que serve**: Retorna o índice da aba cujo cabeçalho contém o ponto `(localX, localY)`, ou `-1` se fora da faixa de guias ou sem aba na coordenada.
- **Parâmetros**:
  - `localX` (`float`): Coordenada X local.
  - `localY` (`float`): Coordenada Y local.
- **Retorno**: `int` — índice da guia atingida ou `-1`.
- **Como usar**:

```csharp
int tabIdx = tabGroup.HitTestTabHeader(mouseX, mouseY);
```

---

### `HitTestTabCloseButton`

```csharp
public int HitTestTabCloseButton(float localX, float localY)
```

- **Para que serve**: Verifica se `(localX, localY)` atinge o botão de fechar (`×`) de alguma guia com `CanClose == true`.
- **Parâmetros**:
  - `localX` (`float`): Coordenada X local.
  - `localY` (`float`): Coordenada Y local.
- **Retorno**: `int` — índice da guia cujo botão fechar foi atingido, ou `-1`.
- **Como usar**:

```csharp
int closeIdx = tabGroup.HitTestTabCloseButton(mouseX, mouseY);
if (closeIdx >= 0)
    tabGroup.CloseTab(closeIdx);
```

---

### `AddTab`

```csharp
public TabPageItem AddTab(TabPageItem tab)
public TabPageItem AddTab(string title, string? icon = null, string? badge = null, bool canClose = false, object? tag = null)
```

- **Para que serve**: Adiciona uma nova guia ao agrupamento, sincroniza `OwnerPage` no seu `ContentPanel`, seleciona automaticamente o índice `0` caso nenhuma guia estivesse selecionada, sincroniza visibilidade e solicita atualização de layout.
- **Parâmetros**:
  - Sobrecarga 1: `tab` (`TabPageItem`) — lança `ArgumentNullException` se `null`.
  - Sobrecarga 2: `title`, `icon`, `badge`, `canClose`, `tag`.
- **Retorno**: `TabPageItem` — a guia adicionada.
- **Como usar**:

```csharp
var novaGuia = tabGroup.AddTab("Relatórios", icon: "📊", canClose: true);
```

---

### `AddChildToTab`

```csharp
public T AddChildToTab<T>(int tabIndex, T child) where T : FormigaView
public T AddChildToTab<T>(TabPageItem tab, T child) where T : FormigaView
```

- **Para que serve**: Insere um componente filho `T` no `ContentPanel` da guia especificada (por índice ou por instância de `TabPageItem`), sincronizando `OwnerPage` e solicitando recálculo de layout.
  - Lança `ArgumentNullException` se `child` (ou `tab`) for `null`.
  - Lança `ArgumentOutOfRangeException` se `tabIndex` for inválido.
  - Lança `ArgumentException` se `tab` não pertencer a este `FormigaTabGroup`.
  - *Dica*: ao adicionar botões com `ButtonOptions.OnClick`, `FormigaFilePicker` ou `FormigaWebBrowser`, prefira `api.AddToTab(tabGroup, ...)` para que a `FormigaAPI` conecte automaticamente os handlers da aplicação.
- **Parâmetros**:
  - `tabIndex` (`int`) ou `tab` (`TabPageItem`): Guia de destino.
  - `child` (`T`): Componente visual a inserir.
- **Retorno**: `T` — o próprio componente inserido.
- **Como usar**:

```csharp
// Diretamente na instância
tabGroup.AddChildToTab(0, new FormigaText(new TextOptions { Text = "Bem-vindo", X = 10, Y = 10 }));

// Via FormigaAPI (recomendado para componentes interativos)
api.AddToTab(tabGroup, novaGuia, new FormigaButton(new ButtonOptions
{
    Text = "Exportar",
    X = 10,
    Y = 50,
    OnClick = () => Console.WriteLine("Exportando...")
}));
```

---

### `SelectTab`

```csharp
public void SelectTab(int index)
```

- **Para que serve**: Ativa a guia no índice informado (ignorando índices inválidos, guias com `IsEnabled == false` ou já selecionadas), atualiza a visibilidade dos `ContentPanel`, solicita atualização de layout e dispara `OnTabChanged`.
- **Parâmetros**:
  - `index` (`int`): Índice da guia a selecionar.
- **Retorno**: `void`.
- **Como usar**:

```csharp
tabGroup.SelectTab(1);
```

---

### `SelectNextTab`

```csharp
public void SelectNextTab()
```

- **Para que serve**: Seleciona circularmente a próxima guia habilitada após `SelectedIndex` (retornando ao início após a última guia). Não faz nada se houver 0 ou 1 guia.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
tabGroup.SelectNextTab();
```

---

### `SelectPreviousTab`

```csharp
public void SelectPreviousTab()
```

- **Para que serve**: Seleciona circularmente a guia habilitada anterior a `SelectedIndex` (indo para a última guia ao recuar da primeira).
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
tabGroup.SelectPreviousTab();
```

---

### `CloseTab`

```csharp
public bool CloseTab(int index)
```

- **Para que serve**: Remove a guia no índice informado, ajusta `SelectedIndex` (para `-1` se não restarem guias ou para a última válida se necessário), sincroniza visibilidade, solicita recálculo de layout, dispara `OnTabClosed`, chama `Dispose()` no `ContentPanel` da guia fechada e, caso ainda haja uma guia selecionada, dispara `OnTabChanged` para a nova guia ativa.
- **Parâmetros**:
  - `index` (`int`): Índice da guia a fechar.
- **Retorno**: `bool` — `true` se o índice era válido e a guia foi fechada; `false` caso contrário.
- **Como usar**:

```csharp
tabGroup.CloseTab(tabGroup.SelectedIndex);
```

---

### `SyncTabVisibility` (`internal`)

```csharp
internal void SyncTabVisibility()
```

- **Para que serve**: Sincroniza `IsVisible` do `ContentPanel` de todas as guias de forma que apenas `i == SelectedIndex` permaneça visível.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar** *(uso interno)*:

```csharp
tabGroup.SyncTabVisibility();
```

---

### `SyncOwnerPage` (`internal`)

```csharp
internal void SyncOwnerPage(FormigaPage? page)
```

- **Para que serve**: Propaga a referência de `OwnerPage` para o `FormigaTabGroup` e recursivamente para o `ContentPanel` (e seus filhos) de todas as guias.
- **Parâmetros**:
  - `page` (`FormigaPage?`): Página proprietária.
- **Retorno**: `void`.
- **Como usar** *(uso interno ao anexar o componente a uma página)*:

```csharp
tabGroup.SyncOwnerPage(page);
```

---

### `Dispose`

```csharp
public override void Dispose()
```

- **Para que serve**: Descarta o `ContentPanel` de todas as guias, limpa `_tabs`, remove inscrições de `OnTabChanged` e `OnTabClosed`, e chama `base.Dispose()`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
tabGroup.Dispose();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.ThemeManager;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Configurações em Guias", width: 640, height: 420);

    var tabGroup = api.CreateTabGroup(page, new TabGroupOptions
    {
        X = 20,
        Y = 20,
        Width = 600,
        Height = 320,
        Orientation = TabOrientation.Horizontal,
        AccentColor = FormigaColor.FromHex("#2563EB"),
        Tabs =
        [
            new TabPageItem("Perfil", "👤"),
            new TabPageItem("Notificações", "🔔", badge: "2"),
            new TabPageItem("Avançado", "⚙", canClose: true)
        ],
        OnTabChanged = (tab, idx) =>
        {
            api.ShowToast(page, $"Guia ativa: {tab.Title}", ToastType.Info, durationSeconds: 1.5f);
        },
        OnTabClosed = (tab, idx) =>
        {
            Console.WriteLine($"Guia fechada: {tab.Title}");
        }
    });

    // Conteúdo da guia 0 ("Perfil")
    api.AddToTab(tabGroup, 0, new FormigaText(new TextOptions
    {
        Text = "Dados do usuário",
        X = 8,
        Y = 8,
        FontSize = 16,
        Bold = true
    }));
    api.AddToTab(tabGroup, 0, new FormigaTextBox(new InputOptions
    {
        Placeholder = "Nome completo",
        X = 8,
        Y = 48,
        Width = 280
    }));

    // Conteúdo da guia 1 ("Notificações")
    api.AddToTab(tabGroup, 1, new FormigaCheckBox(new CheckBoxOptions
    {
        Label = "Receber alertas por e-mail",
        IsChecked = true,
        X = 8,
        Y = 12
    }));

    // Controles externos para alternar orientação e adicionar nova guia
    api.CreateButton(page, "Alternar Orientação", x: 20, y: 356, width: 170, height: 36, onClick: () =>
    {
        tabGroup.Orientation = tabGroup.Orientation == TabOrientation.Horizontal
            ? TabOrientation.Vertical
            : TabOrientation.Horizontal;
    });

    int extra = 1;
    api.CreateButton(page, "Nova Guia", x: 202, y: 356, width: 120, height: 36, onClick: () =>
    {
        var tab = tabGroup.AddTab($"Aba #{extra++}", canClose: true);
        api.AddToTab(tabGroup, tab, new FormigaText(new TextOptions
        {
            Text = $"Conteúdo dinâmico da {tab.Title}",
            X = 8,
            Y = 8
        }));
        tabGroup.SelectTab(tabGroup.Tabs.Count - 1);
    });
});
```
