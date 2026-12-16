# FormigaTableView

- **Finalidade**: Grade tabular interativa com colunas configuráveis, ordenação inteligente (numérica/textual), personalização granular de cores de linhas de grade e preenchimento (tabela, cabeçalho, linha e célula), seleção de linha/célula e rolagem horizontal e vertical.
- **Namespace**: `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte**: `APIFormiga/Components/FormigaTableView.cs`
- **Herança / Interfaces**: `FormigaView` (`IDisposable`)

---

## Visão Geral

`FormigaTableView` exibe conjuntos de dados estruturados em colunas (`TableColumn`) e linhas (`TableRow`) compostas por células (`TableCell`). O componente permite:
- Customizar separadamente cores de grade (`GridLineColor`, `HorizontalLineColor`, `VerticalLineColor`, `HeaderLineColor`, `TableRow.GridLineColor`) e sua espessura (`GridLineThickness`).
- Customizar cores de preenchimento em múltiplos níveis: fundo geral, cabeçalho, coluna específica, linhas pares/ímpares (`UseAlternatingRowColors`), linha específica (`SetRowFillColor`), célula específica (`SetCellFillColor`), hover e linha selecionada.
- Ordenar colunas clicando no cabeçalho (`AllowColumnSort`, `SortByColumn`) com detecção automática de valores numéricos (`InvariantCulture`) ou comparação textual case-insensitive, preservando a linha selecionada.
- Ajustar colunas automaticamente à largura do viewport (`StretchColumns`) ou ativar barras de rolagem horizontal e vertical independentes.

---

## Tipos Auxiliares, Opções e Enums

### `TableGridLinesVisibility` (enum)

Controla quais linhas de grade são desenhadas na tabela.

| Valor | Descrição |
| --- | --- |
| `Both` | Exibe linhas horizontais e verticais. |
| `Horizontal` | Exibe apenas linhas horizontais entre linhas de dados. |
| `Vertical` | Exibe apenas linhas verticais entre colunas. |
| `None` | Oculta todas as linhas de grade. |

### `TableColumn` (class)

Define uma coluna da `FormigaTableView`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Header` | `string` | `string.Empty` | Texto exibido no cabeçalho da coluna. |
| `Width` | `float` | `130f` | Largura desejada da coluna (no construtor, mínimo `36f`). |
| `MinWidth` | `float` | `48f` | Largura mínima respeitada por `ComputeColumnWidths()`. |
| `Alignment` | `TextAlignment` | `TextAlignment.Left` | Alinhamento padrão do texto da coluna. |
| `Sortable` | `bool` | `true` | Permite ordenação ao clicar no cabeçalho desta coluna. |
| `HeaderFillColor` | `FormigaColor?` | `null` | Cor de preenchimento individual para o cabeçalho desta coluna. |
| `HeaderTextColor` | `FormigaColor?` | `null` | Cor de texto individual para o cabeçalho desta coluna. |

**Construtores de `TableColumn`**:
- `public TableColumn()`
- `public TableColumn(string header, float width = 130f, TextAlignment alignment = TextAlignment.Left, bool sortable = true, FormigaColor? headerFillColor = null, FormigaColor? headerTextColor = null)`

### `TableCell` (class)

Representa uma célula individual dentro de uma `TableRow`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Text` | `string` | `string.Empty` | Conteúdo textual exibido na célula. |
| `FillColor` | `FormigaColor?` | `null` | Cor de preenchimento específica da célula (sobrescreve a cor da linha). |
| `TextColor` | `FormigaColor?` | `null` | Cor de texto específica da célula. |
| `Bold` | `bool` | `false` | Renderiza o texto da célula em negrito. |
| `Alignment` | `TextAlignment?` | `null` | Alinhamento específico da célula (quando `null`, herda da `TableColumn`). |
| `Tag` | `object?` | `null` | Dados arbitrários associados à célula. |

**Construtores e Conversões de `TableCell`**:
- `public TableCell()`
- `public TableCell(string text, FormigaColor? fillColor = null, FormigaColor? textColor = null, bool bold = false, TextAlignment? alignment = null, object? tag = null)`
- `public static implicit operator TableCell(string text) => new(text);`

### `TableRow` (class)

Representa uma linha da `FormigaTableView`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Id` | `Guid` | `Guid.NewGuid()` (`get`) | Identificador único da linha. |
| `Cells` | `List<TableCell>` | `new()` | Lista ordenada de células correspondentes às colunas. |
| `FillColor` | `FormigaColor?` | `null` | Cor de preenchimento específica desta linha. |
| `TextColor` | `FormigaColor?` | `null` | Cor de texto padrão desta linha. |
| `GridLineColor` | `FormigaColor?` | `null` | Cor customizada para a linha de grade inferior desta linha. |
| `Tag` | `object?` | `null` | Objeto de domínio/metadados vinculado à linha. |

