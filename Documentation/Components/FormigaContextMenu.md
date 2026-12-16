# FormigaContextMenu

- **Finalidade:** Menu de contexto flutuante exibido ao clicar com o botão direito do mouse sobre uma página (`FormigaPage`) ou sobre um componente específico (`FormigaView`).
- **Namespace:** `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte:** `APIFormiga/Components/FormigaContextMenu.cs`
- **Herança / Interfaces:** `FormigaContextMenu` (`public sealed class`, não herda de `FormigaView`)

---

## Visão Geral

`FormigaContextMenu` representa um menu suspenso flutuante reutilizável que usa a mesma estrutura `MenuOption` definida em `FormigaMenuBar.cs` (com suporte a texto, ícone, atalho, estado `IsChecked`, `IsEnabled`, separadores e `OnClick`).

Diferentemente de componentes fixos na árvore de layout, `FormigaContextMenu` é exibido como camada sobreposta (`rootPage.ActiveContextMenu`) na coordenada do clique com o botão direito, reposicionando-se automaticamente caso ultrapasse as bordas direita ou inferior da janela (`ComputeBounds`). Ele pode ser vinculado estaticamente via `api.CreateContextMenu(page, options)` ou `api.CreateContextMenu(view, options)`, ou construído dinamicamente via `api.OnRightClickMenu(view, args => ...)` ou `menu.Show(...)`.

---

## Tipos Auxiliares, Opções e Enums

### Classe `ContextMenuOptions`

Opções de criação do menu de contexto via `new FormigaContextMenu(options)` ou `api.CreateContextMenu(...)`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Items` | `List<MenuOption>` | `new()` | Lista de opções (`MenuOption`) e separadores exibidos no menu. |
| `MinWidth` | `float` | `195f` | Largura mínima do menu (valor mínimo garantido: `130f`). |
| `ItemHeight` | `float` | `30f` | Altura de cada opção clicável (valor mínimo garantido: `24f`). |
| `CornerRadius` | `float?` | `null` | Raio de arredondamento opcional do painel do menu. |
| `BackgroundColor` | `FormigaColor?` | `null` | Cor de fundo customizada. |
| `TextColor` | `FormigaColor?` | `null` | Cor de texto customizada. |
| `HoverColor` | `FormigaColor?` | `null` | Cor de destaque ao passar o mouse sobre uma opção. |
| `BorderColor` | `FormigaColor?` | `null` | Cor da borda customizada. |

*(Nota: o tipo `MenuOption` utilizado em `Items` está documentado em [`FormigaMenuBar.md`](./FormigaMenuBar.md).)*

---

## Construtores

### `FormigaContextMenu(ContextMenuOptions? options = null)`

```csharp
public FormigaContextMenu(ContextMenuOptions? options = null)
```

- **Parâmetros:**
  - `options`: Configurações iniciais opcionais. Se `null`, utiliza os valores padrão (`MinWidth = 195f`, `ItemHeight = 30f`, lista vazia).
- **Comportamento:** Aplica os limites mínimos (`MinWidth >= 130f`, `ItemHeight >= 24f`), copia estilos customizados e adiciona os itens de `options.Items`.
- **Exemplo:**
```csharp
var contextMenu = new FormigaContextMenu(new ContextMenuOptions
{
    MinWidth = 210f,
    Items =
    [
        new MenuOption { Text = "Copiar", Shortcut = "Ctrl+C", OnClick = () => { } },
        MenuOption.Separator(),
        new MenuOption { Text = "Excluir", OnClick = () => { } }
    ]
});
```

---

## Constantes, Propriedades e Eventos

### Constantes

| Nome | Tipo | Valor | Descrição |
| --- | --- | --- | --- |
| `SeparatorHeight` | `const float` | `10f` | Altura reservada para cada opção separadora (`IsSeparator == true`). |
| `PaddingY` | `const float` | `6f` | Preenchimento vertical superior e inferior interno do menu. |

