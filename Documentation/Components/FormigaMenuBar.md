# FormigaMenuBar

- **Finalidade:** Barra de menu superior com itens clicáveis que expandem menus suspensos (dropdowns) com opções, atalhos, separadores e suporte integrado a controles de janela sem borda (`HideStandartMenu`).
- **Namespace:** `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte:** `APIFormiga/Components/FormigaMenuBar.cs`
- **Herança / Interfaces:** `FormigaMenuBar : FormigaView` (`public sealed class`)

---

## Visão Geral

`FormigaMenuBar` implementa a barra de menu clássica posicionada no topo de uma `FormigaPage`. Cada entrada de topo (`MenuBarItem`) pode abrir uma lista suspensa de `MenuOption` (com suporte a ícones, texto de atalho, estado marcado `IsChecked`, separadores e habilitação individual) ou executar uma ação direta via `OnClick`.

Quando a janela nativa está configurada com `HideStandartMenu = true` (ou quando `ShowWindowControls = true`), a `FormigaMenuBar` automaticamente exibe os botões de Minimizar, Maximizar/Restaurar e Fechar no canto direito e transforma o espaço livre da barra em região arrastável para mover a janela (`IsDragRegion`).

---

## Tipos Auxiliares, Opções e Enums

### Enum `MenuBarWindowButton`

Identifica os botões de controle de janela exibidos no canto direito da barra de menu.

| Valor | Valor Numérico | Descrição |
| --- | --- | --- |
| `None` | `0` | Nenhum botão de controle. |
| `Minimize` | `1` | Botão Minimizar janela. |
| `Maximize` | `2` | Botão Maximizar / Restaurar janela. |
| `Close` | `3` | Botão Fechar janela. |

### Classe `MenuOption`

Opção individual exibida dentro de um menu suspenso da `FormigaMenuBar` ou em um `FormigaContextMenu`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Text` | `string` | `string.Empty` | Texto da opção. |
| `Icon` | `string?` | `null` | Ícone opcional da opção. |
| `Shortcut` | `string?` | `null` | Texto informativo de atalho de teclado (ex.: `"Ctrl+S"`), exibido alinhado à direita. |
| `IsSeparator` | `bool` | `false` | Quando `true`, renderiza uma linha divisória não clicável. |
| `IsEnabled` | `bool` | `true` | Define se a opção pode ser acionada. |
| `IsChecked` | `bool` | `false` | Exibe marcação de seleção ativa na opção. |
| `OnClick` | `Action?` | `null` | Ação executada ao clicar na opção. |

**Método de fábrica:**
- `public static MenuOption Separator()` — Retorna um `MenuOption` com `IsSeparator = true` e `IsEnabled = false`.

### Classe `MenuBarItem`

