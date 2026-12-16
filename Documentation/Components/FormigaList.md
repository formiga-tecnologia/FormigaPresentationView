# FormigaList

- **Finalidade**: Lista vertical rolável de itens com suporte a ícones, subtítulos, badges, cores por linha/item, seleção simples ou múltipla, divisores, duplo clique e navegação por teclado.
- **Namespace**: `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte**: `APIFormiga/Components/FormigaList.cs`
- **Herança / Interfaces**: `FormigaView` (`IDisposable`)

---

## Visão Geral

`FormigaList` exibe uma coleção vertical de `ListItem` com barra de rolagem automática quando o conteúdo excede a altura disponível. Cada item pode conter texto principal, subtítulo, ícone, badge, cores customizadas, estado habilitado/desabilitado (`IsEnabled`) e objeto arbitrário (`Tag`).

Suporta seleção única (`Single`), múltipla (`Multiple`) ou somente leitura (`None`), cabeçalho opcional (`Title`), texto de estado vazio (`EmptyText`), zebrado (`AlternatingRowColors`) e rolagem automática para manter o item selecionado visível (`EnsureIndexVisible`).

---

## Tipos Auxiliares, Opções e Enums

### `ListSelectionMode` (enum)

Define o comportamento de seleção do `FormigaList`.

| Valor | Descrição |
| --- | --- |
| `Single` | Permite selecionar apenas um item por vez. |
| `Multiple` | Permite marcar ou desmarcar múltiplos itens simultaneamente. |
| `None` | Somente exibição; impede seleção de itens. |

### `ListItem` (class)

Representa um item individual dentro da lista.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Id` | `Guid` | `Guid.NewGuid()` (`get`) | Identificador único do item. |
| `Text` | `string` | `string.Empty` | Texto principal exibido no item. |
| `Subtitle` | `string?` | `null` | Subtítulo secundário opcional. |
| `Icon` | `string?` | `null` | Ícone ou símbolo textual exibido à esquerda. |
| `Badge` | `string?` | `null` | Etiqueta/badge exibida à direita do item. |
| `Tag` | `object?` | `null` | Dados arbitrários associados ao item. |
| `IsEnabled` | `bool` | `true` | Quando `false`, impede seleção e duplo clique no item. |
| `IsSelected` | `bool` | `false` | Indica se o item está atualmente selecionado. |
| `BackgroundColor` | `FormigaColor?` | `null` | Cor de fundo individual do item. |
| `TextColor` | `FormigaColor?` | `null` | Cor de texto individual do item. |

**Construtores e Conversões de `ListItem`**:
- `public ListItem()`
- `public ListItem(string text, string? subtitle = null, string? icon = null, string? badge = null, object? tag = null, FormigaColor? backgroundColor = null, FormigaColor? textColor = null)`
- `public static implicit operator ListItem(string text) => new(text);` (permite passar strings diretamente em listas de `ListItem`).

### `ListOptions` (class)

