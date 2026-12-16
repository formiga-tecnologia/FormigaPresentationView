# FormigaToolBar

- **Finalidade:** Barra de ferramentas horizontal com botões de ícones vetoriais clicáveis, rótulos opcionais, estado alternável (`IsToggled`), separadores verticais e tooltips.
- **Namespace:** `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte:** `APIFormiga/Components/FormigaToolBar.cs`
- **Herança / Interfaces:** `FormigaToolBar : FormigaView` (`public sealed class`)

---

## Visão Geral

`FormigaToolBar` oferece uma barra de ações rápidas composta por botões (`ToolBarItem`) com ícones vetoriais embutidos (como `"new"`, `"open"`, `"save"`, `"refresh"`, `"zoom-in"`, `"zoom-out"`, `"settings"`, `"copy"`, `"paste"`, `"trash"`, etc.) ou glifos de texto. Cada item pode exibir um tooltip ao passar o mouse, mostrar texto ao lado do ícone (`ShowLabel = true`), manter estado pressionado/ativo (`IsToggled`) ou atuar como separador vertical (`ToolBarItem.Separator()`).

É normalmente posicionada logo abaixo da `FormigaMenuBar` (o padrão de `ToolBarOptions.Y` é `30f`), mas pode ser colocada em qualquer página ou `FormigaPanel`.

---

## Tipos Auxiliares, Opções e Enums

### Classe `ToolBarItem`

Representa um botão de ícone ou uma divisória vertical dentro da `FormigaToolBar`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Id` | `string` | `string.Empty` | Identificador opcional do item. |
| `Icon` | `string` | `"star"` | Nome de ícone vetorial embutido (`"new"`, `"open"`, `"save"`, `"controls"`, `"theme"`, `"refresh"`, `"zoom-in"`, `"zoom-out"`, `"info"`, `"settings"`, `"copy"`, `"paste"`, `"trash"`, `"image"`, `"reset"`, `"check"`, `"star"`) ou glifo de texto. |
| `Text` | `string` | `string.Empty` | Texto curto opcional exibido ao lado do ícone quando `ShowLabel` for `true`. |
| `Tooltip` | `string` | `string.Empty` | Dica flutuante exibida ao passar o mouse sobre o item. |
| `ShowLabel` | `bool` | `false` | Quando `true` e `Text` não estiver em branco, exibe o rótulo ao lado do ícone. |
| `IsSeparator` | `bool` | `false` | Quando `true`, renderiza uma divisória vertical de `10f` de largura em vez de botão. |
| `IsEnabled` | `bool` | `true` | Indica se o botão está habilitado. |
| `IsToggled` | `bool` | `false` | Indica estado alternado/ativo do botão de ferramenta. |
| `IconColor` | `FormigaColor?` | `null` | Cor de destaque personalizada para o ícone. |
| `OnClick` | `Action?` | `null` | Ação executada ao clicar no botão. |

**Método de fábrica:**
- `public static ToolBarItem Separator()` — Retorna um `ToolBarItem` com `IsSeparator = true` e `IsEnabled = false`.

### Classe `ToolBarOptions`

Opções de criação da barra de ferramentas via `new FormigaToolBar(options)` ou `api.CreateToolBar(page, options, parentPanel)`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `X` | `float` | `0f` | Posição X inicial. |
| `Y` | `float` | `30f` | Posição Y inicial (padrão posicionado abaixo de uma `FormigaMenuBar` de `30f`). |
| `Width` | `float` | `600f` | Largura inicial. |
| `Height` | `float` | `42f` | Altura da barra de ferramentas. |
| `ItemSize` | `float` | `32f` | Tamanho base (largura/altura) de cada botão de ícone (mínimo garantido: `22f`). |
| `Spacing` | `float` | `6f` | Espaçamento horizontal entre itens (mínimo garantido: `2f`). |
| `HorizontalAlignment` | `HorizontalAlignment` | `HorizontalAlignment.Stretch` | Alinhamento horizontal no contêiner. |
| `VerticalAlignment` | `VerticalAlignment` | `VerticalAlignment.Top` | Alinhamento vertical no contêiner. |
| `Margin` | `Thickness` | `Thickness.Zero` | Margens externas. |
| `BackgroundColor` | `FormigaColor?` | `null` | Cor de fundo customizada. |
| `BorderColor` | `FormigaColor?` | `null` | Cor de borda customizada. |
| `Opacity` | `float` | `1f` | Opacidade inicial (`0f` a `1f`). |
| `Items` | `List<ToolBarItem>` | `new()` | Lista inicial de botões/separadores da barra. |

---

## Construtores

### `FormigaToolBar(ToolBarOptions? options = null)`

```csharp
public FormigaToolBar(ToolBarOptions? options = null)
```

- **Parâmetros:**
  - `options`: Configurações iniciais opcionais. Se `null`, configura altura `42f`, alinhamento horizontal `Stretch` e vertical `Top`.
- **Comportamento:** Aplica as dimensões, alinhamento, `ItemSize` (mínimo `22f`), `Spacing` (mínimo `2f`), cores, opacidade e adiciona os itens de `options.Items`.
- **Exemplo:**
```csharp
var toolBar = new FormigaToolBar(new ToolBarOptions
{
    Y = 30f,
    Height = 42f,
    ItemSize = 32f,
    Items =
    [
        new ToolBarItem { Icon = "new", Tooltip = "Novo", OnClick = () => { } },
        new ToolBarItem { Icon = "save", Text = "Salvar", ShowLabel = true, Tooltip = "Salvar arquivo" }
    ]
});
```