### Propriedades

| Nome | Tipo | Acesso / Padrão | Descrição |
| --- | --- | --- | --- |
| `Items` | `IList<MenuOption>` | `get` | Coleção mutável de opções exibidas pelo menu de contexto. |
| `MinWidth` | `float` | `get; set;` (`195f`) | Largura mínima do menu. |
| `ItemHeight` | `float` | `get; set;` (`30f`) | Altura de cada opção clicável. |
| `CornerRadius` | `float?` | `get; set;` (`null`) | Raio de arredondamento opcional. |
| `BackgroundColor` | `FormigaColor?` | `get; set;` (`null`) | Cor de fundo customizada. |
| `TextColor` | `FormigaColor?` | `get; set;` (`null`) | Cor do texto customizada. |
| `HoverColor` | `FormigaColor?` | `get; set;` (`null`) | Cor de destaque em hover. |
| `BorderColor` | `FormigaColor?` | `get; set;` (`null`) | Cor da borda customizada. |
| `IsOpen` | `bool` | `get; internal set;` (`false`) | Indica se o menu está atualmente aberto na tela. |
| `Position` | `PointF` | `get; internal set;` (`default`) | Posição solicitada de abertura nas coordenadas lógicas da página raiz. |
| `Bounds` | `RectF` | `get; internal set;` (`default`) | Retângulo final calculado e contido dentro dos limites da janela. |
| `HoveredItemIndex` | `int` | `get; internal set;` (`-1`) | Índice da opção atualmente destacada pelo cursor. |
| `OwnerPage` | `FormigaPage?` | `get; internal set;` (`null`) | Página raiz na qual o menu foi aberto. |
| `TargetView` | `FormigaView?` | `get; internal set;` (`null`) | Componente alvo sobre o qual o usuário clicou com o botão direito (se houver). |

*(Esta classe não declara eventos próprios; cada opção executa seu respectivo `MenuOption.OnClick`.)*

---

## Métodos

### `AddOption`

```csharp
public void AddOption(MenuOption option)
```

- **Para que serve:** Adiciona uma nova `MenuOption` ao final da lista `Items`.
- **Parâmetros:** `option` — Opção não nula a adicionar.
- **Retorno:** `void`.
- **Como usar:**
```csharp
contextMenu.AddOption(MenuOption.Separator());
contextMenu.AddOption(new MenuOption
{
    Text = "Propriedades",
    Shortcut = "Alt+Enter",
    OnClick = () => api.ShowToast(page, "Exibindo propriedades...")
});
```

---

### `Show`

```csharp
public void Show(FormigaPage rootPage, float x, float y, FormigaView? targetView = null)
```

- **Para que serve:** Abre o menu de contexto na coordenada `(x, y)` de `rootPage`, calcula `Bounds` contido na janela via `ComputeBounds`, define `rootPage.ActiveContextMenu = this` e marca a página como suja (`MarkDirty`). Não abre se `Items` estiver vazia.
- **Parâmetros:**
  - `rootPage`: Página raiz onde o menu será renderizado (não nula).
  - `x`, `y`: Coordenadas lógicas onde o menu foi solicitado.
  - `targetView`: Componente alvo opcional clicado com o botão direito.
- **Retorno:** `void`.
- **Como usar:**
```csharp
contextMenu.Show(page, 250f, 180f, targetView: panel);
```

---

### `Hide`

```csharp
public void Hide()
```

- **Para que serve:** Fecha o menu de contexto caso `IsOpen` seja `true`, limpa `HoveredItemIndex`, desvincula `OwnerPage.ActiveContextMenu` (se apontar para esta instância) e marca a página para re-renderização.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**
```csharp
contextMenu.Hide();
```

---

### `ComputeBounds`

```csharp
public RectF ComputeBounds(float containerWidth, float containerHeight)
```

