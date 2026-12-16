# FormigaTreeView

- **Finalidade**: Visualização hierárquica em árvore com múltiplos níveis expansíveis/recolhíveis, ícones, badges, linhas de hierarquia, rolagem vertical e navegação por teclado.
- **Namespace**: `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte**: `APIFormiga/Components/FormigaTreeView.cs`
- **Herança / Interfaces**: `FormigaView` (`IDisposable`)

---

## Visão Geral

`FormigaTreeView` exibe estruturas hierárquicas (como exploradores de arquivos, menus multinível, organogramas ou categorias) através de nós `TreeNode` aninhados. Os subníveis são expandidos ou recolhidos dinamicamente ao clicar no ícone de seta (chevron) ou no próprio nó (quando `ToggleOnNodeClick` é `true`), recalculando automaticamente a lista achatada de nós visíveis (`GetVisibleNodes`) e a barra de rolagem vertical.

---

## Tipos Auxiliares, Opções e Enums

### `TreeNode` (class)

Nó hierárquico que pode conter filhos em múltiplos níveis.

| Propriedade | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `Id` | `Guid` | `Guid.NewGuid()` (`public get`) | Identificador único do nó. |
| `Text` | `string` | `string.Empty` (`public get/set`) | Rótulo exibido para o nó. |
| `Icon` | `string?` | `null` (`public get/set`) | Ícone/símbolo textual exibido antes do texto. |
| `Badge` | `string?` | `null` (`public get/set`) | Etiqueta opcional exibida à direita do nó. |
| `Tag` | `object?` | `null` (`public get/set`) | Dados arbitrários associados ao nó. |
| `IsEnabled` | `bool` | `true` (`public get/set`) | Quando `false`, impede seleção e expansão/recolhimento do nó. |
| `IsExpanded` | `bool` | `false` (`public get/set`) | Indica se os filhos diretos deste nó estão visíveis. |
| `TextColor` | `FormigaColor?` | `null` (`public get/set`) | Cor de texto customizada para este nó. |
| `Parent` | `TreeNode?` | `null` (`public get; internal set`) | Referência ao nó pai (`null` para nós raiz). |
| `Children` | `IReadOnlyList<TreeNode>` | Vazia (`public get`) | Lista somente leitura dos nós filhos diretos. |
| `HasChildren` | `bool` | `false` (`public get`) | `true` quando `Children.Count > 0`. |

**Construtores e Métodos de `TreeNode`**:
- `public TreeNode()`
- `public TreeNode(string text, string? icon = null, bool isExpanded = false, string? badge = null, object? tag = null, IEnumerable<TreeNode>? children = null)`
- `public TreeNode AddChild(TreeNode child)` — define `child.Parent = this` e adiciona aos filhos (ignora autorreferência; lança `ArgumentNullException` se `null`).
- `public TreeNode AddChild(string text, string? icon = null, bool isExpanded = false, string? badge = null, object? tag = null)` — cria e adiciona um filho.
- `public bool RemoveChild(TreeNode child)` — remove o filho e limpa `child.Parent = null`.
- `public void ExpandAll()` — expande este nó (se `HasChildren`) e recursivamente todos os descendentes.
- `public void CollapseAll()` — recolhe este nó e recursivamente todos os descendentes.

### `TreeViewOptions` (class)

Opções de criação utilizadas em `FormigaAPI.CreateTreeView` ou no construtor de `FormigaTreeView`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Title` | `string` | `string.Empty` | Título opcional exibido no cabeçalho de `34f` px. |
| `Nodes` | `List<TreeNode>` | `new()` | Nós raiz iniciais da árvore. |
| `ItemHeight` | `float` | `30f` | Altura de cada linha visível (`22f..64f`). |
| `IndentWidth` | `float` | `20f` | Recuo horizontal em pixels por nível de profundidade (`12f..44f`). |
| `ShowLines` | `bool` | `true` | Desenha linhas guias conectando pais e filhos. |
| `ToggleOnNodeClick` | `bool` | `true` | Quando `true`, clicar em qualquer parte de um nó pai alterna expansão/recolhimento; quando `false`, apenas clicar no chevron ou dar duplo clique alterna. |
| `X` | `float` | `0f` | Coordenada X do componente. |
| `Y` | `float` | `0f` | Coordenada Y do componente. |
| `Width` | `float` | `280f` | Largura inicial. |
| `Height` | `float` | `280f` | Altura inicial. |
| `CornerRadius` | `float?` | `null` | Raio dos cantos arredondados. |
| `FontSize` | `float?` | `null` | Tamanho da fonte dos nós. |
| `Opacity` | `float` | `1f` | Opacidade (`0f` a `1f`). |
| `BackgroundColor` | `FormigaColor?` | `null` | Cor de fundo. |
| `BorderColor` | `FormigaColor?` | `null` | Cor da borda externa. |
| `SelectedColor` | `FormigaColor?` | `null` | Cor de destaque do nó selecionado. |
| `HoverColor` | `FormigaColor?` | `null` | Cor de realce ao passar o mouse. |
| `LineColor` | `FormigaColor?` | `null` | Cor das linhas de hierarquia. |
| `TextColor` | `FormigaColor?` | `null` | Cor padrão do texto dos nós. |
| `HorizontalAlignment` | `HorizontalAlignment` | `HorizontalAlignment.Left` | Alinhamento horizontal. |
| `VerticalAlignment` | `VerticalAlignment` | `VerticalAlignment.Top` | Alinhamento vertical. |
| `Margin` | `Thickness` | `Thickness.Zero` | Margens externas. |
| `OnNodeSelected` | `Action<TreeNode>?` | `null` | Callback disparado ao selecionar um nó. |
| `OnNodeExpanded` | `Action<TreeNode>?` | `null` | Callback disparado ao expandir um nó. |
| `OnNodeCollapsed` | `Action<TreeNode>?` | `null` | Callback disparado ao recolher um nó. |
| `OnNodeDoubleClick` | `Action<TreeNode>?` | `null` | Callback disparado no duplo clique sobre um nó habilitado. |

