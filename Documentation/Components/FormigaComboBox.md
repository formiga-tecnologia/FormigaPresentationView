# FormigaComboBox

- **Finalidade**: Controle de caixa de combinação (ComboBox / dropdown) com lista suspensa rolável, posicionamento inteligente acima/abaixo e navegação por itens.
- **Namespace**: `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte**: `APIFormiga/Components/FormigaComboBox.cs`
- **Herança / Interfaces**: `public sealed class FormigaComboBox : FormigaView` (herda `IDisposable`)

---

## Visão Geral

`FormigaComboBox` exibe um campo compacto que, ao ser aberto (`IsOpen = true`), apresenta uma lista suspensa de itens textuais (`Items`) para escolha única.

Entre seus recursos principais estão:
- Posicionamento inteligente do dropdown em coordenadas de tela (`GetDropdownScreenRect`): abre abaixo do controle por padrão e inverte automaticamente para cima quando não há espaço suficiente na borda inferior da página, levando em conta o scroll de painéis ancestrais (`GetScreenBounds`).
- Rolagem interna do menu suspenso (`ScrollDropdown`, `MaxVisibleItems`, `ScrollIndex`) quando há mais itens do que o limite visível.
- Navegação programática (`SelectIndex`, `SelectNext`, `SelectPrevious`) e evento tipado `OnSelectionChanged(int index, string item)`.

---

## Tipos Auxiliares / Opções / Enums

### ComboBoxOptions

Classe de opções passada ao construtor de `FormigaComboBox` ou a `FormigaAPI.CreateComboBox(page, options, parentPanel)`.

| Propriedade | Tipo | Valor Padrão | Descrição |
| :--- | :--- | :--- | :--- |
| `Items` | `List<string>` | `new()` | Lista inicial de itens exibidos no dropdown. |
| `SelectedIndex` | `int` | `-1` | Índice inicial selecionado (`-1` significa nenhum item selecionado). |
| `Placeholder` | `string` | `"Selecione uma opção..."` | Texto exibido quando `SelectedIndex == -1`. |
| `MaxVisibleItems` | `int` | `6` | Quantidade máxima de itens visíveis simultaneamente no dropdown (mínimo efetivo `1`). |
| `X` | `float` | `0f` | Posição horizontal (`Layout.X`). |
| `Y` | `float` | `0f` | Posição vertical (`Layout.Y`). |
| `Width` | `float` | `220f` | Largura inicial (`Layout.Width`). |
| `Height` | `float` | `34f` | Altura inicial (`Layout.Height`). |
| `FontSize` | `float?` | `null` | Tamanho da fonte. |
| `CornerRadius` | `float?` | `null` | Raio dos cantos arredondados. |
| `BackgroundColor` | `FormigaColor?` | `null` | Cor de fundo da caixa principal. |
| `BorderColor` | `FormigaColor?` | `null` | Cor da borda. |
| `FontColor` | `FormigaColor?` | `null` | Cor do texto. |
| `Opacity` | `float` | `1f` | Opacidade do componente (`0f` a `1f`). |
| `HorizontalAlignment` | `HorizontalAlignment` | `HorizontalAlignment.Left` | Alinhamento horizontal no contêiner. |
| `VerticalAlignment` | `VerticalAlignment` | `VerticalAlignment.Top` | Alinhamento vertical no contêiner. |
| `Margin` | `Thickness` | `Thickness.Zero` | Margem externa do componente. |
| `OnSelectionChanged` | `Action<int, string>?` | `null` | Callback disparado quando um item válido é selecionado `(índice, texto)`. |

---

## Construtores

### FormigaComboBox(ComboBoxOptions? options = null)

```csharp
public FormigaComboBox(ComboBoxOptions? options = null)
```

- **Parâmetros**:
  - `options` (`ComboBoxOptions?`, opcional): configuração inicial de itens, seleção, aparência e layout. Quando `null`, cria uma ComboBox vazia sem seleção (`SelectedIndex = -1`).
- **Explicação**: Copia os itens de `options.Items`, valida `options.SelectedIndex` dentro do intervalo `[0, Items.Count - 1]` (caso contrário usa `-1`), garante `MaxVisibleItems >= 1`, aplica layout/estilo e registra `options.OnSelectionChanged`.
- **Como usar**:

```csharp
// Via FormigaAPI
var comboPais = api.CreateComboBox(page, new ComboBoxOptions
{
    Items = new List<string> { "Brasil", "Portugal", "Argentina", "Chile" },
    SelectedIndex = 0,
    X = 24,
    Y = 24,
    Width = 240,
    OnSelectionChanged = (idx, texto) => Console.WriteLine($"Selecionado [{idx}]: {texto}")
});