**Construtores de `TableRow`**:
- `public TableRow()`
- `public TableRow(params string[] values)`
- `public TableRow(IEnumerable<TableCell> cells, FormigaColor? fillColor = null, FormigaColor? textColor = null, FormigaColor? gridLineColor = null, object? tag = null)`

### `TableViewOptions` (class)

Opções de criação utilizadas via `FormigaAPI.CreateTableView` ou construtor de `FormigaTableView`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Columns` | `List<TableColumn>` | `new()` | Colunas iniciais da tabela. |
| `Rows` | `List<TableRow>` | `new()` | Linhas iniciais da tabela. |
| `ShowHeader` | `bool` | `true` | Exibe ou oculta o cabeçalho. |
| `HeaderHeight` | `float` | `36f` | Altura do cabeçalho (`24f..80f`). |
| `RowHeight` | `float` | `34f` | Altura de cada linha de dados (`22f..100f`). |
| `StretchColumns` | `bool` | `true` | Expande proporcionalmente as colunas para preencher a largura do viewport quando a soma for menor que a largura disponível. |
| `AllowColumnSort` | `bool` | `true` | Permite ordenação ao clicar nos cabeçalhos das colunas. |
| `GridLines` | `TableGridLinesVisibility` | `TableGridLinesVisibility.Both` | Quais linhas de grade exibir. |
| `GridLineColor` | `FormigaColor?` | `null` | Cor padrão das linhas de grade. |
| `HorizontalLineColor` | `FormigaColor?` | `null` | Cor específica das linhas horizontais. |
| `VerticalLineColor` | `FormigaColor?` | `null` | Cor específica das linhas verticais. |
| `HeaderLineColor` | `FormigaColor?` | `null` | Cor da linha separadora abaixo do cabeçalho. |
| `GridLineThickness` | `float` | `1f` | Espessura das linhas de grade (`0.5f..4f`). |
| `BorderColor` | `FormigaColor?` | `null` | Cor da borda externa. |
| `BackgroundColor` | `FormigaColor?` | `null` | Cor de fundo da tabela. |
| `HeaderFillColor` | `FormigaColor?` | `null` | Cor de preenchimento do cabeçalho. |
| `HeaderTextColor` | `FormigaColor?` | `null` | Cor do texto do cabeçalho. |
| `RowFillColor` | `FormigaColor?` | `null` | Cor de preenchimento das linhas (ou linhas pares no modo zebrado). |
| `AlternateRowFillColor` | `FormigaColor?` | `null` | Cor das linhas ímpares quando `UseAlternatingRowColors == true`. |
| `UseAlternatingRowColors` | `bool` | `true` | Habilita alternância de cores nas linhas (efeito zebrado). |
| `SelectedRowFillColor` | `FormigaColor?` | `null` | Cor de preenchimento da linha selecionada. |
| `SelectedRowTextColor` | `FormigaColor?` | `null` | Cor de texto da linha selecionada. |
| `HoverRowFillColor` | `FormigaColor?` | `null` | Cor de preenchimento ao passar o mouse sobre a linha. |
| `TextColor` | `FormigaColor?` | `null` | Cor padrão do texto das células. |
| `X` | `float` | `0f` | Coordenada X do componente. |
| `Y` | `float` | `0f` | Coordenada Y do componente. |
| `Width` | `float` | `560f` | Largura inicial. |
| `Height` | `float` | `260f` | Altura inicial. |
| `CornerRadius` | `float?` | `null` | Raio dos cantos arredondados. |
| `FontSize` | `float?` | `null` | Tamanho da fonte do corpo da tabela. |
| `HeaderFontSize` | `float?` | `null` | Tamanho da fonte do cabeçalho. |
| `Opacity` | `float` | `1f` | Opacidade (`0f` a `1f`). |
| `HorizontalAlignment` | `HorizontalAlignment` | `HorizontalAlignment.Left` | Alinhamento horizontal. |
| `VerticalAlignment` | `VerticalAlignment` | `VerticalAlignment.Top` | Alinhamento vertical. |
| `Margin` | `Thickness` | `Thickness.Zero` | Margens externas. |
| `OnRowSelected` | `Action<TableRow, int>?` | `null` | Callback disparado ao selecionar uma linha (`row`, `rowIndex`). |
| `OnCellClicked` | `Action<TableRow, int, int>?` | `null` | Callback disparado ao clicar em uma célula (`row`, `rowIndex`, `columnIndex`). |
| `OnHeaderClicked` | `Action<TableColumn, int>?` | `null` | Callback disparado ao clicar no cabeçalho de uma coluna (`column`, `columnIndex`). |

---

## Construtores

### `FormigaTableView(TableViewOptions? options = null)`

```csharp
public FormigaTableView(TableViewOptions? options = null)
```

- **Parâmetros**:
  - `options` (`TableViewOptions?`, padrão `null`): Configurações iniciais de colunas, linhas, aparência, grade, layout e eventos.
- **Comportamento**: Aplica todas as opções de dimensão, cores de grade e preenchimento, copia `Columns` e `Rows`, e assina `OnRowSelected`, `OnCellClicked` e `OnHeaderClicked`.
- **Exemplo**:

```csharp
// Via FormigaAPI
var table = api.CreateTableView(page, new TableViewOptions
{
    X = 20,
    Y = 20,
    Width = 620,
    Height = 300,
    Columns =
    [
        new TableColumn("ID", 70, TextAlignment.Center),
        new TableColumn("Produto", 240),
        new TableColumn("Preço", 120, TextAlignment.Right),
        new TableColumn("Status", 130, TextAlignment.Center)
    ],
    Rows =
    [
        new TableRow("1", "Teclado Mecânico", "349.90", "Em estoque"),
        new TableRow("2", "Mouse Óptico", "159.00", "Baixo estoque")
    ],
    OnRowSelected = (row, idx) => Console.WriteLine($"Linha {idx}: {row.Cells[1].Text}")
});