---

## Construtores

### `FormigaTreeView(TreeViewOptions? options = null)`

```csharp
public FormigaTreeView(TreeViewOptions? options = null)
```

- **Parâmetros**:
  - `options` (`TreeViewOptions?`, padrão `null`): Configurações iniciais de nós, recuo, linhas, estilo, layout e eventos.
- **Comportamento**: Aplica opções visuais e de layout, adiciona `options.Nodes` e inscreve `OnNodeSelected`, `OnNodeExpanded`, `OnNodeCollapsed` e `OnNodeDoubleClick`.
- **Exemplo**:

```csharp
// Via FormigaAPI
var tree = api.CreateTreeView(page, new TreeViewOptions
{
    X = 20,
    Y = 20,
    Width = 300,
    Height = 320,
    Title = "Projeto",
    Nodes =
    [
        new TreeNode("src", "📁", isExpanded: true, children:
        [
            new TreeNode("Program.cs", "📄"),
            new TreeNode("Components", "📁", children:
            [
                new TreeNode("FormigaTreeView.cs", "📄")
            ])
        ])
    ],
    OnNodeSelected = node => Console.WriteLine($"Selecionado: {node.Text}")
});

// Instanciação direta
var rawTree = new FormigaTreeView(new TreeViewOptions { ShowLines = true });
var root = rawTree.AddRootNode("Raiz", "🌳", isExpanded: true);
root.AddChild("Filho 1");
```

---

## Propriedades, Constantes e Eventos

### Constantes

| Nome | Tipo | Valor / Acesso | Descrição |
| --- | --- | --- | --- |
| `ScrollbarWidth` | `const float` | `10f` (`public`) | Largura da barra de rolagem vertical. |

### Propriedades

