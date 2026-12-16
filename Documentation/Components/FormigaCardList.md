# FormigaCardList

- **Finalidade**: Lista vertical rolável de cards com suporte nativo a Drag and Drop para reordenação interna, transferência de cards entre listas (estilo Kanban) e conversão de componentes externos arrastados em cards.
- **Namespace**: `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte**: `APIFormiga/Components/FormigaCardList.cs`
- **Herança / Interfaces**: `FormigaView` (`IDisposable`)

---

## Visão Geral

`FormigaCardList` é ideal para quadros Kanban, filas priorizadas, builders visuais e listas interativas onde itens precisam ser arrastados e soltos. Ele oferece:
- Reordenação de cards dentro da mesma lista (`AllowReorder`).
- Transferência de cards entre duas `FormigaCardList` distintas (`AllowDragOut`, `AllowDropIn`), com agrupamento opcional via `DragGroup`.
- Recebimento de componentes `FormigaView` externos arrastáveis (`AcceptExternalViews`) com conversor customizável `ExternalViewToCard` ou fallback automático.
- Cálculo de índice e linha guia visual de inserção durante o arraste (`GetDropInsertionIndex`, `GetDropIndicatorY`).

---

## Tipos Auxiliares, Opções e Enums

### `CardItem` (class)

Representa um card individual dentro de uma `FormigaCardList`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Id` | `Guid` | `Guid.NewGuid()` (`get`) | Identificador único do card. |
| `Title` | `string` | `"Card"` | Título principal do card. |
| `Subtitle` | `string` | `string.Empty` | Subtítulo ou descrição curta. |
| `Tag` | `string?` | `null` | Etiqueta/categoria opcional exibida no card. |
| `AccentColor` | `FormigaColor?` | `null` | Cor de destaque individual do card (ex.: faixa lateral/tag). |
| `Data` | `object?` | `null` | Payload de dados arbitrário vinculado ao card. |

**Construtores de `CardItem`**:
- `public CardItem()`
- `public CardItem(string title, string subtitle = "", string? tag = null, FormigaColor? accentColor = null, object? data = null)`

### `CardDropEventArgs` (class)

Dados entregues nos eventos `OnCardDropped` e `OnCardReordered` quando um card ou view externa é solto na lista.

| Propriedade | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `Card` | `CardItem` | `required init` | Card inserido ou movido. |
| `SourceList` | `FormigaCardList?` | `null` (`init`) | Lista de origem do card (`null` quando originado de um `FormigaView` externo). |
| `TargetList` | `FormigaCardList` | `required init` | Lista de destino onde o drop ocorreu. |
| `OldIndex` | `int` | `-1` (`init`) | Índice anterior na lista de origem (`-1` para view externa). |
| `NewIndex` | `int` | `0` (`init`) | Novo índice de inserção na `TargetList`. |
| `DroppedView` | `FormigaView?` | `null` (`init`) | Referência ao componente externo solto (quando originado de `AcceptExternalViewDrop`). |
| `PointerPosition` | `PointF` | `default` (`init`) | Posição do ponteiro no momento do drop. |
| `IsSameList` | `bool` | Calculada (`get`) | `true` quando `ReferenceEquals(SourceList, TargetList)` (reordenação na mesma lista). |

### `CardListOptions` (class)