Opções de criação utilizadas via `FormigaAPI.CreateList` ou construtor de `FormigaList`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Title` | `string` | `string.Empty` | Título opcional exibido em um cabeçalho de `34f` px no topo da lista. |
| `EmptyText` | `string` | `"Nenhum item na lista."` | Mensagem exibida quando `Items` está vazia. |
| `Items` | `List<ListItem>` | `new()` | Lista inicial de objetos `ListItem`. |
| `TextItems` | `List<string>?` | `null` | Atalho opcional de strings convertidas automaticamente em `ListItem` e adicionadas após `Items`. |
| `SelectionMode` | `ListSelectionMode` | `ListSelectionMode.Single` | Modo de seleção (`Single`, `Multiple` ou `None`). |
| `SelectedIndex` | `int` | `-1` | Índice inicial selecionado (quando válido e `SelectionMode != None`). |
| `ItemHeight` | `float` | `38f` | Altura de cada linha (limitada entre `24f` e `120f`). |
| `ShowDividers` | `bool` | `true` | Exibe linhas divisórias entre os itens. |
| `AlternatingRowColors` | `bool` | `false` | Alterna cor de fundo entre linhas pares e ímpares. |
| `X` | `float` | `0f` | Coordenada X do componente. |
| `Y` | `float` | `0f` | Coordenada Y do componente. |
| `Width` | `float` | `260f` | Largura inicial. |
| `Height` | `float` | `240f` | Altura inicial. |
| `CornerRadius` | `float?` | `null` | Raio dos cantos arredondados. |
| `FontSize` | `float?` | `null` | Tamanho da fonte dos itens. |
| `Opacity` | `float` | `1f` | Opacidade (`0f` a `1f`). |
| `BackgroundColor` | `FormigaColor?` | `null` | Cor de fundo da lista. |
| `BorderColor` | `FormigaColor?` | `null` | Cor da borda externa. |
| `SelectedColor` | `FormigaColor?` | `null` | Cor de destaque de itens selecionados. |
| `HoverColor` | `FormigaColor?` | `null` | Cor de realce ao passar o mouse. |
| `AlternateRowColor` | `FormigaColor?` | `null` | Cor das linhas alternadas (quando `AlternatingRowColors == true`). |
| `DividerColor` | `FormigaColor?` | `null` | Cor das linhas divisórias. |
| `TextColor` | `FormigaColor?` | `null` | Cor padrão do texto dos itens. |
| `HorizontalAlignment` | `HorizontalAlignment` | `HorizontalAlignment.Left` | Alinhamento horizontal no layout. |
| `VerticalAlignment` | `VerticalAlignment` | `VerticalAlignment.Top` | Alinhamento vertical no layout. |
| `Margin` | `Thickness` | `Thickness.Zero` | Margens externas. |
| `OnItemSelected` | `Action<ListItem, int>?` | `null` | Callback disparado quando um item é marcado como selecionado. |
| `OnItemDoubleClick` | `Action<ListItem, int>?` | `null` | Callback disparado no duplo clique sobre um item habilitado. |
| `OnSelectionChanged` | `Action<IReadOnlyList<ListItem>>?` | `null` | Callback disparado sempre que o conjunto de itens selecionados muda. |

---

## Construtores

### `FormigaList(ListOptions? options = null)`

```csharp
public FormigaList(ListOptions? options = null)
```

- **Parâmetros**:
  - `options` (`ListOptions?`, padrão `null`): Configurações iniciais de itens, seleção, estilo, layout e eventos.
- **Comportamento**: Aplica opções visuais e de layout, adiciona `options.Items` e converte `options.TextItems` em `ListItem`, inscreve os eventos configurados e aplica `options.SelectedIndex` inicial caso seja válido e `SelectionMode != None`.
- **Exemplo**:

```csharp
// Via FormigaAPI
var list = api.CreateList(page, new ListOptions
{
    X = 20,
    Y = 20,
    Width = 300,
    Height = 260,
    Title = "Contatos",
    ItemHeight = 46f,
    AlternatingRowColors = true,
    Items =
    [
        new ListItem("Ana Silva", "Engenharia", "👤", "Online"),
        new ListItem("Bruno Costa", "Produto", "👤", "Ausente")
    ],
    SelectedIndex = 0,
    OnItemSelected = (item, idx) => Console.WriteLine($"Selecionado [{idx}]: {item.Text}")
});