| Nome | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `CanFocus` | `bool` | `true` (`public override get`) | Indica que o componente pode receber foco. |
| `Title` | `string` | `string.Empty` (`public get/set`) | Título do cabeçalho da árvore. Recalcula rolagem. |
| `ItemHeight` | `float` | `30f` (`public get/set`) | Altura de cada linha (`22f..64f`). Recalcula rolagem. |
| `IndentWidth` | `float` | `20f` (`public get/set`) | Recuo por nível de profundidade (`12f..44f`). |
| `ShowLines` | `bool` | `true` (`public get/set`) | Exibe/oculta linhas de hierarquia. |
| `ToggleOnNodeClick` | `bool` | `true` (`public get/set`) | Controla se clicar no corpo de um nó pai alterna expansão/recolhimento. |
| `CornerRadius` | `float?` | `null` (`public get/set`) | Raio dos cantos arredondados. |
| `FontSize` | `float?` | `null` (`public get/set`) | Tamanho da fonte. |
| `BackgroundColor` | `FormigaColor?` | `null` (`public get/set`) | Cor de fundo. |
| `BorderColor` | `FormigaColor?` | `null` (`public get/set`) | Cor da borda. |
| `SelectedColor` | `FormigaColor?` | `null` (`public get/set`) | Cor do nó selecionado. |
| `HoverColor` | `FormigaColor?` | `null` (`public get/set`) | Cor de hover. |
| `LineColor` | `FormigaColor?` | `null` (`public get/set`) | Cor das linhas de hierarquia. |
| `TextColor` | `FormigaColor?` | `null` (`public get/set`) | Cor padrão do texto. |
| `Nodes` | `IReadOnlyList<TreeNode>` | Vazia (`public get`) | Lista somente leitura de nós raiz. |
| `SelectedNode` | `TreeNode?` | `null` (`public get/set`) | Nó atualmente selecionado. Atribuir delega para `SelectNode(value)`. |
| `HoveredVisibleIndex` | `int` | `-1` (`public get; internal set`) | Índice da linha visível sob o mouse. |
| `IsVerticalScrollbarHovered` | `bool` | `false` (`public get; internal set`) | Indica hover na barra de rolagem vertical. |
| `ScrollY` | `float` | `0f` (`public get/set`) | Deslocamento vertical (`0..MaxScrollY`). |
| `MaxScrollY` | `float` | `0f` (`public get; private set`) | Deslocamento máximo vertical. |
| `HasVerticalScrollbar` | `bool` | `false` (`public get`) | `true` quando `MaxScrollY > 0.5f`. |

### Eventos

| Nome | Tipo | Acesso | Descrição |
| --- | --- | --- | --- |
| `OnNodeSelected` | `Action<TreeNode>?` | `public event` | Disparado quando um novo nó não nulo é selecionado. |
| `OnNodeExpanded` | `Action<TreeNode>?` | `public event` | Disparado quando um nó é expandido via `ToggleNode` / `ExpandNode`. |
| `OnNodeCollapsed` | `Action<TreeNode>?` | `public event` | Disparado quando um nó é recolhido via `ToggleNode` / `CollapseNode`. |
| `OnNodeDoubleClick` | `Action<TreeNode>?` | `public event` | Disparado ao dar duplo clique em um nó habilitado. |

---

## Métodos

### `GetHeaderHeight`

```csharp
public float GetHeaderHeight()
```

- **Para que serve**: Retorna `34f` se `Title` não estiver vazio/branco, ou `0f` caso contrário.
- **Parâmetros**: Nenhum.
- **Retorno**: `float`.
- **Como usar**:

```csharp
float h = tree.GetHeaderHeight();
```

---

### `GetContentRect`

```csharp
public RectF GetContentRect()
```

- **Para que serve**: Retorna o retângulo útil da área de nós descontando o cabeçalho e a barra de rolagem vertical (quando ativa).
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF`.
- **Como usar**:

```csharp
RectF content = tree.GetContentRect();
```

---

### `GetVisibleNodes`

```csharp
public List<(TreeNode Node, int Depth)> GetVisibleNodes()
```

- **Para que serve**: Percorre a árvore em pré-ordem e retorna a lista achatada de todos os nós atualmente visíveis com sua respectiva profundidade (`Depth = 0` para raízes), descendo nos filhos somente quando `node.IsExpanded && node.HasChildren`.
- **Parâmetros**: Nenhum.
- **Retorno**: `List<(TreeNode Node, int Depth)>`.
- **Como usar**:

```csharp
var visible = tree.GetVisibleNodes();
foreach (var (node, depth) in visible)
    Console.WriteLine($"{new string(' ', depth * 2)}{node.Text}");
```

---

### `GetRowRect`

```csharp
public RectF GetRowRect(int visibleIndex)
```

- **Para que serve**: Calcula o retângulo da linha visível no índice `visibleIndex`, levando em conta `ItemHeight` e `ScrollY`.
- **Parâmetros**:
  - `visibleIndex` (`int`): Índice na lista retornada por `GetVisibleNodes()`.
- **Retorno**: `RectF`.
- **Como usar**:

```csharp
RectF rowRect = tree.GetRowRect(0);
```

---

### `GetChevronRect`

```csharp
public RectF GetChevronRect(int visibleIndex, int depth)
```

- **Para que serve**: Calcula o retângulo `18×18` do ícone de expansão/recolhimento (chevron) para uma linha visível na profundidade especificada.
- **Parâmetros**:
  - `visibleIndex` (`int`): Índice da linha visível.
  - `depth` (`int`): Nível de profundidade do nó.
- **Retorno**: `RectF`.
- **Como usar**:

```csharp
RectF chevron = tree.GetChevronRect(visibleIndex: 0, depth: 0);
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
RectF track = tree.GetVerticalScrollbarTrackRect();
```

---

### `GetVerticalScrollbarThumbRect`

```csharp
public RectF GetVerticalScrollbarThumbRect()
```

- **Para que serve**: Retorna o retângulo do polegar (thumb) da barra de rolagem vertical.
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF`.
- **Como usar**:

```csharp
RectF thumb = tree.GetVerticalScrollbarThumbRect();
```

---

### `HitTestVisibleRow`

```csharp
public int HitTestVisibleRow(float localX, float localY)
```

- **Para que serve**: Identifica o índice visível da linha sob `(localX, localY)` dentro da área de conteúdo, considerando `ScrollY`.
- **Parâmetros**:
  - `localX` (`float`): Coordenada X local.
  - `localY` (`float`): Coordenada Y local.
- **Retorno**: `int` — índice na lista `GetVisibleNodes()`, ou `-1`.
- **Como usar**:

```csharp
int visibleIdx = tree.HitTestVisibleRow(mouseX, mouseY);
```

---

### `AddRootNode`

```csharp
public TreeNode AddRootNode(TreeNode node)
public TreeNode AddRootNode(string text, string? icon = null, bool isExpanded = false, string? badge = null, object? tag = null)
```

- **Para que serve**: Adiciona um nó no nível raiz (`node.Parent = null`), atualiza limites de rolagem e invalida a visualização.
- **Parâmetros**:
  - Sobrecarga 1: `node` (`TreeNode`) — lança `ArgumentNullException` se `null`.
  - Sobrecarga 2: `text`, `icon`, `isExpanded`, `badge`, `tag`.
- **Retorno**: `TreeNode` — o nó raiz adicionado.
- **Como usar**:

```csharp
var docs = tree.AddRootNode("Documentos", "📁", isExpanded: true, badge: "2");
docs.AddChild("Manual.pdf", "📄");
docs.AddChild("Contrato.docx", "📄");
```

---

### `ClearNodes`

```csharp
public void ClearNodes()
```

- **Para que serve**: Remove todos os nós da árvore, limpa `SelectedNode`, zera `ScrollY`, atualiza limites de rolagem e invalida a visualização.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
tree.ClearNodes();
```

---

### `SelectNode`

```csharp
public void SelectNode(TreeNode? node)
```

- **Para que serve**: Seleciona o nó informado (ou limpa a seleção passando `null`). Ignora nós desabilitados (`!node.IsEnabled`) ou já selecionados. Redesenha e dispara `OnNodeSelected` quando `node` não é `null`.
- **Parâmetros**:
  - `node` (`TreeNode?`): Nó a selecionar ou `null`.
- **Retorno**: `void`.
- **Como usar**:

```csharp
tree.SelectNode(docs);
tree.SelectNode(null); // Remove seleção
```

---

### `ToggleNode`

```csharp
public void ToggleNode(TreeNode node)
```

- **Para que serve**: Alterna `node.IsExpanded` (somente se `node.HasChildren && node.IsEnabled`), atualiza limites de rolagem, invalida a visualização e dispara `OnNodeExpanded` ou `OnNodeCollapsed`.
- **Parâmetros**:
  - `node` (`TreeNode`): Nó alvo (lança `ArgumentNullException` se `null`).
- **Retorno**: `void`.
- **Como usar**:

```csharp
tree.ToggleNode(docs);
```

---

### `ExpandNode`

```csharp
public void ExpandNode(TreeNode node)
```

- **Para que serve**: Expande o nó informado (delegando a `ToggleNode`) caso tenha filhos e ainda esteja recolhido.
- **Parâmetros**:
  - `node` (`TreeNode`): Nó a expandir.
- **Retorno**: `void`.
- **Como usar**:

```csharp
tree.ExpandNode(docs);
```

---

### `CollapseNode`

```csharp
public void CollapseNode(TreeNode node)
```

- **Para que serve**: Recolhe o nó informado (delegando a `ToggleNode`) caso tenha filhos e esteja expandido.
- **Parâmetros**:
  - `node` (`TreeNode`): Nó a recolher.
- **Retorno**: `void`.
- **Como usar**:

```csharp
tree.CollapseNode(docs);
```

---

### `ExpandAll`

```csharp
public void ExpandAll()
```

- **Para que serve**: Expande recursivamente todos os nós da árvore, atualiza os limites de rolagem e invalida a tela. *(Não dispara `OnNodeExpanded` individualmente para cada nó.)*
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
tree.ExpandAll();
```

---

### `CollapseAll`

```csharp
public void CollapseAll()
```