Item de topo exibido horizontalmente na barra de menus (ex.: `"Arquivo"`, `"Editar"`, `"Ajuda"`).

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Text` | `string` | `string.Empty` | Texto exibido na barra superior. |
| `IsEnabled` | `bool` | `true` | Indica se o item de topo está habilitado. |
| `OnClick` | `Action?` | `null` | Ação opcional executada ao clicar no item de topo. |
| `Options` | `List<MenuOption>` | `new()` | Lista de opções exibidas no dropdown ao expandir este menu. |

### Classe `MenuBarOptions`

Opções de criação da barra de menu via `new FormigaMenuBar(options)` ou `api.CreateMenuBar(page, options)`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `X` | `float` | `0f` | Posição X inicial. |
| `Y` | `float` | `0f` | Posição Y inicial. |
| `Width` | `float` | `600f` | Largura inicial (normalmente esticada pelo alinhamento `Stretch`). |
| `Height` | `float` | `30f` | Altura da barra de menu. |
| `HorizontalAlignment` | `HorizontalAlignment` | `HorizontalAlignment.Stretch` | Alinhamento horizontal dentro da página. |
| `VerticalAlignment` | `VerticalAlignment` | `VerticalAlignment.Top` | Alinhamento vertical dentro da página. |
| `Margin` | `Thickness` | `Thickness.Zero` | Margens externas. |
| `FontSize` | `float?` | `null` | Tamanho de fonte customizado (padrão interno de cálculo: `13.5f`). |
| `BackgroundColor` | `FormigaColor?` | `null` | Cor de fundo da barra. |
| `TextColor` | `FormigaColor?` | `null` | Cor do texto dos itens. |
| `HoverColor` | `FormigaColor?` | `null` | Cor de destaque ao passar o mouse sobre itens/opções. |
| `DropdownBackgroundColor` | `FormigaColor?` | `null` | Cor de fundo do painel suspenso. |
| `Opacity` | `float` | `1f` | Opacidade inicial (`0f` a `1f`). |
| `ShowWindowControls` | `bool?` | `null` | Controla explicitamente os botões de janela; quando `null`, segue automaticamente `OwnerPage.IsNativeWindow && OwnerPage.HideStandartMenu`. |
| `Items` | `List<MenuBarItem>` | `new()` | Itens de topo iniciais da barra de menu. |

---

## Construtores

### `FormigaMenuBar(MenuBarOptions? options = null)`

```csharp
public FormigaMenuBar(MenuBarOptions? options = null)
```

- **Parâmetros:**
  - `options`: Configurações iniciais opcionais. Se `null`, inicializa com altura `30f`, `HorizontalAlignment.Stretch` e `VerticalAlignment.Top`.
- **Comportamento:** Aplica layout, cores, opacidade, `ShowWindowControls` e copia os itens de `options.Items`.
- **Exemplo:**
```csharp
var menuBar = new FormigaMenuBar(new MenuBarOptions
{
    Height = 32f,
    Items =
    [
        new MenuBarItem
        {
            Text = "Arquivo",
            Options =
            [
                new MenuOption { Text = "Novo", Shortcut = "Ctrl+N", OnClick = () => { } },
                MenuOption.Separator(),
                new MenuOption { Text = "Sair", Shortcut = "Alt+F4", OnClick = () => api.StopApp() }
            ]
        }
    ]
});
```

---

## Constantes, Propriedades e Eventos

### Constantes

| Nome | Tipo | Valor | Descrição |
| --- | --- | --- | --- |
| `OptionHeight` | `const float` | `30f` | Altura de cada opção clicável dentro do dropdown. |
| `SeparatorHeight` | `const float` | `10f` | Altura de um separador dentro do dropdown. |
| `DropdownPaddingY` | `const float` | `5f` | Preenchimento vertical superior e inferior do dropdown. |
| `MinDropdownWidth` | `const float` | `210f` | Largura mínima do painel suspenso. |
| `WindowButtonWidth` | `const float` | `38f` | Largura padrão de cada botão de controle de janela. |

### Propriedades

| Nome | Tipo | Acesso / Padrão | Descrição |
| --- | --- | --- | --- |
| `Items` | `IList<MenuBarItem>` | `get` | Coleção mutável dos itens de topo da barra de menu. |
| `OpenMenuIndex` | `int` | `get; internal set;` (`-1`) | Índice do menu suspenso atualmente aberto (`-1` se fechado). |
| `HoveredTopIndex` | `int` | `get; internal set;` (`-1`) | Índice do item de topo sob o cursor do mouse. |
| `HoveredOptionIndex` | `int` | `get; internal set;` (`-1`) | Índice da opção suspensa sob o cursor do mouse. |
| `HoveredWindowButton` | `MenuBarWindowButton` | `get; internal set;` (`None`) | Botão de janela sob o cursor. |
| `PressedWindowButton` | `MenuBarWindowButton` | `get; internal set;` (`None`) | Botão de janela pressionado no momento. |
| `ShowWindowControls` | `bool?` | `get; set;` (`null`) | Força exibir (`true`), ocultar (`false`) ou detectar automaticamente (`null`) os botões de janela. |
| `HasWindowControls` | `bool` | `get` | Retorna `true` se os botões de janela e a área arrastável estão ativos. |
| `IsExpanded` | `bool` | `get` | Retorna `true` se existe um menu aberto com pelo menos uma opção. |
| `FontSize` | `float?` | `get; set;` (`null`) | Tamanho de fonte customizado. |
| `BackgroundColor` | `FormigaColor?` | `get; set;` (`null`) | Cor de fundo da barra. |
| `TextColor` | `FormigaColor?` | `get; set;` (`null`) | Cor do texto. |
| `HoverColor` | `FormigaColor?` | `get; set;` (`null`) | Cor de destaque em hover. |
| `DropdownBackgroundColor` | `FormigaColor?` | `get; set;` (`null`) | Cor de fundo do painel suspenso. |

*(Esta classe não declara eventos próprios; os cliques são tratados via `MenuBarItem.OnClick` e `MenuOption.OnClick`.)*

---

## Métodos

### `AddMenu`

```csharp
public void AddMenu(MenuBarItem item)
```

- **Para que serve:** Adiciona um novo item de topo (`MenuBarItem`) à barra de menus e invalida a renderização.
- **Parâmetros:** `item` — Item de topo não nulo.
- **Retorno:** `void`.
- **Como usar:**
```csharp
menuBar.AddMenu(new MenuBarItem
{
    Text = "Ajuda",
    Options =
    [
        new MenuOption { Text = "Sobre", OnClick = () => api.ShowToast(page, "FormigaPresentationView v1.2") }
    ]
});
```

---

### `OpenMenu`

```csharp
public void OpenMenu(int index)
```

- **Para que serve:** Abre programaticamente o submenu suspenso correspondente ao `index` informado, resetando `HoveredOptionIndex`. Se o índice for inválido, chama `CloseMenu()`.
- **Parâmetros:** `index` — Índice baseado em zero do item de topo.
- **Retorno:** `void`.
- **Como usar:**
```csharp
menuBar.OpenMenu(0); // Abre o primeiro menu (ex.: "Arquivo")
```

---

### `CloseMenu`

```csharp
public void CloseMenu()
```

- **Para que serve:** Fecha qualquer submenu suspenso aberto, redefinindo `OpenMenuIndex` e `HoveredOptionIndex` para `-1` e invalidando a view se houve alteração.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**
```csharp
menuBar.CloseMenu();
```

---

### `GetTopItemRect`

```csharp
public RectF GetTopItemRect(int index)
```

- **Para que serve:** Calcula o retângulo clicável do item de topo no índice especificado, estimando a largura a partir do comprimento do texto e de `FontSize` (padrão `13.5f`, mínimo `52f`).
- **Parâmetros:** `index` — Índice do item de topo.
- **Retorno:** `RectF` do item ou `RectF(0, 0, 0, 0)` se inválido.
- **Como usar:**
```csharp
RectF fileMenuRect = menuBar.GetTopItemRect(0);
```

---

### `GetDropdownRect`

```csharp
public RectF GetDropdownRect(int menuIndex, RectF? containerBounds = null)
```

- **Para que serve:** Calcula o retângulo do painel suspenso para o menu `menuIndex`, somando alturas de opções e separadores e ajustando a largura conforme textos e atalhos. Quando `containerBounds` é informado, garante que o dropdown não ultrapasse as bordas direita e inferior do contêiner.
- **Parâmetros:**
  - `menuIndex`: Índice do menu de topo.
  - `containerBounds`: Retângulo opcional do contêiner para contenção.
- **Retorno:** `RectF` do painel suspenso ou `RectF(0, 0, 0, 0)` se inválido ou sem opções.
- **Como usar:**
```csharp
RectF container = new(0, 0, page.Width, page.Height);
RectF dropdown = menuBar.GetDropdownRect(0, container);
```

---

### `GetDropdownOptionRect`

```csharp
public RectF GetDropdownOptionRect(int menuIndex, int optionIndex, RectF? containerBounds = null)
```

- **Para que serve:** Calcula o retângulo de uma opção individual (`optionIndex`) dentro do dropdown do menu `menuIndex`.
- **Parâmetros:**
  - `menuIndex`: Índice do menu de topo.
  - `optionIndex`: Índice da opção na lista `Options`.
  - `containerBounds`: Retângulo opcional do contêiner.
- **Retorno:** `RectF` da opção ou `RectF(0, 0, 0, 0)`.
- **Como usar:**
```csharp
RectF optionRect = menuBar.GetDropdownOptionRect(0, 2);
```

---

### `GetWindowButtonRects`

```csharp
public (RectF MinimizeRect, RectF MaximizeRect, RectF CloseRect) GetWindowButtonRects()
```

- **Para que serve:** Calcula os retângulos dos botões Minimizar, Maximizar/Restaurar e Fechar alinhados ao canto direito da barra quando `HasWindowControls` for `true`.
- **Parâmetros:** Nenhum.
- **Retorno:** Tupla `(RectF MinimizeRect, RectF MaximizeRect, RectF CloseRect)`. Retorna `(default, default, default)` se os controles de janela não estiverem ativos.
- **Como usar:**
```csharp
var (minRect, maxRect, closeRect) = menuBar.GetWindowButtonRects();
```

---

### `HitTestWindowButton`

```csharp
public MenuBarWindowButton HitTestWindowButton(float x, float y)
```

- **Para que serve:** Verifica qual botão de controle de janela está sob o ponto `(x, y)`.
- **Parâmetros:** `x`, `y` — Coordenadas do ponto.
- **Retorno:** `MenuBarWindowButton` (`Minimize`, `Maximize`, `Close` ou `None`).
- **Como usar:**
```csharp
MenuBarWindowButton btn = menuBar.HitTestWindowButton(mouseX, mouseY);
```

---

### `IsDragRegion`

```csharp
public bool IsDragRegion(float x, float y)
```

- **Para que serve:** Indica se o ponto `(x, y)` pertence à região livre arrastável da barra de menu (quando `HasWindowControls` está ativo e o ponto não está sobre um item de topo nem sobre um botão de janela).
- **Parâmetros:** `x`, `y` — Coordenadas do ponto.
- **Retorno:** `true` se o clique nessa posição puder iniciar o arraste da janela nativa.
- **Como usar:**
```csharp
bool canDragWindow = menuBar.IsDragRegion(mouseX, mouseY);
```

---

### `HitTestTopItem`

```csharp
public int HitTestTopItem(float x, float y)
```

- **Para que serve:** Retorna o índice do item de topo sob o ponto `(x, y)`, respeitando a área reservada aos botões de controle de janela quando ativos.
- **Parâmetros:** `x`, `y` — Coordenadas do ponto.
- **Retorno:** Índice do item de topo ou `-1`.
- **Como usar:**
```csharp
int topIndex = menuBar.HitTestTopItem(mouseX, mouseY);
```

---

### `HitTestDropdownOption`

```csharp
public int HitTestDropdownOption(float x, float y, RectF? containerBounds = null)
```

- **Para que serve:** Retorna o índice da opção clicável (ignorando separadores) sob `(x, y)` no dropdown atualmente aberto (`OpenMenuIndex`).
- **Parâmetros:**
  - `x`, `y`: Coordenadas do ponto.
  - `containerBounds`: Retângulo opcional do contêiner.
- **Retorno:** Índice da opção ou `-1` se o menu estiver fechado ou o ponto estiver fora.
- **Como usar:**
```csharp
int optIdx = menuBar.HitTestDropdownOption(mouseX, mouseY);
```

---

### `HitTest`

```csharp
public override bool HitTest(float x, float y)
```

- **Para que serve:** Sobrescreve o teste de colisão de `FormigaView` para incluir tanto a barra superior (`Bounds`) quanto o painel suspenso aberto (`GetDropdownRect`) quando `IsExpanded` for `true`.
- **Parâmetros:** `x`, `y` — Coordenadas do ponto.
- **Retorno:** `true` se o ponto atingir a barra ou o dropdown ativo.
- **Como usar:**
```csharp
bool hitMenu = menuBar.HitTest(mouseX, mouseY);
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.ThemeManager;