- **Para que serve:** Calcula o retângulo ideal do menu considerando `MinWidth`, largura estimada do texto e atalho de cada opção, `ItemHeight`, `SeparatorHeight` e `PaddingY`. Também ajusta `X` e `Y` para que o menu não ultrapasse `containerWidth - 6f` nem `containerHeight - 6f`.
- **Parâmetros:**
  - `containerWidth`: Largura da janela/contêiner.
  - `containerHeight`: Altura da janela/contêiner.
- **Retorno:** `RectF` com posição e tamanho finais.
- **Como usar:**
```csharp
RectF rect = contextMenu.ComputeBounds(page.Width, page.Height);
```

---

### `GetItemRect`

```csharp
public RectF GetItemRect(int index)
```

- **Para que serve:** Retorna o retângulo de uma opção específica dentro de `Bounds` quando o menu está aberto.
- **Parâmetros:** `index` — Índice baseado em zero na coleção `Items`.
- **Retorno:** `RectF` do item ou `RectF(0, 0, 0, 0)` se inválido.
- **Como usar:**
```csharp
RectF itemRect = contextMenu.GetItemRect(0);
```

---

### `HitTestItem`

```csharp
public int HitTestItem(float x, float y)
```

- **Para que serve:** Retorna o índice da opção clicável (ignorando separadores) localizada sob o ponto `(x, y)` enquanto o menu estiver aberto.
- **Parâmetros:** `x`, `y` — Coordenadas do ponto.
- **Retorno:** Índice da opção atingida ou `-1` se o menu estiver fechado ou o ponto estiver fora de qualquer opção válida.
- **Como usar:**
```csharp
int idx = contextMenu.HitTestItem(mouseX, mouseY);
if (idx >= 0 && contextMenu.Items[idx].IsEnabled)
{
    contextMenu.Items[idx].OnClick?.Invoke();
    contextMenu.Hide();
}
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.ThemeManager;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Menu de Contexto", width: 800, height: 500);
    var info = api.CreateText(page, "Clique com o botão direito na janela ou no painel abaixo.", x: 24, y: 24, width: 600);

    // 1. Menu de contexto padrão da página
    var pageMenu = api.CreateContextMenu(page, new ContextMenuOptions
    {
        MinWidth = 210f,
        Items =
        [
            new MenuOption { Text = "Atualizar Tela", Shortcut = "F5", OnClick = () => api.UpdateView() },
            MenuOption.Separator(),
            new MenuOption { Text = "Tema Escuro", OnClick = () => api.ThemeApp(ThemePreset.Dark) },
            new MenuOption { Text = "Tema Claro", OnClick = () => api.ThemeApp(ThemePreset.Light) }
        ]
    });

    // Adicionando opção extra à instância
    pageMenu.AddOption(new MenuOption
    {
        Text = "Fechar Aplicação",
        Shortcut = "Alt+F4",
        OnClick = () => api.StopApp()
    });

    // 2. Menu de contexto específico de um painel
    var card = api.CreatePanel(page, x: 24, y: 80, width: 320, height: 180,
        backgroundColor: FormigaColor.FromHex("#1E293B"), cornerRadius: 10f);

    api.CreateContextMenu(card, new ContextMenuOptions
    {
        Items =
        [
            new MenuOption
            {
                Text = "Destacar Cartão",
                OnClick = () =>
                {
                    card.BackgroundColor = FormigaColor.FromHex("#2563EB");
                    info.Text = "Cartão destacado via menu de contexto!";
                }
            },
            new MenuOption
            {
                Text = "Restaurar Cor",
                OnClick = () => card.BackgroundColor = FormigaColor.FromHex("#1E293B")
            }
        ]
    });

    // 3. Abertura programática via botão
    api.CreateButton(page, "Abrir Menu da Página", x: 24, y: 280, width: 200, height: 38, onClick: () =>
    {
        pageMenu.Show(page, 240f, 280f);
    });
});
```