// Instanciação direta
var comboDireto = new FormigaComboBox(new ComboBoxOptions
{
    Placeholder = "Escolha a porta...",
    Items = new List<string> { "COM1", "COM2", "COM3" }
});
api.AddToPanel(panel, comboDireto);
```

---

## Propriedades, Constantes e Eventos

### Constantes

| Nome | Tipo | Valor | Descrição |
| :--- | :--- | :--- | :--- |
| `ItemHeight` | `public const float` | `30f` | Altura fixa em pixels lógicos de cada linha no menu dropdown. |

### Propriedades

Além das propriedades herdadas de [`FormigaView`](./FormigaView.md):

| Nome | Tipo | Padrão / Acesso | Descrição |
| :--- | :--- | :--- | :--- |
| `CanFocus` | `bool` | `true` (`override get`) | Permite receber foco de teclado e mouse. |
| `Items` | `IList<string>` | Lista vazia (`get`) | Coleção mutável de opções exibidas no dropdown. |
| `MaxVisibleItems` | `int` | `6` (`get; set`) | Número máximo de linhas visíveis antes de exigir rolagem no dropdown. |
| `ScrollIndex` | `int` | `0` (`get; internal set`) | Índice do primeiro item visível atualmente no topo da lista suspensa. |
| `HoveredItemIndex` | `int` | `-1` (`get; internal set`) | Índice do item atualmente destacado pelo ponteiro no dropdown (`-1` quando nenhum). |
| `Placeholder` | `string` | `"Selecione uma opção..."` (`get; set`) | Texto exibido quando nenhum item está selecionado. Chama `Invalidate()`. |
| `SelectedIndex` | `int` | `-1` (`get; set`) | Índice selecionado atual. O setter delega para `SelectIndex(value)`. |
| `SelectedItem` | `string?` | `null` (`get`) | Texto do item selecionado atual, ou `null` se `SelectedIndex` estiver fora do intervalo. |
| `IsOpen` | `bool` | `false` (`get; set`) | Controla se o menu suspenso está aberto. Ao fechar, redefine `HoveredItemIndex = -1`. Chama `Invalidate()`. |
| `FontSize` | `float?` | `null` (`get; set`) | Tamanho da fonte. Chama `Invalidate()`. |
| `CornerRadius` | `float?` | `null` (`get; set`) | Raio dos cantos arredondados. Chama `Invalidate()`. |
| `BackgroundColor` | `FormigaColor?` | `null` (`get; set`) | Cor de fundo. Chama `Invalidate()`. |
| `BorderColor` | `FormigaColor?` | `null` (`get; set`) | Cor da borda. Chama `Invalidate()`. |
| `FontColor` | `FormigaColor?` | `null` (`get; set`) | Cor do texto. Chama `Invalidate()`. |

### Eventos

| Evento | Tipo | Descrição |
| :--- | :--- | :--- |
| `OnSelectionChanged` | `event Action<int, string>?` | Disparado quando `SelectedIndex` muda para um índice válido (`>= 0`), enviando `(índice, texto)`. |

---

## Métodos

### SelectIndex

```csharp
public void SelectIndex(int index)
```

- **Para que serve**: Define a seleção para `index` (valores `< 0` ou `>= Items.Count` são normalizados para `-1`, limpando a seleção). Se o índice mudar, chama `Invalidate()` e, caso o novo índice seja `>= 0`, dispara `OnSelectionChanged(index, Items[index])`.
- **Parâmetros**:
  - `index` (`int`): índice desejado na lista `Items`, ou `-1` para limpar a seleção.
- **Retorno**: `void`.
- **Como usar**:

```csharp
combo.SelectIndex(2);   // Seleciona o 3º item
combo.SelectIndex(-1);  // Volta ao placeholder
```

---

### SelectNext

```csharp
public void SelectNext()
```

- **Para que serve**: Avança ciclicamente para o próximo item da lista (`(_selectedIndex + 1) % _items.Count`). Não faz nada se `Items` estiver vazia.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
combo.SelectNext();
```

---

### SelectPrevious

```csharp
public void SelectPrevious()
```