Opções de criação utilizadas em `FormigaAPI.CreateCardList` ou construtor de `FormigaCardList`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Title` | `string` | `string.Empty` | Título do cabeçalho da lista (altura `32f` quando preenchido). |
| `EmptyText` | `string` | `"Arraste cards aqui..."` | Texto exibido quando não há cards na lista. |
| `Cards` | `List<CardItem>` | `new()` | Lista inicial de cards. |
| `CardHeight` | `float` | `58f` | Altura de cada card (`36f..160f`). |
| `CardSpacing` | `float` | `8f` | Espaçamento vertical entre cards (`2f..24f`). |
| `AllowDragOut` | `bool` | `true` | Permite iniciar arraste de cards para fora desta lista (define também `IsDraggable`). |
| `AllowDropIn` | `bool` | `true` | Permite soltar cards/componentes nesta lista (define também `AllowDrop`). |
| `AllowReorder` | `bool` | `true` | Permite reordenar cards dentro da própria lista. |
| `AcceptExternalViews` | `bool` | `true` | Permite aceitar componentes `FormigaView` externos soltos sobre a lista. |
| `DragGroup` | `string?` | `null` | Nome de grupo para restringir transferências entre listas. Quando ambas as listas definem `DragGroup`, só aceita se forem iguais (case-insensitive). |
| `X` | `float` | `0f` | Coordenada X do componente. |
| `Y` | `float` | `0f` | Coordenada Y do componente. |
| `Width` | `float` | `260f` | Largura inicial. |
| `Height` | `float` | `260f` | Altura inicial. |
| `CornerRadius` | `float?` | `null` | Raio dos cantos arredondados. |
| `Opacity` | `float` | `1f` | Opacidade (`0f` a `1f`). |
| `BackgroundColor` | `FormigaColor?` | `null` | Cor de fundo da lista. |
| `BorderColor` | `FormigaColor?` | `null` | Cor da borda externa. |
| `AccentColor` | `FormigaColor?` | `null` | Cor de destaque (linha guia de drop, seleção, etc.). |
| `HorizontalAlignment` | `HorizontalAlignment` | `HorizontalAlignment.Left` | Alinhamento horizontal no layout. |
| `VerticalAlignment` | `VerticalAlignment` | `VerticalAlignment.Top` | Alinhamento vertical no layout. |
| `Margin` | `Thickness` | `Thickness.Zero` | Margens externas. |
| `OnCardDropped` | `Action<CardDropEventArgs>?` | `null` | Callback disparado em qualquer drop (reordenação, transferência ou view externa). |
| `OnCardReordered` | `Action<CardDropEventArgs>?` | `null` | Callback disparado quando um card é reordenado dentro da própria lista. |
| `OnCardSelected` | `Action<CardItem, int>?` | `null` | Callback disparado quando um card é selecionado. |
| `ExternalViewToCard` | `Func<FormigaView, object?, CardItem?>?` | `null` | Função conversora customizada de componente externo + `dragData` para `CardItem`. |

---

## Construtores

### `FormigaCardList(CardListOptions? options = null)`

```csharp
public FormigaCardList(CardListOptions? options = null)
```

- **Parâmetros**:
  - `options` (`CardListOptions?`, padrão `null`): Configurações de cards iniciais, regras de Drag and Drop, estilo, layout e callbacks.
- **Comportamento**: Habilita `AllowDrop = true` e `IsDraggable = true` por padrão, sobrescrevendo-os com `options.AllowDropIn` e `options.AllowDragOut` quando `options` é informado; copia `Cards`, aplica layout/estilo e assina `OnCardDropped`, `OnCardReordered` e `OnCardSelected`.
- **Exemplo**:

```csharp
// Via FormigaAPI
var todoList = api.CreateCardList(page, new CardListOptions
{
    X = 20,
    Y = 20,
    Width = 260,
    Height = 360,
    Title = "A Fazer",
    DragGroup = "kanban",
    Cards =
    [
        new CardItem("Criar API", "Endpoints REST", "Backend", FormigaColor.FromHex("#3B82F6")),
        new CardItem("Desenhar UI", "Tela inicial", "Design", FormigaColor.FromHex("#8B5CF6"))
    ],
    OnCardDropped = e => Console.WriteLine($"Card '{e.Card.Title}' movido para índice {e.NewIndex}")
});