// Instanciação direta
var rawTable = new FormigaTableView();
rawTable.AddColumn("Chave", 150);
rawTable.AddColumn("Valor", 250);
rawTable.AddRow("Versão", "1.0.0");
```

---

## Propriedades, Constantes e Eventos

### Constantes

| Nome | Tipo | Valor / Acesso | Descrição |
| --- | --- | --- | --- |
| `ScrollbarThickness` | `const float` | `10f` (`public`) | Espessura das barras de rolagem horizontal e vertical. |

### Propriedades

| Nome | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `CanFocus` | `bool` | `true` (`public override get`) | Indica que a tabela pode receber foco. |
| `Columns` | `IReadOnlyList<TableColumn>` | Vazia (`public get`) | Colunas cadastradas na tabela. |
| `Rows` | `IReadOnlyList<TableRow>` | Vazia (`public get`) | Linhas cadastradas na tabela. |
| `ShowHeader` | `bool` | `true` (`public get/set`) | Mostra ou oculta o cabeçalho. Recalcula rolagem. |
| `HeaderHeight` | `float` | `36f` (`public get/set`) | Altura do cabeçalho (`24f..80f`). Recalcula rolagem. |
| `RowHeight` | `float` | `34f` (`public get/set`) | Altura das linhas (`22f..100f`). Recalcula rolagem. |
| `StretchColumns` | `bool` | `true` (`public get/set`) | Estica colunas proporcionalmente para preencher o viewport. |
| `AllowColumnSort` | `bool` | `true` (`public get/set`) | Habilita/desabilita ordenação ao clicar no cabeçalho. |
| `GridLines` | `TableGridLinesVisibility` | `TableGridLinesVisibility.Both` (`public get/set`) | Visibilidade das linhas de grade. |
| `GridLineColor` | `FormigaColor?` | `null` (`public get/set`) | Cor padrão das linhas de grade. |
| `HorizontalLineColor` | `FormigaColor?` | `null` (`public get/set`) | Cor das linhas horizontais. |
| `VerticalLineColor` | `FormigaColor?` | `null` (`public get/set`) | Cor das linhas verticais. |
| `HeaderLineColor` | `FormigaColor?` | `null` (`public get/set`) | Cor da linha abaixo do cabeçalho. |
| `GridLineThickness` | `float` | `1f` (`public get/set`) | Espessura das linhas de grade (`0.5f..4f`). |
| `BorderColor` | `FormigaColor?` | `null` (`public get/set`) | Cor da borda externa. |
| `BackgroundColor` | `FormigaColor?` | `null` (`public get/set`) | Cor de fundo da tabela. |
| `HeaderFillColor` | `FormigaColor?` | `null` (`public get/set`) | Cor de preenchimento do cabeçalho. |
| `HeaderTextColor` | `FormigaColor?` | `null` (`public get/set`) | Cor de texto do cabeçalho. |
| `RowFillColor` | `FormigaColor?` | `null` (`public get/set`) | Cor de preenchimento das linhas (pares). |
| `AlternateRowFillColor` | `FormigaColor?` | `null` (`public get/set`) | Cor de preenchimento das linhas alternadas (ímpares). |
| `UseAlternatingRowColors` | `bool` | `true` (`public get/set`) | Ativa efeito zebrado. |
| `SelectedRowFillColor` | `FormigaColor?` | `null` (`public get/set`) | Cor de fundo da linha selecionada. |
| `SelectedRowTextColor` | `FormigaColor?` | `null` (`public get/set`) | Cor de texto da linha selecionada. |
| `HoverRowFillColor` | `FormigaColor?` | `null` (`public get/set`) | Cor de fundo ao passar o mouse sobre uma linha. |
| `TextColor` | `FormigaColor?` | `null` (`public get/set`) | Cor padrão do texto das células. |
| `CornerRadius` | `float?` | `null` (`public get/set`) | Raio dos cantos arredondados. |
| `FontSize` | `float?` | `null` (`public get/set`) | Tamanho da fonte das células. |
| `HeaderFontSize` | `float?` | `null` (`public get/set`) | Tamanho da fonte do cabeçalho. |
| `SelectedRowIndex` | `int` | `-1` (`public get/set`) | Índice da linha selecionada. Atribuir chama `SelectRow(value)`. |
| `SelectedColumnIndex` | `int` | `-1` (`public get`) | Índice da última coluna clicada na linha selecionada (ou `-1`). |
| `SelectedRow` | `TableRow?` | `null` (`public get`) | Referência à linha atualmente selecionada, ou `null`. |
| `HoveredRowIndex` | `int` | `-1` (`public get; internal set`) | Índice da linha sob o ponteiro do mouse. |
| `HoveredHeaderIndex` | `int` | `-1` (`public get; internal set`) | Índice da coluna de cabeçalho sob o ponteiro do mouse. |
| `SortColumnIndex` | `int` | `-1` (`public get; private set`) | Índice da coluna atualmente usada para ordenação (`-1` se sem ordenação). |
| `SortAscending` | `bool` | `true` (`public get; private set`) | Direção da ordenação ativa (`true` = crescente, `false` = decrescente). |
| `IsVerticalScrollbarHovered` | `bool` | `false` (`public get; internal set`) | Indica hover sobre a barra de rolagem vertical. |
| `IsHorizontalScrollbarHovered` | `bool` | `false` (`public get; internal set`) | Indica hover sobre a barra de rolagem horizontal. |
| `ScrollX` | `float` | `0f` (`public get/set`) | Deslocamento horizontal (`0..MaxScrollX`). |
| `ScrollY` | `float` | `0f` (`public get/set`) | Deslocamento vertical (`0..MaxScrollY`). |
| `MaxScrollX` | `float` | `0f` (`public get; private set`) | Limite máximo de rolagem horizontal. |
| `MaxScrollY` | `float` | `0f` (`public get; private set`) | Limite máximo de rolagem vertical. |
| `HasHorizontalScrollbar` | `bool` | `false` (`public get`) | `true` quando `MaxScrollX > 0.5f`. |
| `HasVerticalScrollbar` | `bool` | `false` (`public get`) | `true` quando `MaxScrollY > 0.5f`. |

### Eventos

| Nome | Tipo | Acesso | Descrição |
| --- | --- | --- | --- |
| `OnRowSelected` | `Action<TableRow, int>?` | `public event` | Disparado ao selecionar uma linha válida (`row`, `rowIndex`). |
| `OnCellClicked` | `Action<TableRow, int, int>?` | `public event` | Disparado quando `SelectRow` recebe `columnIndex >= 0` (`row`, `rowIndex`, `columnIndex`). |
| `OnHeaderClicked` | `Action<TableColumn, int>?` | `public event` | Disparado quando um cabeçalho de coluna é clicado (`column`, `columnIndex`). |

---

## Métodos

### `GetViewportRect`

```csharp
public RectF GetViewportRect()
```

- **Para que serve**: Retorna o retângulo útil da tabela descontando a espessura das barras de rolagem vertical e horizontal quando visíveis.
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF`.
- **Como usar**:

```csharp
RectF viewport = table.GetViewportRect();
```

---

### `GetHeaderRect`

```csharp
public RectF GetHeaderRect()
```

- **Para que serve**: Retorna o retângulo ocupado pela faixa do cabeçalho (altura `0f` se `ShowHeader == false`).
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF`.
- **Como usar**:

```csharp
RectF headerRect = table.GetHeaderRect();
```

---

### `GetBodyRect`

```csharp
public RectF GetBodyRect()
```

- **Para que serve**: Retorna o retângulo da área de dados (linhas) logo abaixo do cabeçalho.
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF`.
- **Como usar**:

```csharp
RectF bodyRect = table.GetBodyRect();
```

---

### `ComputeColumnWidths`

```csharp
public float[] ComputeColumnWidths()
```

- **Para que serve**: Calcula a largura efetiva de cada coluna aplicando `Math.Max(MinWidth, Width)` e, caso `StretchColumns == true` e a largura somada for menor que `GetViewportRect().Width`, escala proporcionalmente todas as colunas para preencher o viewport.
- **Parâmetros**: Nenhum.
- **Retorno**: `float[]` com a largura final de cada coluna (ou array vazio se não houver colunas).
- **Como usar**:

```csharp
float[] widths = table.ComputeColumnWidths();
```