- **Para que serve**: Retrocede ciclicamente para o item anterior da lista (se estiver em `0` ou `-1`, seleciona o último item). Não faz nada se `Items` estiver vazia.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
combo.SelectPrevious();
```

---

### GetDropdownScreenRect

```csharp
public RectF GetDropdownScreenRect()
```

- **Para que serve**: Calcula o retângulo do painel dropdown aberto em coordenadas de tela (usando `GetScreenBounds()`). A altura é `(visibleCount * ItemHeight) + 8f`. Se abrir abaixo ultrapassar o limite inferior de `OwnerPage`, tenta posicionar acima do controle.
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF` com os limites do dropdown em coordenadas de tela.
- **Como usar**:

```csharp
RectF areaDropdown = combo.GetDropdownScreenRect();
```

---

### GetDropdownItemScreenRect

```csharp
public RectF GetDropdownItemScreenRect(int itemIndex)
```

- **Para que serve**: Retorna o retângulo em coordenadas de tela de um item específico visível na janela atual de rolagem (`ScrollIndex .. ScrollIndex + visibleCount - 1`). Retorna `RectF(0, 0, 0, 0)` se `itemIndex` não estiver visível.
- **Parâmetros**:
  - `itemIndex` (`int`): índice absoluto do item em `Items`.
- **Retorno**: `RectF` do item em coordenadas de tela.
- **Como usar**:

```csharp
RectF itemRect = combo.GetDropdownItemScreenRect(0);
```

---

### HitTestDropdownItem

```csharp
public int HitTestDropdownItem(float screenX, float screenY)
```

- **Para que serve**: Verifica qual índice de item do dropdown está sob a coordenada de tela `(screenX, screenY)`. Retorna `-1` se `IsOpen` for `false` ou se o ponto não atingir nenhum item visível.
- **Parâmetros**:
  - `screenX` (`float`): coordenada X em espaço de tela.
  - `screenY` (`float`): coordenada Y em espaço de tela.
- **Retorno**: `int` — índice do item atingido em `Items`, ou `-1`.
- **Como usar**:

```csharp
int idx = combo.HitTestDropdownItem(mouseX, mouseY);
if (idx >= 0)
    combo.SelectIndex(idx);
```

---

### ScrollDropdown

```csharp
public void ScrollDropdown(int deltaItems)
```

- **Para que serve**: Desloca `ScrollIndex` pela quantidade de itens `deltaItems`, limitado entre `0` e `Math.Max(0, Items.Count - MaxVisibleItems)`. Chama `Invalidate()` se houver alteração.
- **Parâmetros**:
  - `deltaItems` (`int`): número de itens para rolar (positivo desce, negativo sobe).
- **Retorno**: `void`.
- **Como usar**:

```csharp
combo.ScrollDropdown(2);  // Rola 2 itens para baixo
combo.ScrollDropdown(-1); // Rola 1 item para cima
```

---

### GetScreenBounds

```csharp
public RectF GetScreenBounds()
```

- **Para que serve**: Calcula o retângulo do controle em coordenadas de tela, descontando recursivamente `ScrollX` e `ScrollY` de todos os `FormigaPanel` ancestrais.
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF` em coordenadas de tela.
- **Como usar**:

```csharp
RectF boundsNaTela = combo.GetScreenBounds();
```

---

### Dispose

```csharp
public override void Dispose()
```

- **Para que serve**: Limpa as inscrições do evento `OnSelectionChanged` e executa `base.Dispose()`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
combo.Dispose();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Exemplo FormigaComboBox", width: 560, height: 340);

    var info = api.CreateText(page, "Tema selecionado: (nenhum)", x: 24, y: 120, width: 460);

    var comboTema = api.CreateComboBox(page, new ComboBoxOptions
    {
        Placeholder = "Escolha um ambiente...",
        Items = new List<string>
        {
            "Desenvolvimento",
            "Homologação",
            "Pré-Produção",
            "Produção",
            "Sandbox",
            "Treinamento",
            "Auditoria"
        },
        MaxVisibleItems = 4,
        X = 24,
        Y = 30,
        Width = 260,
        OnSelectionChanged = (index, valor) =>
        {
            info.Text = $"Ambiente selecionado: {valor} (índice {index})";
        }
    });

    api.CreateButton(page, "Anterior", x: 24, y: 180, width: 120, height: 36,
        onClick: () => comboTema.SelectPrevious());

    api.CreateButton(page, "Próximo", x: 156, y: 180, width: 120, height: 36,
        onClick: () => comboTema.SelectNext());
});
```