// Instanciação direta com strings
var simpleList = new FormigaList(new ListOptions
{
    TextItems = ["Item A", "Item B", "Item C"]
});
```

---

## Propriedades, Constantes e Eventos

### Constantes

| Nome | Tipo | Valor / Acesso | Descrição |
| --- | --- | --- | --- |
| `ScrollbarWidth` | `const float` | `10f` (`public`) | Largura reservada para a barra de rolagem vertical. |

### Propriedades

| Nome | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `CanFocus` | `bool` | `true` (`public override get`) | Indica que a lista aceita foco de teclado/mouse. |
| `Title` | `string` | `string.Empty` (`public get/set`) | Título do cabeçalho da lista. Recalcula limites de rolagem ao alterar. |
| `EmptyText` | `string` | `"Nenhum item na lista."` (`public get/set`) | Texto exibido quando não há itens. |
| `SelectionMode` | `ListSelectionMode` | `ListSelectionMode.Single` (`public get/set`) | Modo de seleção ativo. |
| `ItemHeight` | `float` | `38f` (`public get/set`) | Altura de cada linha (`24f..120f`). Recalcula limites de rolagem. |
| `ShowDividers` | `bool` | `true` (`public get/set`) | Exibe/oculta divisores entre itens. |
| `AlternatingRowColors` | `bool` | `false` (`public get/set`) | Habilita efeito zebrado nas linhas. |
| `CornerRadius` | `float?` | `null` (`public get/set`) | Raio dos cantos arredondados. |
| `FontSize` | `float?` | `null` (`public get/set`) | Tamanho da fonte. |
| `BackgroundColor` | `FormigaColor?` | `null` (`public get/set`) | Cor de fundo. |
| `BorderColor` | `FormigaColor?` | `null` (`public get/set`) | Cor da borda. |
| `SelectedColor` | `FormigaColor?` | `null` (`public get/set`) | Cor de fundo do item selecionado. |
| `HoverColor` | `FormigaColor?` | `null` (`public get/set`) | Cor de destaque em hover. |
| `AlternateRowColor` | `FormigaColor?` | `null` (`public get/set`) | Cor das linhas alternadas. |
| `DividerColor` | `FormigaColor?` | `null` (`public get/set`) | Cor dos divisores. |
| `TextColor` | `FormigaColor?` | `null` (`public get/set`) | Cor padrão do texto. |
| `Items` | `IReadOnlyList<ListItem>` | Vazia (`public get`) | Coleção somente leitura dos itens da lista. |
| `SelectedIndex` | `int` | `-1` (`public get/set`) | Índice selecionado principal. Atribuir chama `SelectIndex(value)`. |
| `SelectedItem` | `ListItem?` | `null` (`public get`) | Item no índice `SelectedIndex`, ou `null`. |
| `SelectedItems` | `IReadOnlyList<ListItem>` | Vazia (`public get`) | Todos os itens cujo `IsSelected` é `true` (útil em `ListSelectionMode.Multiple`). |
| `HoveredItemIndex` | `int` | `-1` (`public get; internal set`) | Índice do item atualmente sob o ponteiro do mouse. |
| `IsVerticalScrollbarHovered` | `bool` | `false` (`public get; internal set`) | Indica se o ponteiro está sobre a barra de rolagem vertical. |
| `ScrollY` | `float` | `0f` (`public get/set`) | Deslocamento vertical atual de rolagem (limitado entre `0` e `MaxScrollY`). |
| `MaxScrollY` | `float` | `0f` (`public get; private set`) | Deslocamento vertical máximo calculado. |
| `HasVerticalScrollbar` | `bool` | `false` (`public get`) | Retorna `true` quando `MaxScrollY > 0.5f`. |

### Eventos

| Nome | Tipo | Acesso | Descrição |
| --- | --- | --- | --- |
| `OnItemSelected` | `Action<ListItem, int>?` | `public event` | Disparado quando um item passa a ficar selecionado, informando o `ListItem` e seu índice. |
| `OnItemDoubleClick` | `Action<ListItem, int>?` | `public event` | Disparado quando ocorre duplo clique em um item habilitado. |
| `OnSelectionChanged` | `Action<IReadOnlyList<ListItem>>?` | `public event` | Disparado sempre que a seleção muda (incluindo limpeza de seleção), entregando todos os `SelectedItems`. |

---

## Métodos

### `GetHeaderHeight`

```csharp
public float GetHeaderHeight()
```

- **Para que serve**: Retorna a altura do cabeçalho da lista (`34f` se `Title` não estiver vazio/branco, ou `0f` caso contrário).
- **Parâmetros**: Nenhum.
- **Retorno**: `float`.
- **Como usar**:

```csharp
float headerH = list.GetHeaderHeight();
```

---

### `GetContentRect`

```csharp
public RectF GetContentRect()
```

- **Para que serve**: Retorna o retângulo da área útil onde os itens são renderizados, descontando a altura do cabeçalho e a largura da barra de rolagem vertical (quando presente).
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF`.
- **Como usar**:

```csharp
RectF contentArea = list.GetContentRect();
```

---

### `GetItemRect`

```csharp
public RectF GetItemRect(int index)
```

- **Para que serve**: Calcula o retângulo do item no índice especificado levando em conta `ScrollY`. Retorna retângulo zerado se `index` estiver fora dos limites.
- **Parâmetros**:
  - `index` (`int`): Índice do item na coleção `Items`.
- **Retorno**: `RectF`.
- **Como usar**:

```csharp
RectF firstRect = list.GetItemRect(0);
```

---

### `GetVerticalScrollbarTrackRect`

```csharp
public RectF GetVerticalScrollbarTrackRect()
```

- **Para que serve**: Retorna o retângulo da trilha da barra de rolagem vertical, ou retângulo zerado se `!HasVerticalScrollbar`.
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF`.
- **Como usar**:

```csharp
RectF track = list.GetVerticalScrollbarTrackRect();
```

---

### `GetVerticalScrollbarThumbRect`

```csharp
public RectF GetVerticalScrollbarThumbRect()
```

- **Para que serve**: Calcula o retângulo do polegar (thumb) da barra de rolagem vertical proporcionalmente à área visível e à posição `ScrollY`, ou retângulo zerado se `!HasVerticalScrollbar`.
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF`.
- **Como usar**:

```csharp
RectF thumb = list.GetVerticalScrollbarThumbRect();
```

---

### `HitTestItem`