---

### `GetTotalColumnsWidth`

```csharp
public float GetTotalColumnsWidth()
```

- **Para que serve**: Soma e retorna a largura total de todas as colunas calculadas por `ComputeColumnWidths()`.
- **Parâmetros**: Nenhum.
- **Retorno**: `float`.
- **Como usar**:

```csharp
float totalW = table.GetTotalColumnsWidth();
```

---

### `GetVerticalScrollbarTrackRect`

```csharp
public RectF GetVerticalScrollbarTrackRect()
```

- **Para que serve**: Retorna o retângulo da trilha da barra de rolagem vertical (abaixo do cabeçalho e acima da barra horizontal, se presente), ou retângulo zerado quando `!HasVerticalScrollbar`.
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF`.
- **Como usar**:

```csharp
RectF vTrack = table.GetVerticalScrollbarTrackRect();
```

---

### `GetVerticalScrollbarThumbRect`

```csharp
public RectF GetVerticalScrollbarThumbRect()
```

- **Para que serve**: Calcula o retângulo do polegar (thumb) da barra de rolagem vertical.
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF`.
- **Como usar**:

```csharp
RectF vThumb = table.GetVerticalScrollbarThumbRect();
```

---

### `GetHorizontalScrollbarTrackRect`

```csharp
public RectF GetHorizontalScrollbarTrackRect()
```

- **Para que serve**: Retorna o retângulo da trilha da barra de rolagem horizontal na base da tabela, ou retângulo zerado quando `!HasHorizontalScrollbar`.
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF`.
- **Como usar**:

```csharp
RectF hTrack = table.GetHorizontalScrollbarTrackRect();
```

---

### `GetHorizontalScrollbarThumbRect`

```csharp
public RectF GetHorizontalScrollbarThumbRect()
```

- **Para que serve**: Calcula o retângulo do polegar (thumb) da barra de rolagem horizontal.
- **Parâmetros**: Nenhum.
- **Retorno**: `RectF`.
- **Como usar**:

```csharp
RectF hThumb = table.GetHorizontalScrollbarThumbRect();
```

---

### `HitTestHeaderColumn`

```csharp
public int HitTestHeaderColumn(float localX, float localY)
```

- **Para que serve**: Identifica o índice da coluna cujo cabeçalho está sob a coordenada `(localX, localY)` levando em conta `ScrollX`.
- **Parâmetros**:
  - `localX` (`float`): Coordenada X local.
  - `localY` (`float`): Coordenada Y local.
- **Retorno**: `int` — índice da coluna ou `-1`.
- **Como usar**:

```csharp
int colIdx = table.HitTestHeaderColumn(mouseX, mouseY);
```

---

### `HitTestCell`

```csharp
public (int RowIndex, int ColumnIndex) HitTestCell(float localX, float localY)
```

- **Para que serve**: Identifica a linha e a coluna sob `(localX, localY)` dentro do corpo da tabela, considerando `ScrollX` e `ScrollY`.
- **Parâmetros**:
  - `localX` (`float`): Coordenada X local.
  - `localY` (`float`): Coordenada Y local.
- **Retorno**: Tupla `(int RowIndex, int ColumnIndex)` — `(-1, -1)` se fora do corpo ou sem linha na posição.
- **Como usar**:

```csharp
var (rowIdx, colIdx) = table.HitTestCell(mouseX, mouseY);
if (rowIdx >= 0 && colIdx >= 0)
    Console.WriteLine($"Célula [{rowIdx}, {colIdx}]");