---

## Propriedades e Eventos

### Propriedades

| Nome | Tipo | Acesso / Padrão | Descrição |
| --- | --- | --- | --- |
| `Items` | `IList<ToolBarItem>` | `get` | Coleção mutável dos itens da barra de ferramentas. |
| `ItemSize` | `float` | `get; set;` (`32f`) | Dimensão base dos botões de ícone. |
| `Spacing` | `float` | `get; set;` (`6f`) | Espaçamento horizontal entre itens consecutivos. |
| `HoveredItemIndex` | `int` | `get; internal set;` (`-1`) | Índice do botão atualmente sob o cursor do mouse. |
| `PressedItemIndex` | `int` | `get; internal set;` (`-1`) | Índice do botão atualmente pressionado. |
| `BackgroundColor` | `FormigaColor?` | `get; set;` (`null`) | Cor de fundo customizada; invalida a renderização ao alterar. |
| `BorderColor` | `FormigaColor?` | `get; set;` (`null`) | Cor da borda customizada; invalida a renderização ao alterar. |

*(Esta classe não declara eventos próprios; os cliques são disparados via `ToolBarItem.OnClick`.)*

---

## Métodos

### `AddItem`

```csharp
public void AddItem(ToolBarItem item)
```

- **Para que serve:** Adiciona um novo `ToolBarItem` (botão ou separador) ao final da barra de ferramentas e invalida a view para re-renderização.
- **Parâmetros:** `item` — Instância não nula de `ToolBarItem`.
- **Retorno:** `void`.
- **Como usar:**
```csharp
toolBar.AddItem(ToolBarItem.Separator());
toolBar.AddItem(new ToolBarItem
{
    Id = "refresh",
    Icon = "refresh",
    Tooltip = "Recarregar dados",
    OnClick = () => api.ShowToast(page, "Dados atualizados!", ToastType.Success)
});
```

---

### `GetItemRect`

```csharp
public RectF GetItemRect(int index)
```

- **Para que serve:** Calcula o retângulo clicável do item no índice `index`. Separadores possuem largura `10f`; botões com `ShowLabel == true` e texto não vazio têm largura expandida (`itemH + 8f + item.Text.Length * 7.2f`); botões apenas com ícone são quadrados (`itemH × itemH`).
- **Parâmetros:** `index` — Índice baseado em zero na coleção `Items`.
- **Retorno:** `RectF` do item ou `RectF(0, 0, 0, 0)` se `index` estiver fora dos limites.
- **Como usar:**
```csharp
RectF saveBtnRect = toolBar.GetItemRect(0);
```

---

### `HitTestItem`

```csharp
public int HitTestItem(float x, float y)
```

- **Para que serve:** Identifica qual botão clicável (ignorando separadores) contém o ponto `(x, y)`.
- **Parâmetros:** `x`, `y` — Coordenadas do ponto.
- **Retorno:** Índice do botão atingido ou `-1` se nenhum botão estiver nessa posição.
- **Como usar:**
```csharp
int index = toolBar.HitTestItem(mouseX, mouseY);
if (index >= 0 && toolBar.Items[index].IsEnabled)
    toolBar.Items[index].OnClick?.Invoke();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.ThemeManager;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Ferramentas", width: 860, height: 520);
    var status = api.CreateText(page, "Clique em um botão da barra de ferramentas.", x: 20, y: 90, width: 500);

    ToolBarItem toggleGrid = null!;
    toggleGrid = new ToolBarItem
    {
        Id = "grid",
        Icon = "controls",
        Text = "Grade",
        ShowLabel = true,
        Tooltip = "Ativar/Desativar grade",
        OnClick = () =>
        {
            toggleGrid.IsToggled = !toggleGrid.IsToggled;
            status.Text = $"Grade {(toggleGrid.IsToggled ? "ativada" : "desativada")}";
            api.UpdateView();
        }
    };

    var toolBar = api.CreateToolBar(page, new ToolBarOptions
    {
        Y = 0f,
        Height = 44f,
        ItemSize = 32f,
        Spacing = 8f,
        Items =
        [
            new ToolBarItem
            {
                Icon = "new",
                Tooltip = "Novo arquivo",
                OnClick = () => status.Text = "Ação: Novo arquivo"
            },
            new ToolBarItem
            {
                Icon = "open",
                Tooltip = "Abrir arquivo",
                OnClick = () => status.Text = "Ação: Abrir arquivo"
            },
            new ToolBarItem
            {
                Icon = "save",
                Text = "Salvar",
                ShowLabel = true,
                IconColor = FormigaColor.FromHex("#10B981"),
                Tooltip = "Salvar alterações",
                OnClick = () => api.ShowToast(page, "Alterações salvas!", ToastType.Success)
            },
            ToolBarItem.Separator(),
            toggleGrid
        ]
    });

    // Adicionando botão extra dinamicamente
    toolBar.AddItem(new ToolBarItem
    {
        Icon = "trash",
        IconColor = FormigaColor.FromHex("#EF4444"),
        Tooltip = "Limpar",
        OnClick = () => status.Text = "Conteúdo limpo."
    });
});
```