FormigaAPI.Run(api =>
{
    api.HideStandartMenu = true; // Exibe Minimizar, Maximizar e Fechar na própria barra de menu

    var page = api.CreatePage("Editor Formiga", width: 920, height: 600);
    bool darkTheme = false;

    MenuOption themeOption = null!;
    themeOption = new MenuOption
    {
        Text = "Modo Escuro",
        Shortcut = "Ctrl+T",
        IsChecked = darkTheme,
        OnClick = () =>
        {
            darkTheme = !darkTheme;
            themeOption.IsChecked = darkTheme;
            api.ThemeApp(darkTheme ? ThemePreset.Dark : ThemePreset.Light);
        }
    };

    var menuBar = api.CreateMenuBar(page, new MenuBarOptions
    {
        Height = 32f,
        Items =
        [
            new MenuBarItem
            {
                Text = "Arquivo",
                Options =
                [
                    new MenuOption { Text = "Novo Documento", Shortcut = "Ctrl+N", OnClick = () => api.ShowToast(page, "Novo documento criado!") },
                    new MenuOption { Text = "Salvar", Shortcut = "Ctrl+S", OnClick = () => api.ShowToast(page, "Salvo com sucesso.", ToastType.Success) },
                    MenuOption.Separator(),
                    new MenuOption { Text = "Sair", Shortcut = "Alt+F4", OnClick = () => api.StopApp() }
                ]
            },
            new MenuBarItem
            {
                Text = "Exibir",
                Options = [themeOption]
            }
        ]
    });

    // Adicionando menu dinamicamente após a criação
    menuBar.AddMenu(new MenuBarItem
    {
        Text = "Ajuda",
        OnClick = () => api.ShowToast(page, "Documentação disponível em Documentation/.", ToastType.Info)
    });
});
```