```

---

### `AddColumn`

```csharp
public TableColumn AddColumn(TableColumn column)
public TableColumn AddColumn(string header, float width = 130f, TextAlignment alignment = TextAlignment.Left)
```

- **Para que serve**: Adiciona uma coluna ao final de `Columns`, recalcula limites de rolagem e invalida a tabela.
- **Parâmetros**:
  - Sobrecarga 1: `column` (`TableColumn`) — lança `ArgumentNullException` se `null`.
  - Sobrecarga 2: `header` (`string`), `width` (`float`, padrão `130f`), `alignment` (`TextAlignment`, padrão `Left`).
- **Retorno**: `TableColumn` — coluna adicionada.
- **Como usar**:

```csharp
table.AddColumn("Quantidade", 90, TextAlignment.Right);
table.AddColumn(new TableColumn("Observação", 220, sortable: false));
```

---

### `AddRow`

```csharp
public TableRow AddRow(TableRow row)
public TableRow AddRow(params string[] values)
```

- **Para que serve**: Adiciona uma nova linha ao final de `Rows`, atualiza limites de rolagem e invalida a visualização.
- **Parâmetros**:
  - Sobrecarga 1: `row` (`TableRow`) — lança `ArgumentNullException` se `null`.
  - Sobrecarga 2: `values` (`params string[]`) — textos convertidos automaticamente em `TableCell`.
- **Retorno**: `TableRow` — linha adicionada.
- **Como usar**:

```csharp
table.AddRow("3", "Monitor 27\"", "1299.00", "Em estoque");
table.AddRow(new TableRow(
    [new TableCell("4"), new TableCell("Headset", bold: true), new TableCell("249.00"), new TableCell("Esgotado", textColor: FormigaColor.FromHex("#EF4444"))],
    fillColor: FormigaColor.FromHex("#3B1F2B")
));
```

---

### `RemoveRow`

```csharp
public bool RemoveRow(int index)
```

- **Para que serve**: Remove a linha no índice informado, ajustando `SelectedRowIndex`, limites de rolagem e redesenho.
- **Parâmetros**:
  - `index` (`int`): Índice da linha a remover.
- **Retorno**: `bool` — `true` se removida; `false` se o índice for inválido.
- **Como usar**:

```csharp
if (table.SelectedRowIndex >= 0)
    table.RemoveRow(table.SelectedRowIndex);
```

---

### `ClearRows`

```csharp
public void ClearRows()
```

- **Para que serve**: Remove todas as linhas (mantendo as colunas), zera `SelectedRowIndex`, `SelectedColumnIndex` e `ScrollY`, atualiza limites de rolagem e invalida a tabela.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
table.ClearRows();
```

---

### `SetRowFillColor`

```csharp
public void SetRowFillColor(int rowIndex, FormigaColor? fillColor)
```

- **Para que serve**: Define ou limpa (`null`) a cor de preenchimento de uma linha específica e solicita redesenho.
- **Parâmetros**:
  - `rowIndex` (`int`): Índice da linha.
  - `fillColor` (`FormigaColor?`): Cor desejada ou `null` para voltar ao padrão da tabela.
- **Retorno**: `void`.
- **Como usar**:

```csharp
table.SetRowFillColor(1, FormigaColor.FromHex("#422006"));
```

---