- **Para que serve**: Recolhe recursivamente todos os nós da árvore, atualiza os limites de rolagem e invalida a tela.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
tree.CollapseAll();
```

---

### `HandleRowClick` (`internal`)

```csharp
internal void HandleRowClick(int visibleIndex, float localX, float localY, bool isDoubleClick)
```

- **Para que serve**: Método interno invocado pelo gerenciador de entrada ao clicar em uma linha visível. Seleciona o nó, alterna expansão ao clicar no chevron ou se `ToggleOnNodeClick` estiver ativo, e dispara `OnNodeDoubleClick` (alternando expansão se `!ToggleOnNodeClick`) em duplo clique no mesmo nó.
- **Parâmetros**:
  - `visibleIndex` (`int`): Índice na lista visível.
  - `localX` (`float`): Coordenada X local do clique.
  - `localY` (`float`): Coordenada Y local do clique.
  - `isDoubleClick` (`bool`): Indica se foi detectado duplo clique.
- **Retorno**: `void`.
- **Como usar** *(uso interno do framework)*:

```csharp
tree.HandleRowClick(visibleIdx, mouseX, mouseY, isDoubleClick: false);
```

---

### `SelectNextVisible`

```csharp
public void SelectNextVisible()
```

- **Para que serve**: Move a seleção para o próximo nó na lista `GetVisibleNodes()` e ajusta a rolagem automaticamente para mantê-lo visível.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
tree.SelectNextVisible();
```

---

### `SelectPreviousVisible`

```csharp
public void SelectPreviousVisible()
```

- **Para que serve**: Move a seleção para o nó anterior na lista `GetVisibleNodes()` e ajusta a rolagem automaticamente.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
tree.SelectPreviousVisible();
```

---

### `ScrollBy`

```csharp
public void ScrollBy(float deltaY)
```

- **Para que serve**: Desloca a rolagem vertical somando `deltaY` ao `ScrollY` atual.
- **Parâmetros**:
  - `deltaY` (`float`): Quantidade de pixels lógicos para rolar.
- **Retorno**: `void`.
- **Como usar**:

```csharp
tree.ScrollBy(45f);
```

---

### `UpdateScrollBounds` (`internal`)

```csharp
internal void UpdateScrollBounds()
```

- **Para que serve**: Recalcula `MaxScrollY` a partir de `GetVisibleNodes().Count * ItemHeight`, cabeçalho e `Bounds.Height`, mantendo `ScrollY` dentro do intervalo válido.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar** *(uso interno)*:

```csharp
tree.UpdateScrollBounds();
```

---

### `Dispose`

```csharp
public override void Dispose()
```

- **Para que serve**: Limpa os eventos (`OnNodeSelected`, `OnNodeExpanded`, `OnNodeCollapsed`, `OnNodeDoubleClick`), esvazia `_nodes` e chama `base.Dispose()`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
tree.Dispose();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Explorador Hierárquico", width: 520, height: 400);

    var lblInfo = api.CreateText(page, "Clique em um nó da árvore", x: 20, y: 344, width: 480, fontSize: 13);

    var rootApi = new TreeNode("APIFormiga", "📦", isExpanded: true, badge: "2", children:
    [
        new TreeNode("Components", "📁", isExpanded: true, children:
        [
            new TreeNode("FormigaList.cs", "📄"),
            new TreeNode("FormigaTableView.cs", "📄"),
            new TreeNode("FormigaTreeView.cs", "📄")
        ]),
        new TreeNode("Layout", "📁", children:
        [
            new TreeNode("LayoutConfig.cs", "📄"),
            new TreeNode("RectF.cs", "📄")
        ])
    ]);

    var tree = api.CreateTreeView(page, new TreeViewOptions
    {
        X = 20,
        Y = 20,
        Width = 340,
        Height = 310,
        Title = "Estrutura do Projeto",
        ShowLines = true,
        ToggleOnNodeClick = true,
        Nodes = [rootApi],
        OnNodeSelected = n => lblInfo.Text = $"Selecionado: {n.Text}",
        OnNodeExpanded = n => lblInfo.Text = $"Expandido: {n.Text}",
        OnNodeCollapsed = n => lblInfo.Text = $"Recolhido: {n.Text}"
    });

    api.CreateButton(page, "Expandir Tudo", x: 376, y: 20, width: 124, height: 36, onClick: () =>
    {
        tree.ExpandAll();
    });

    api.CreateButton(page, "Recolher Tudo", x: 376, y: 68, width: 124, height: 36, onClick: () =>
    {
        tree.CollapseAll();
    });
});
```