// Instanciação direta
var emptyCol = new FormigaCardList(new CardListOptions { Title = "Concluído", DragGroup = "kanban" });
```

---

## Propriedades, Constantes e Eventos

### Constantes

| Nome | Tipo | Valor / Acesso | Descrição |
| --- | --- | --- | --- |
| `Padding` | `const float` | `10f` (`public`) | Espaçamento interno nas quatro bordas da área de cards. |

### Propriedades

| Nome | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `CanFocus` | `bool` | `true` (`public override get`) | Indica que o componente pode receber foco. |
| `Title` | `string` | `string.Empty` (`public get/set`) | Título exibido no cabeçalho da lista. |
| `EmptyText` | `string` | `"Arraste cards aqui..."` (`public get/set`) | Mensagem exibida quando a lista está vazia. |
| `CardHeight` | `float` | `58f` (`public get/set`) | Altura de cada card (`36f..160f`). Recalcula rolagem ao alterar. |
| `CardSpacing` | `float` | `8f` (`public get/set`) | Espaçamento entre cards (`2f..24f`). Recalcula rolagem ao alterar. |
| `AllowDragOut` | `bool` | `true` (`public get/set`) | Permite arrastar cards para fora desta lista. |
| `AllowDropIn` | `bool` | `true` (`public get/set`) | Permite soltar cards/views nesta lista. |
| `AllowReorder` | `bool` | `true` (`public get/set`) | Permite reordenar cards na mesma lista. |
| `AcceptExternalViews` | `bool` | `true` (`public get/set`) | Permite receber views externas soltas sobre a lista. |
| `DragGroup` | `string?` | `null` (`public get/set`) | Identificador opcional de grupo para compatibilidade de arraste entre listas. |
| `CornerRadius` | `float?` | `null` (`public get/set`) | Raio dos cantos arredondados. |
| `BackgroundColor` | `FormigaColor?` | `null` (`public get/set`) | Cor de fundo da lista. |
| `BorderColor` | `FormigaColor?` | `null` (`public get/set`) | Cor da borda. |
| `AccentColor` | `FormigaColor?` | `null` (`public get/set`) | Cor de destaque. |
| `Cards` | `IReadOnlyList<CardItem>` | Vazia (`public get`) | Coleção somente leitura dos cards da lista. |
| `SelectedIndex` | `int` | `-1` (`public get/set`) | Índice do card selecionado (`-1` para nenhum). Dispara `OnCardSelected` ao selecionar índice válido. |
| `SelectedCard` | `CardItem?` | `null` (`public get`) | Card atualmente selecionado, ou `null`. |
| `HoveredCardIndex` | `int` | `-1` (`public get; internal set`) | Índice do card sob o ponteiro do mouse. |
| `DraggingCardIndex` | `int` | `-1` (`public get; internal set`) | Índice do card sendo arrastado no momento. |
| `DropPreviewIndex` | `int` | `-1` (`public get; internal set`) | Índice previsto para inserção durante um arraste sobre a lista. |
| `ScrollY` | `float` | `0f` (`public get/set`) | Deslocamento vertical de rolagem (`0..MaxScrollY`). |
| `MaxScrollY` | `float` | `0f` (`public get; private set`) | Limite máximo de rolagem vertical. |
| `HasVerticalScrollbar` | `bool` | `false` (`public get`) | Indica se há rolagem vertical ativa (`MaxScrollY > 0.5f`). |
| `ExternalViewToCard` | `Func<FormigaView, object?, CardItem?>?` | `null` (`public get/set`) | Conversor opcional de `FormigaView` externa + `dragData` para `CardItem`. |

### Eventos

| Nome | Tipo | Acesso | Descrição |
| --- | --- | --- | --- |
| `OnCardDropped` | `Action<CardDropEventArgs>?` | `public event` | Disparado quando qualquer card (da mesma lista, de outra lista ou view externa) é solto nesta lista. |
| `OnCardReordered` | `Action<CardDropEventArgs>?` | `public event` | Disparado quando um card é reordenado dentro desta mesma lista (antes de `OnCardDropped`). |
| `OnCardSelected` | `Action<CardItem, int>?` | `public event` | Disparado quando um card é selecionado. |

---

## Métodos

### `GetHeaderHeight`

```csharp
public float GetHeaderHeight()
```

- **Para que serve**: Retorna a altura do cabeçalho (`32f` quando `Title` não está vazio/branco, ou `0f`).
- **Parâmetros**: Nenhum.
- **Retorno**: `float`.
- **Como usar**:

```csharp
float headerH = cardList.GetHeaderHeight();
```

---

### `GetContentRect`

```csharp
public RectF GetContentRect()
```

- **Para que serve**: Retorna a área útil interna onde os cards são desenhados, descontando cabeçalho, `Padding` e espaço da barra de rolagem vertical (8px quando visível).
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF`.
- **Como usar**:

```csharp
RectF area = cardList.GetContentRect();
```

---

### `GetCardRect`

```csharp
public RectF GetCardRect(int index)
```

- **Para que serve**: Calcula o retângulo do card no índice informado considerando `CardHeight`, `CardSpacing` e `ScrollY`. Retorna retângulo zerado se o índice for inválido.
- **Parâmetros**:
  - `index` (`int`): Índice do card.
- **Retorno**: `RectF`.
- **Como usar**:

```csharp
RectF rect = cardList.GetCardRect(0);
```

---

### `HitTestCard`

```csharp
public int HitTestCard(float localX, float localY)
```

- **Para que serve**: Retorna o índice do card localizado na coordenada `(localX, localY)` dentro da área de conteúdo, ou `-1` se nenhum card for atingido.
- **Parâmetros**:
  - `localX` (`float`): Coordenada X local.
  - `localY` (`float`): Coordenada Y local.
- **Retorno**: `int` — índice do card ou `-1`.
- **Como usar**:

```csharp
int cardIdx = cardList.HitTestCard(mouseX, mouseY);
```

---

### `GetDropInsertionIndex`

```csharp
public int GetDropInsertionIndex(float localY)
```

- **Para que serve**: Calcula o índice de inserção (`0..Cards.Count`) correspondente à posição vertical `localY` durante uma operação de Drag and Drop, comparando `localY` com o `CenterY` de cada card.
- **Parâmetros**:
  - `localY` (`float`): Coordenada Y do ponteiro.
- **Retorno**: `int` — posição onde o card será inserido (`0` a `Cards.Count`).
- **Como usar**:

```csharp
int targetIdx = cardList.GetDropInsertionIndex(mouseY);
```

---

### `GetDropIndicatorY`

```csharp
public float GetDropIndicatorY(int insertionIndex)
```

- **Para que serve**: Calcula a coordenada Y exata para desenhar a linha indicadora de posição de drop para o `insertionIndex` informado.
- **Parâmetros**:
  - `insertionIndex` (`int`): Índice de inserção calculado por `GetDropInsertionIndex`.
- **Retorno**: `float` — coordenada Y da linha guia.
- **Como usar**:

```csharp
float guideY = cardList.GetDropIndicatorY(targetIdx);
```

---

### `AddCard`

```csharp
public CardItem AddCard(CardItem card)
public CardItem AddCard(string title, string subtitle = "", string? tag = null, FormigaColor? accentColor = null, object? data = null)
```

- **Para que serve**: Adiciona um novo card ao final da lista, recalcula limites de rolagem e invalida a renderização.
- **Parâmetros**:
  - Sobrecarga 1: `card` (`CardItem`) — instância do card (lança `ArgumentNullException` se `null`).
  - Sobrecarga 2: `title`, `subtitle`, `tag`, `accentColor`, `data`.
- **Retorno**: `CardItem` — referência ao card adicionado.
- **Como usar**:

```csharp
cardList.AddCard(new CardItem("Deploy", "Ambiente de produção", "Ops"));
cardList.AddCard("Corrigir bug #42", "Prioridade crítica", "Bug", FormigaColor.FromHex("#EF4444"));
```

---

### `InsertCard`

```csharp
public void InsertCard(int index, CardItem card)
```

- **Para que serve**: Insere um card na posição especificada (limitada entre `0` e `Cards.Count`), atualiza rolagem e invalida o componente.
- **Parâmetros**:
  - `index` (`int`): Posição de inserção.
  - `card` (`CardItem`): Card a inserir (lança `ArgumentNullException` se `null`).
- **Retorno**: `void`.
- **Como usar**:

```csharp
cardList.InsertCard(0, new CardItem("Urgente", "Inserido no topo", "Alta"));
```

---

### `RemoveCard`

```csharp
public bool RemoveCard(CardItem card)
```

- **Para que serve**: Remove o card informado da lista, ajustando `SelectedIndex`, limites de rolagem e redesenho.
- **Parâmetros**:
  - `card` (`CardItem`): Instância do card a remover.
- **Retorno**: `bool` — `true` se encontrado e removido; `false` caso contrário.
- **Como usar**:

```csharp
if (cardList.SelectedCard is not null)
    cardList.RemoveCard(cardList.SelectedCard);
```

---

### `ClearCards`

```csharp
public void ClearCards()
```