### `SetRowGridLineColor`

```csharp
public void SetRowGridLineColor(int rowIndex, FormigaColor? lineColor)
```

- **Para que serve**: Define ou limpa (`null`) a cor da linha de grade inferior de uma linha específica e solicita redesenho.
- **Parâmetros**:
  - `rowIndex` (`int`): Índice da linha.
  - `lineColor` (`FormigaColor?`): Cor da linha de grade ou `null`.
- **Retorno**: `void`.
- **Como usar**:

```csharp
table.SetRowGridLineColor(0, FormigaColor.FromHex("#38BDF8"));
```

---

### `SetCellFillColor`

```csharp
public void SetCellFillColor(int rowIndex, int columnIndex, FormigaColor? fillColor)
```

- **Para que serve**: Define ou limpa (`null`) a cor de preenchimento de uma célula específica `(rowIndex, columnIndex)` e solicita redesenho.
- **Parâmetros**:
  - `rowIndex` (`int`): Índice da linha.
  - `columnIndex` (`int`): Índice da célula na linha.
  - `fillColor` (`FormigaColor?`): Cor desejada ou `null`.
- **Retorno**: `void`.
- **Como usar**:

```csharp
table.SetCellFillColor(1, 3, FormigaColor.FromHex("#991B1B"));
```

---

### `SelectRow`

```csharp
public void SelectRow(int rowIndex, int columnIndex = -1)
```

- **Para que serve**: Seleciona a linha (e opcionalmente a coluna) informada. Se `rowIndex` for inválido, limpa a seleção sem disparar eventos. Para índice válido, garante visibilidade via `EnsureRowVisible`, redesenha, dispara `OnRowSelected` e, se `columnIndex >= 0`, dispara também `OnCellClicked`.
- **Parâmetros**:
  - `rowIndex` (`int`): Índice da linha (`-1` limpa a seleção).
  - `columnIndex` (`int`, padrão `-1`): Índice da coluna clicada.
- **Retorno**: `void`.
- **Como usar**:

```csharp
table.SelectRow(0);     // Seleciona a primeira linha
table.SelectRow(2, 1);  // Seleciona linha 2 e dispara OnCellClicked para coluna 1
table.SelectRow(-1);    // Limpa a seleção
```

---

### `HandleHeaderClick`

```csharp
public void HandleHeaderClick(int columnIndex)
```

- **Para que serve**: Processa o clique no cabeçalho de uma coluna: se `AllowColumnSort` e `column.Sortable` forem verdadeiros, ordena pela coluna via `SortByColumn(columnIndex)`; em seguida dispara `OnHeaderClicked`.
- **Parâmetros**:
  - `columnIndex` (`int`): Índice da coluna clicada.
- **Retorno**: `void`.
- **Como usar**:

```csharp
table.HandleHeaderClick(2);
```

---

### `SortByColumn`

```csharp
public void SortByColumn(int columnIndex, bool? ascending = null)
```

- **Para que serve**: Ordena `Rows` com base no texto da célula em `columnIndex`. Tenta comparar numericamente (`double.TryParse` com `CultureInfo.InvariantCulture`); caso contrário, compara alfabeticamente (`StringComparer.CurrentCultureIgnoreCase`). Se `ascending` for `null`, alterna a direção ao ordenar novamente pela mesma coluna ou usa crescente ao trocar de coluna. Atualiza `SelectedRowIndex` para continuar apontando para a mesma `TableRow` selecionada anteriormente.
- **Parâmetros**:
  - `columnIndex` (`int`): Índice da coluna de ordenação.
  - `ascending` (`bool?`, padrão `null`): `true` para crescente, `false` para decrescente, ou `null` para alternar automaticamente.
- **Retorno**: `void`.
- **Como usar**:

```csharp
table.SortByColumn(2, ascending: false); // Ordena por Preço decrescente
table.SortByColumn(1);                   // Alterna ordenação por Produto
```

---

### `SelectNextRow`

```csharp
public void SelectNextRow()
```

- **Para que serve**: Avança a seleção para a próxima linha (ou linha `0` se nenhuma estiver selecionada), preservando `SelectedColumnIndex`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
table.SelectNextRow();
```

---

### `SelectPreviousRow`

```csharp
public void SelectPreviousRow()
```

- **Para que serve**: Move a seleção para a linha anterior (ou última linha se nenhuma estiver selecionada), preservando `SelectedColumnIndex`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
table.SelectPreviousRow();
```