```csharp
public int HitTestItem(float localX, float localY)
```

- **Para que serve**: Identifica o índice do item localizado sob a coordenada `(localX, localY)` relativa à página/painel, considerando o cabeçalho e o `ScrollY`.
- **Parâmetros**:
  - `localX` (`float`): Coordenada X local.
  - `localY` (`float`): Coordenada Y local.
- **Retorno**: `int` — índice do item atingido, ou `-1` se fora do conteúdo ou sem item naquela posição.
- **Como usar**:

```csharp
int idx = list.HitTestItem(mouseX, mouseY);
if (idx >= 0)
    Console.WriteLine($"Mouse sobre: {list.Items[idx].Text}");
```

---

### `AddItem`

```csharp
public ListItem AddItem(ListItem item)
public ListItem AddItem(string text, string? subtitle = null, string? icon = null, string? badge = null, object? tag = null)
```

- **Para que serve**: Adiciona um novo item ao final da lista, atualiza os limites de rolagem (`UpdateScrollBounds`) e solicita redesenho.
- **Parâmetros**:
  - Sobrecarga 1: `item` (`ListItem`) — instância já criada (lança `ArgumentNullException` se `null`).
  - Sobrecarga 2: `text` (`string`), `subtitle` (`string?`), `icon` (`string?`), `badge` (`string?`), `tag` (`object?`).
- **Retorno**: `ListItem` — referência ao item adicionado.
- **Como usar**:

```csharp
list.AddItem(new ListItem("Relatório Anual", "PDF • 2.4 MB", "📄", "Novo"));
list.AddItem("Notas da Reunião", subtitle: "Atualizado hoje", badge: "3");
```

---

### `RemoveItem`

```csharp
public bool RemoveItem(ListItem item)
```

- **Para que serve**: Procura e remove a instância de `ListItem` informada, ajustando `SelectedIndex` e os limites de rolagem.
- **Parâmetros**:
  - `item` (`ListItem`): Item a remover.
- **Retorno**: `bool` — `true` se o item foi encontrado e removido; `false` caso contrário.
- **Como usar**:

```csharp
if (list.SelectedItem is not null)
    list.RemoveItem(list.SelectedItem);
```

---

### `RemoveAt`

```csharp
public bool RemoveAt(int index)
```

- **Para que serve**: Remove o item no índice informado. Se o item removido era o selecionado, define `SelectedIndex = -1`; se o índice removido era menor que `SelectedIndex`, decrementa `SelectedIndex`. Atualiza rolagem e invalida a visualização.
- **Parâmetros**:
  - `index` (`int`): Índice do item a remover.
- **Retorno**: `bool` — `true` se o índice era válido e foi removido; `false` caso contrário.
- **Como usar**:

```csharp
list.RemoveAt(0);
```

---

### `ClearItems`

```csharp
public void ClearItems()
```

- **Para que serve**: Remove todos os itens da lista, redefine `SelectedIndex = -1` e `ScrollY = 0f`, atualiza os limites de rolagem e invalida a visualização.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
list.ClearItems();
```

---

### `SelectIndex`

```csharp
public void SelectIndex(int index, bool toggleInMultiMode = false)
```

- **Para que serve**: Altera a seleção da lista:
  - Ignorado se `SelectionMode == ListSelectionMode.None`.
  - Se `index` estiver fora dos limites (`< 0` ou `>= Items.Count`), desmarca todos os itens, define `SelectedIndex = -1` e dispara `OnSelectionChanged`.
  - Ignorado se o item alvo estiver desabilitado (`!target.IsEnabled`).
  - Se `SelectionMode == Multiple` e `toggleInMultiMode == true`, alterna apenas o `IsSelected` do item alvo; caso contrário, marca somente `index`.
  - Rola automaticamente (`EnsureIndexVisible`), invalida o componente e dispara `OnItemSelected` (se o alvo ficou selecionado) e `OnSelectionChanged`.
- **Parâmetros**:
  - `index` (`int`): Índice a selecionar (ou `-1` para limpar seleção).
  - `toggleInMultiMode` (`bool`, padrão `false`): No modo `Multiple`, alterna o estado do item em vez de substituir a seleção.
- **Retorno**: `void`.
- **Como usar**:

```csharp
list.SelectIndex(2);                          // Seleciona apenas o item 2
list.SelectIndex(3, toggleInMultiMode: true); // Alterna o item 3 no modo Multiple
list.SelectIndex(-1);                         // Limpa toda a seleção
```

---

### `RaiseItemDoubleClick` (`internal`)

```csharp
internal void RaiseItemDoubleClick(int index)
```

- **Para que serve**: Método interno chamado pelo sistema de entrada para disparar `OnItemDoubleClick` quando o usuário clica duas vezes em um item válido e habilitado.
- **Parâmetros**:
  - `index` (`int`): Índice do item clicado duas vezes.
- **Retorno**: `void`.
- **Como usar** *(uso interno do framework)*:

```csharp
list.RaiseItemDoubleClick(clickedIndex);
```

---

### `SelectNext`

```csharp
public void SelectNext()
```

- **Para que serve**: Seleciona o próximo item habilitado após `SelectedIndex` (ou o primeiro item habilitado se nada estiver selecionado). Não faz nada se a lista estiver vazia ou em `ListSelectionMode.None`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
list.SelectNext();
```