- **Para que serve**: Remove todos os cards, redefine `SelectedIndex = -1` e `ScrollY = 0f`, atualiza rolagem e invalida a visualização.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
cardList.ClearCards();
```

---

### `CanAcceptCardFrom`

```csharp
public bool CanAcceptCardFrom(FormigaCardList sourceList)
```

- **Para que serve**: Verifica se esta lista pode receber um card proveniente de `sourceList`:
  - Retorna `false` se esta lista estiver descartada, invisível ou desabilitada.
  - Se `sourceList` for a própria lista, retorna `AllowReorder`.
  - Se for outra lista, exige `AllowDropIn == true` e, caso ambas definam `DragGroup`, compara os grupos (case-insensitive).
- **Parâmetros**:
  - `sourceList` (`FormigaCardList`): Lista de origem do arraste.
- **Retorno**: `bool`.
- **Como usar**:

```csharp
if (doneList.CanAcceptCardFrom(todoList))
{
    Console.WriteLine("Transferência permitida entre colunas.");
}
```

---

### `AcceptCardDrop`

```csharp
public CardDropEventArgs? AcceptCardDrop(FormigaCardList sourceList, CardItem card, int targetIndex, PointF pointer)
```

- **Para que serve**: Executa a movimentação (reordenação ou transferência) de `card` vindo de `sourceList` para `targetIndex` nesta lista:
  - Valida `CanAcceptCardFrom(sourceList)` e a presença do card em `sourceList`.
  - Na mesma lista: ajusta o índice, move o card, atualiza `SelectedIndex` e dispara `OnCardReordered` e `OnCardDropped`.
  - Entre listas diferentes: remove de `sourceList`, insere nesta lista, atualiza `SelectedIndex` e dispara `OnCardDropped`.
- **Parâmetros**:
  - `sourceList` (`FormigaCardList`): Lista de origem.
  - `card` (`CardItem`): Card sendo movido.
  - `targetIndex` (`int`): Índice desejado de inserção.
  - `pointer` (`PointF`): Posição do ponteiro no drop.
- **Retorno**: `CardDropEventArgs?` com os detalhes da operação, ou `null` se rejeitada ou sem mudança de posição.
- **Como usar**:

```csharp
// Move programaticamente o primeiro card de todoList para o topo de doneList
if (todoList.Cards.Count > 0)
{
    doneList.AcceptCardDrop(todoList, todoList.Cards[0], 0, new PointF(0, 0));
}
```

---

### `AcceptExternalViewDrop`

```csharp
public CardDropEventArgs? AcceptExternalViewDrop(FormigaView sourceView, object? dragData, int targetIndex, PointF pointer)
```

- **Para que serve**: Converte um componente `FormigaView` externo solto sobre esta lista em um `CardItem` e o insere em `targetIndex`, disparando `OnCardDropped`. Tenta usar `ExternalViewToCard`; se retornar `null`, verifica se `dragData` já é um `CardItem`; caso contrário, cria um `CardItem` usando `dragData as string`, texto de `FormigaButton`/`FormigaText`, `sourceView.Name` ou nome do tipo.
- **Parâmetros**:
  - `sourceView` (`FormigaView`): Componente arrastado.
  - `dragData` (`object?`): Dados carregados durante o drag (`sourceView.DragData`).
  - `targetIndex` (`int`): Índice de inserção na lista.
  - `pointer` (`PointF`): Posição do ponteiro.
- **Retorno**: `CardDropEventArgs?`, ou `null` se `AllowDropIn` ou `AcceptExternalViews` estiver desativado (ou lista indisponível).
- **Como usar**:

```csharp
var args = todoList.AcceptExternalViewDrop(templateBtn, "Nova tarefa rápida", 0, new PointF(50, 50));
```

---

### `ScrollBy`

```csharp
public void ScrollBy(float deltaY)
```

- **Para que serve**: Rola verticalmente a lista de cards somando `deltaY` ao `ScrollY` atual.
- **Parâmetros**:
  - `deltaY` (`float`): Deslocamento vertical em pixels lógicos.
- **Retorno**: `void`.
- **Como usar**:

```csharp
cardList.ScrollBy(48f);
```

---

### `UpdateScrollBounds` (`internal`)

```csharp
internal void UpdateScrollBounds()
```

- **Para que serve**: Recalcula `MaxScrollY` a partir da quantidade de cards, `CardHeight`, `CardSpacing`, cabeçalho e `Padding`, ajustando `ScrollY` ao intervalo válido.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar** *(uso interno)*:

```csharp
cardList.UpdateScrollBounds();
```

---

### `Dispose`

```csharp
public override void Dispose()
```

- **Para que serve**: Limpa eventos (`OnCardDropped`, `OnCardReordered`, `OnCardSelected`), zera `ExternalViewToCard`, remove todos os cards e executa `base.Dispose()`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
cardList.Dispose();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.ThemeManager;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Quadro Kanban", width: 640, height: 420);

    var lblLog = api.CreateText(page, "Arraste cards entre as colunas", x: 20, y: 376, width: 600, fontSize: 13);

    var colTodo = api.CreateCardList(page, new CardListOptions
    {
        X = 20,
        Y = 20,
        Width = 280,
        Height = 340,
        Title = "A Fazer",
        DragGroup = "board",
        Cards =
        [
            new CardItem("Modelar banco", "Tabelas principais", "SQL", FormigaColor.FromHex("#3B82F6")),
            new CardItem("Criar autenticação", "JWT + Refresh", "Auth", FormigaColor.FromHex("#F59E0B"))
        ],
        OnCardReordered = e => lblLog.Text = $"Reordenado '{e.Card.Title}': {e.OldIndex} -> {e.NewIndex}"
    });

    var colDone = api.CreateCardList(page, new CardListOptions
    {
        X = 320,
        Y = 20,
        Width = 280,
        Height = 340,
        Title = "Concluído",
        EmptyText = "Solte tarefas finalizadas aqui",
        DragGroup = "board",
        AccentColor = FormigaColor.FromHex("#10B981"),
        OnCardDropped = e =>
        {
            if (!e.IsSameList)
                lblLog.Text = $"'{e.Card.Title}' movido de '{e.SourceList?.Title}' para '{e.TargetList.Title}'!";
        }
    });

    colTodo.AddCard("Publicar release", "Versão 1.0", "Release", FormigaColor.FromHex("#10B981"));
});
```