---

### `EnsureRowVisible`

```csharp
public void EnsureRowVisible(int rowIndex)
```

- **Para que serve**: Ajusta `ScrollY` para que a linha no índice informado fique totalmente visível no corpo da tabela.
- **Parâmetros**:
  - `rowIndex` (`int`): Índice da linha.
- **Retorno**: `void`.
- **Como usar**:

```csharp
table.EnsureRowVisible(table.Rows.Count - 1);
```

---

### `ScrollBy`

```csharp
public void ScrollBy(float deltaX, float deltaY)
```

- **Para que serve**: Desloca a rolagem horizontal (`deltaX`) e vertical (`deltaY`) simultaneamente dentro de `[0, MaxScrollX]` e `[0, MaxScrollY]`, invalidando o componente apenas se houver mudança efetiva.
- **Parâmetros**:
  - `deltaX` (`float`): Deslocamento horizontal em pixels lógicos.
  - `deltaY` (`float`): Deslocamento vertical em pixels lógicos.
- **Retorno**: `void`.
- **Como usar**:

```csharp
table.ScrollBy(40f, 68f);
```

---

### `UpdateScrollBounds` (`internal`)

```csharp
internal void UpdateScrollBounds()
```

- **Para que serve**: Recalcula `MaxScrollX` e `MaxScrollY` considerando a interdependência entre as duas barras de rolagem (quando a aparição da barra horizontal reduz a altura útil e exige barra vertical), ajustando `ScrollX` e `ScrollY` dentro dos novos limites.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar** *(uso interno)*:

```csharp
table.UpdateScrollBounds();
```

---

### `Dispose`

```csharp
public override void Dispose()
```

- **Para que serve**: Limpa os eventos (`OnRowSelected`, `OnCellClicked`, `OnHeaderClicked`), esvazia colunas e linhas, e chama `base.Dispose()`.
- **Parâmetros**: Nenhum.
- **Retorno**: `void`.
- **Como usar**:

```csharp
table.Dispose();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Estoque de Produtos", width: 680, height: 400);

    var lblSel = api.CreateText(page, "Clique em uma linha ou cabeçalho para ordenar", x: 20, y: 344, width: 640, fontSize: 13);

    var table = api.CreateTableView(page, new TableViewOptions
    {
        X = 20,
        Y = 20,
        Width = 640,
        Height = 260,
        GridLines = TableGridLinesVisibility.Both,
        GridLineColor = FormigaColor.FromHex("#334155"),
        HeaderFillColor = FormigaColor.FromHex("#1E293B"),
        HeaderTextColor = FormigaColor.FromHex("#F8FAFC"),
        UseAlternatingRowColors = true,
        Columns =
        [
            new TableColumn("Código", 90, TextAlignment.Center),
            new TableColumn("Descrição", 260),
            new TableColumn("Qtd", 90, TextAlignment.Right),
            new TableColumn("Preço (R$)", 120, TextAlignment.Right)
        ],
        Rows =
        [
            new TableRow("101", "Notebook Pro 15", "12", "6499.00"),
            new TableRow("102", "Monitor 4K 27\"", "3", "2199.50"),
            new TableRow("103", "Cadeira Ergonômica", "0", "1450.00")
        ],
        OnCellClicked = (row, r, c) =>
        {
            lblSel.Text = $"Selecionado [{r},{c}]: {row.Cells[1].Text} (valor: {row.Cells[c].Text})";
        },
        OnHeaderClicked = (col, c) =>
        {
            lblSel.Text = $"Ordenado por '{col.Header}'";
        }
    });

    // Destaca a célula de estoque zerado
    table.SetCellFillColor(2, 2, FormigaColor.FromHex("#7F1D1D"));

    api.CreateButton(page, "Ordenar por Preço", x: 20, y: 294, width: 170, height: 36, onClick: () =>
    {
        table.SortByColumn(3);
    });

    api.CreateButton(page, "Adicionar Produto", x: 202, y: 294, width: 170, height: 36, onClick: () =>
    {
        int nextId = 101 + table.Rows.Count;
        table.AddRow(nextId.ToString(), $"Item Novo #{nextId}", "15", "99.90");
        table.SelectRow(table.Rows.Count - 1);
    });
});
```