---

### `SelectPrevious`

```csharp
public void SelectPrevious()
```

- **Para que serve**: Seleciona o item habilitado imediatamente anterior a `SelectedIndex` (ou o último item habilitado se nada estiver selecionado).
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
list.SelectPrevious();
```

---

### `EnsureIndexVisible`

```csharp
public void EnsureIndexVisible(int index)
```

- **Para que serve**: Ajusta `ScrollY` (caso necessário) para garantir que o item no índice informado esteja completamente visível dentro da área útil da lista.
- **Parâmetros**:
  - `index` (`int`): Índice do item a tornar visível.
- **Retorno**: `void`.
- **Como usar**:

```csharp
list.EnsureIndexVisible(list.Items.Count - 1); // Rola até o último item
```

---

### `ScrollBy`

```csharp
public void ScrollBy(float deltaY)
```

- **Para que serve**: Desloca a rolagem vertical somando `deltaY` a `ScrollY` (quando `MaxScrollY > 0`).
- **Parâmetros**:
  - `deltaY` (`float`): Quantidade de pixels lógicos para rolar (positivo desce, negativo sobe).
- **Retorno**: `void`.
- **Como usar**:

```csharp
list.ScrollBy(60f);  // Rola para baixo
list.ScrollBy(-60f); // Rola para cima
```

---

### `UpdateScrollBounds` (`internal`)

```csharp
internal void UpdateScrollBounds()
```

- **Para que serve**: Recalcula `MaxScrollY` com base na quantidade de itens, `ItemHeight`, altura do cabeçalho e `Bounds.Height`, mantendo `ScrollY` dentro do intervalo válido `[0, MaxScrollY]`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar** *(uso interno do layout/renderizador)*:

```csharp
list.UpdateScrollBounds();
```

---

### `Dispose`

```csharp
public override void Dispose()
```

- **Para que serve**: Limpa todas as assinaturas de eventos (`OnItemSelected`, `OnItemDoubleClick`, `OnSelectionChanged`), esvazia `_items` e chama `base.Dispose()`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
list.Dispose();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.ThemeManager;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Lista de Tarefas", width: 520, height: 380);

    var lblInfo = api.CreateText(page, "Selecione uma tarefa", x: 24, y: 316, width: 460, fontSize: 14);

    var taskList = api.CreateList(page, new ListOptions
    {
        X = 24,
        Y = 20,
        Width = 340,
        Height = 280,
        Title = "Pendências do Sprint",
        SelectionMode = ListSelectionMode.Multiple,
        ItemHeight = 46f,
        AlternatingRowColors = true,
        Items =
        [
            new ListItem("Implementar login", "Prioridade Alta", "🔐", "Hoje"),
            new ListItem("Revisar documentação", "Módulo Components", "📘", "Em revisão"),
            new ListItem("Testes de regressão", "Linux e macOS", "🧪", "Pendente")
        ],
        OnSelectionChanged = selected =>
        {
            lblInfo.Text = $"Selecionados ({selected.Count}): " +
                           string.Join(", ", selected.Select(i => i.Text));
        },
        OnItemDoubleClick = (item, idx) =>
        {
            api.ShowToast(page, $"Abrindo tarefa: {item.Text}", ToastType.Info);
        }
    });

    int counter = 4;
    api.CreateButton(page, "Adicionar", x: 380, y: 20, width: 116, height: 36, onClick: () =>
    {
        taskList.AddItem($"Tarefa #{counter++}", "Criada agora", "✨", "Nova");
        taskList.EnsureIndexVisible(taskList.Items.Count - 1);
    });

    api.CreateButton(page, "Remover", x: 380, y: 68, width: 116, height: 36, onClick: () =>
    {
        if (taskList.SelectedIndex >= 0)
            taskList.RemoveAt(taskList.SelectedIndex);
    });
});
```
