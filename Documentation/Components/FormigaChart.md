# FormigaChart

- **Finalidade:** Componente de gráficos interativos alimentados por listas (`Bar`, `Pie`, `Line` e `Scatter`), com paleta customizável, clique em elementos, tooltips ao passar o mouse e integração em tempo real com `FormigaChartFilter`.
- **Namespace:** `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte:** `APIFormiga/Components/FormigaChart.cs`
- **Herança / Interfaces:** `FormigaChart : FormigaView` (`public sealed class`)

---

## Visão Geral

`FormigaChart` permite renderizar visualizações de dados nativamente com SkiaSharp sem dependências externas de gráficos. Ele aceita dados diretamente como `ChartDataPoint`, a partir de qualquer coleção tipada `IEnumerable<T>` (`SetDataSource`) ou diretamente vinculados a um `FormigaList` (`BindFromList`).

O componente separa a fonte de dados completa (`SourceData`) dos dados efetivamente exibidos (`FilteredData`), permitindo aplicar predicados de filtragem (`ApplyFilter`) ou conectar um ou mais componentes `FormigaChartFilter` para atualização instantânea em dashboards interativos.

---

## Tipos Auxiliares, Opções e Enums

### Enum `ChartType`

Define o tipo visual do gráfico.

| Valor | Descrição |
| --- | --- |
| `Bar` | Gráfico de barras verticais por categoria/rótulo. |
| `Pie` | Gráfico de pizza proporcional com fatias interativas. |
| `Line` | Gráfico de linhas conectando pontos ao longo dos eixos X e Y. |
| `Scatter` | Gráfico de dispersão com pontos distribuídos nos eixos X e Y. |

### Classe `ChartDataPoint`

Representa um ponto de dado exibido no `FormigaChart`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Id` | `Guid` | `Guid.NewGuid()` *(somente leitura)* | Identificador único do ponto. |
| `Label` | `string` | `string.Empty` | Rótulo exibido no eixo X, legenda ou tooltip. |
| `Value` | `float` | `0f` | Valor numérico do eixo Y (altura da barra, proporção da fatia ou coordenada Y). |
| `XValue` | `float?` | `null` | Valor numérico opcional do eixo X (usado em `Scatter` e `Line`; se `null`, usa o índice). |
| `Category` | `string` | `"Geral"` | Categoria usada para agrupamento, legenda e filtragem via `FormigaChartFilter`. |
| `Series` | `string` | `"Principal"` | Nome da série (útil para múltiplas séries em `Line`/`Scatter`). |
| `Color` | `FormigaColor?` | `null` | Cor customizada opcional para este ponto/barra/fatia (sobrescreve a paleta). |
| `PointRadius` | `float` | `6.5f` | Raio do ponto no gráfico de dispersão (no construtor parametrizado, limitado em `[3f, 24f]`). |
| `Tag` | `object?` | `null` | Dado arbitrário (por exemplo, o objeto original `T` em `SetDataSource`). |

**Construtores de `ChartDataPoint`:**
- `public ChartDataPoint()`
- `public ChartDataPoint(string label, float value, string category = "Geral", float? xValue = null, FormigaColor? color = null, string series = "Principal", float pointRadius = 6.5f, object? tag = null)`

### Classe `ChartElementEventArgs`

Argumentos entregues no evento `OnElementClick` quando o usuário clica em uma barra, fatia ou ponto.

| Propriedade | Tipo | Acesso | Descrição |
| --- | --- | --- | --- |
| `Point` | `ChartDataPoint` | `required init` | Ponto de dado clicado. |
| `FilteredIndex` | `int` | `required init` | Índice do ponto em `FilteredData`. |
| `ChartType` | `ChartType` | `required init` | Tipo do gráfico no momento do clique. |
| `Percentage` | `float` | `init` | Percentual calculado do elemento (especialmente útil em gráficos de pizza). |
| `PointerPosition` | `PointF` | `init` | Posição do ponteiro no momento do clique. |

### Classe `ChartElementHitRegion`

Região geométrica interativa calculada pelo renderizador para cada elemento do gráfico.

| Propriedade | Tipo | Acesso | Descrição |
| --- | --- | --- | --- |
| `FilteredIndex` | `int` | `required init` | Índice correspondente em `FilteredData`. |
| `Point` | `ChartDataPoint` | `required init` | Ponto de dado associado. |
| `Bounds` | `RectF` | `init` | Retângulo delimitador (usado em barras). |
| `Center` | `PointF` | `init` | Centro geométrico (usado em pontos e fatias de pizza). |
| `Radius` | `float` | `init` | Raio do ponto (usado em `Line`/`Scatter`). |
| `IsPieSlice` | `bool` | `init` | Indica se a região representa uma fatia circular (`Pie`). |
| `PieStartAngleDeg` | `float` | `init` | Ângulo inicial da fatia em graus. |
| `PieSweepAngleDeg` | `float` | `init` | Abertura angular da fatia em graus. |
| `PieOuterRadius` | `float` | `init` | Raio externo da pizza. |
| `Percentage` | `float` | `init` | Percentual representado pelo elemento. |

**Método de `ChartElementHitRegion`:**
- `public bool Contains(float x, float y)` — Verifica se o ponto `(x, y)` pertence à região geométrica (testa setor angular para fatias de pizza com margem de `4f`, círculo com raio mínimo `10f` quando `Radius > 0`, ou `Bounds.Contains(x, y)` para barras).

### Classe `ChartOptions`

Opções de criação do gráfico via `new FormigaChart(options)` ou `api.CreateChart(page, options, parentPanel)`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Title` | `string` | `string.Empty` | Título exibido no topo do gráfico. |
| `XAxisLabel` | `string` | `string.Empty` | Rótulo do eixo X. |
| `YAxisLabel` | `string` | `string.Empty` | Rótulo do eixo Y. |
| `ChartType` | `ChartType` | `ChartType.Bar` | Tipo inicial do gráfico. |
| `Data` | `List<ChartDataPoint>` | `new()` | Pontos iniciais de dados. |
| `Palette` | `List<FormigaColor>?` | `null` | Paleta customizada opcional (substitui `DefaultPalette` se não vazia). |
| `ShowGridLines` | `bool` | `true` | Exibe linhas de grade auxiliares. |
| `ShowLegend` | `bool` | `true` | Exibe legenda de categorias/séries. |
| `ShowValueLabels` | `bool` | `true` | Exibe rótulos numéricos nos elementos. |
| `ShowTooltipOnHover` | `bool` | `true` | Exibe tooltip detalhado ao passar o mouse sobre elementos. |
| `EmptyText` | `string` | `"Nenhum dado corresponde ao filtro atual."` | Mensagem exibida quando `FilteredData` está vazia. |
| `Filter` | `FormigaChartFilter?` | `null` | Filtro opcional ao qual o gráfico será vinculado automaticamente na criação. |
| `X` | `float` | `0f` | Posição X inicial. |
| `Y` | `float` | `0f` | Posição Y inicial. |
| `Width` | `float` | `520f` | Largura inicial. |
| `Height` | `float` | `320f` | Altura inicial. |
| `CornerRadius` | `float?` | `null` | Raio de arredondamento opcional. |
| `Opacity` | `float` | `1f` | Opacidade (`0f` a `1f`). |
| `BackgroundColor` | `FormigaColor?` | `null` | Cor de fundo customizada. |
| `BorderColor` | `FormigaColor?` | `null` | Cor de borda customizada. |
| `GridLineColor` | `FormigaColor?` | `null` | Cor das linhas de grade. |
| `AxisColor` | `FormigaColor?` | `null` | Cor dos eixos X e Y. |
| `TextColor` | `FormigaColor?` | `null` | Cor dos textos e rótulos. |
| `HorizontalAlignment` | `HorizontalAlignment` | `HorizontalAlignment.Left` | Alinhamento horizontal. |
| `VerticalAlignment` | `VerticalAlignment` | `VerticalAlignment.Top` | Alinhamento vertical. |
| `Margin` | `Thickness` | `Thickness.Zero` | Margens externas. |
| `OnElementClick` | `Action<ChartElementEventArgs>?` | `null` | Callback inscrito automaticamente em `OnElementClick`. |
| `OnDataFiltered` | `Action<IReadOnlyList<ChartDataPoint>>?` | `null` | Callback inscrito automaticamente em `OnDataFiltered`. |

---

## Construtores

### `FormigaChart(ChartOptions? options = null)`

```csharp
public FormigaChart(ChartOptions? options = null)
```

- **Parâmetros:**
  - `options`: Opções iniciais opcionais. Se `null`, inicializa com valores padrão e lista de dados vazia.
- **Comportamento:** Configura propriedades visuais, paleta, layout, eventos, carrega `options.Data`, constrói `FilteredData` (sem notificar `OnDataFiltered`) e, caso `options.Filter` seja fornecido, chama `options.Filter.AttachChart(this)`.
- **Exemplo:**
```csharp
var chart = new FormigaChart(new ChartOptions
{
    Title = "Vendas por Mês",
    XAxisLabel = "Mês",
    YAxisLabel = "R$ (mil)",
    ChartType = ChartType.Bar,
    Width = 560f,
    Height = 320f,
    Data =
    [
        new ChartDataPoint("Jan", 42f, "Online"),
        new ChartDataPoint("Fev", 58f, "Online"),
        new ChartDataPoint("Mar", 35f, "Loja")
    ]
});
```

---

## Constantes/Campos Estáticos, Propriedades e Eventos

### Campo Estático

| Nome | Tipo | Descrição |
| --- | --- | --- |
| `DefaultPalette` | `public static readonly FormigaColor[]` | Paleta padrão com 8 cores (`#2563EB`, `#10B981`, `#F59E0B`, `#EF4444`, `#8B5CF6`, `#06B6D4`, `#EC4899`, `#84CC16`). |

### Propriedades

| Nome | Tipo | Acesso / Padrão | Descrição |
| --- | --- | --- | --- |
| `CanFocus` | `bool` | `override get` (`true`) | Permite que o gráfico receba foco. |
| `Title` | `string` | `get; set;` (`""`) | Título do gráfico. |
| `XAxisLabel` | `string` | `get; set;` (`""`) | Rótulo do eixo X. |
| `YAxisLabel` | `string` | `get; set;` (`""`) | Rótulo do eixo Y. |
| `EmptyText` | `string` | `get; set;` (`"Nenhum dado corresponde ao filtro atual."`) | Mensagem quando não há dados filtrados. |
| `ChartType` | `ChartType` | `get; set;` (`ChartType.Bar`) | Tipo visual atual; ao alterar, reseta `HoveredElementIndex` e invalida. |
| `ShowGridLines` | `bool` | `get; set;` (`true`) | Exibe/oculta linhas de grade. |
| `ShowLegend` | `bool` | `get; set;` (`true`) | Exibe/oculta legenda. |
| `ShowValueLabels` | `bool` | `get; set;` (`true`) | Exibe/oculta rótulos de valor. |
| `ShowTooltipOnHover` | `bool` | `get; set;` (`true`) | Exibe/oculta tooltip de hover. |
| `CornerRadius` | `float?` | `get; set;` (`null`) | Raio das bordas. |
| `BackgroundColor` | `FormigaColor?` | `get; set;` (`null`) | Cor de fundo customizada. |
| `BorderColor` | `FormigaColor?` | `get; set;` (`null`) | Cor de borda customizada. |
| `GridLineColor` | `FormigaColor?` | `get; set;` (`null`) | Cor das linhas de grade. |
| `AxisColor` | `FormigaColor?` | `get; set;` (`null`) | Cor dos eixos. |
| `TextColor` | `FormigaColor?` | `get; set;` (`null`) | Cor dos textos. |
| `Palette` | `IReadOnlyList<FormigaColor>` | `get` | Paleta de cores ativa. |
| `SourceData` | `IReadOnlyList<ChartDataPoint>` | `get` | Fonte completa de dados (antes do filtro). |
| `FilteredData` | `IReadOnlyList<ChartDataPoint>` | `get` | Dados efetivamente exibidos (após o filtro ativo). |
| `HitRegions` | `IReadOnlyList<ChartElementHitRegion>` | `get` | Regiões geométricas clicáveis geradas na última renderização. |
| `SelectedIndex` | `int` | `get; set;` (`-1`) | Índice selecionado em `FilteredData` (fora da faixa vira `-1`). |
| `SelectedPoint` | `ChartDataPoint?` | `get` | Ponto atualmente selecionado ou `null`. |
| `HoveredElementIndex` | `int` | `get; internal set;` (`-1`) | Índice do elemento sob o cursor do mouse. |

### Eventos

| Nome | Tipo | Visibilidade | Descrição |
| --- | --- | --- | --- |
| `OnElementClick` | `event Action<ChartElementEventArgs>?` | `public` | Disparado ao clicar em uma barra, fatia ou ponto do gráfico. |
| `OnDataFiltered` | `event Action<IReadOnlyList<ChartDataPoint>>?` | `public` | Disparado sempre que `FilteredData` é reconstruída após atualizar dados ou aplicar/limpar filtro. |
| `SourceDataChanged` | `event Action?` | `internal` | Disparado quando `SetData` ou `AddPoint` altera `SourceData` (usado pelo `FormigaChartFilter` para sincronizar categorias). |

---

## Métodos

### `SetData`

```csharp
public void SetData(IEnumerable<ChartDataPoint> points)
```

- **Para que serve:** Substitui toda a fonte de dados `SourceData` pelos pontos informados, limpa seleção/hover, reaplica o filtro ativo notificando `OnDataFiltered` e dispara `SourceDataChanged`.
- **Parâmetros:** `points` — Coleção não nula de `ChartDataPoint`.
- **Retorno:** `void`.
- **Como usar:**
```csharp
chart.SetData(
[
    new ChartDataPoint("Q1", 120f, "Vendas"),
    new ChartDataPoint("Q2", 165f, "Vendas"),
    new ChartDataPoint("Q3", 140f, "Serviços")
]);
```

---

### `SetDataSource<T>`

```csharp
public void SetDataSource<T>(
    IEnumerable<T> source,
    Func<T, string> labelSelector,
    Func<T, float> yValueSelector,
    Func<T, string>? categorySelector = null,
    Func<T, float?>? xValueSelector = null,
    Func<T, string>? seriesSelector = null,
    Func<T, FormigaColor?>? colorSelector = null)
```

- **Para que serve:** Converte diretamente qualquer lista de modelos de domínio (`IEnumerable<T>`) em pontos `ChartDataPoint` (armazenando o objeto original `T` em `Tag`), delegando para `SetData`. Se `xValueSelector` for omitido, atribui automaticamente o índice sequencial (`0, 1, 2...`).
- **Parâmetros:**
  - `source`: Coleção tipada não nula.
  - `labelSelector`: Extrai o rótulo (eixo X).
  - `yValueSelector`: Extrai o valor numérico (eixo Y).
  - `categorySelector`: Opcional; extrai a categoria (padrão `"Geral"`).
  - `xValueSelector`: Opcional; extrai o valor numérico X.
  - `seriesSelector`: Opcional; extrai o nome da série (padrão `"Principal"`).
  - `colorSelector`: Opcional; extrai uma cor customizada por item.
- **Retorno:** `void`.
- **Como usar:**
```csharp
record Venda(string Mes, float Valor, string Canal);
var vendas = new List<Venda> { new("Jan", 150f, "Web"), new("Fev", 210f, "App") };

chart.SetDataSource(
    vendas,
    labelSelector: v => v.Mes,
    yValueSelector: v => v.Valor,
    categorySelector: v => v.Canal);
```

---

### `BindFromList`

```csharp
public void BindFromList(
    FormigaList list,
    Func<ListItem, float> valueSelector,
    Func<ListItem, string>? categorySelector = null,
    Func<ListItem, float?>? xValueSelector = null)
```

- **Para que serve:** Alimenta o gráfico a partir dos itens de um componente `FormigaList`, utilizando `item.Text` como rótulo e `item.Badge ?? "Geral"` como categoria padrão.
- **Parâmetros:**
  - `list`: Instância não nula de `FormigaList`.
  - `valueSelector`: Função que extrai o valor numérico Y de cada `ListItem`.
  - `categorySelector`: Opcional; extrai a categoria de cada `ListItem`.
  - `xValueSelector`: Opcional; extrai o valor X de cada `ListItem`.
- **Retorno:** `void`.
- **Como usar:**
```csharp
chart.BindFromList(myList, item => Convert.ToSingle(item.Tag ?? 0f));
```

---

### `AddPoint`

```csharp
public void AddPoint(ChartDataPoint point)
```

- **Para que serve:** Acrescenta um único `ChartDataPoint` à fonte de dados, reaplica o filtro ativo, notifica `OnDataFiltered` e dispara `SourceDataChanged`.
- **Parâmetros:** `point` — Ponto não nulo a adicionar.
- **Retorno:** `void`.
- **Como usar:**
```csharp
chart.AddPoint(new ChartDataPoint("Abr", 92f, "Online"));
```

---

### `ApplyFilter`

```csharp
public void ApplyFilter(Func<ChartDataPoint, bool>? predicate)
```

- **Para que serve:** Define um predicado de filtragem sobre `SourceData`, atualiza imediatamente `FilteredData` (preservando `SelectedPoint` se continuar visível), invalida a view e dispara `OnDataFiltered`. Passar `null` remove o filtro.
- **Parâmetros:** `predicate` — Função booleana de filtro ou `null`.
- **Retorno:** `void`.
- **Como usar:**
```csharp
chart.ApplyFilter(p => p.Value >= 50f && p.Category == "Online");
```

---

### `ClearFilter`

```csharp
public void ClearFilter()
```

- **Para que serve:** Remove o filtro ativo chamando `ApplyFilter(null)` e restaura todos os registros de `SourceData`.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**
```csharp
chart.ClearFilter();
```

---

### `GetDistinctCategories`

```csharp
public IReadOnlyList<string> GetDistinctCategories()
```

- **Para que serve:** Retorna todas as categorias distintas não vazias presentes em `SourceData` (comparação insensível a maiúsculas/minúsculas).
- **Parâmetros:** Nenhum.
- **Retorno:** `IReadOnlyList<string>` com os nomes das categorias.
- **Como usar:**
```csharp
IReadOnlyList<string> categorias = chart.GetDistinctCategories();
```

---

### `GetColorForPoint`

```csharp
public FormigaColor GetColorForPoint(int index, ChartDataPoint point)
```

- **Para que serve:** Resolve a cor final de renderização para um ponto: retorna `point.Color` se definida; caso contrário, seleciona ciclicamente uma cor da `Palette` (ou de `DefaultPalette`).
- **Parâmetros:**
  - `index`: Índice do ponto.
  - `point`: Instância de `ChartDataPoint`.
- **Retorno:** `FormigaColor`.
- **Como usar:**
```csharp
FormigaColor cor = chart.GetColorForPoint(0, chart.FilteredData[0]);
```

---

### `HitTestElement`

```csharp
public int HitTestElement(float localX, float localY)
```

- **Para que serve:** Percorre `HitRegions` do topo para baixo e retorna o `FilteredIndex` do primeiro elemento que contém `(localX, localY)`, ou `-1`.
- **Parâmetros:** `localX`, `localY` — Coordenadas do ponto.
- **Retorno:** Índice em `FilteredData` ou `-1`.
- **Como usar:**
```csharp
int hoveredIdx = chart.HitTestElement(mouseX, mouseY);
```

---

### `UpdateHitRegions` *(internal)*

```csharp
internal void UpdateHitRegions(List<ChartElementHitRegion> regions)
```

- **Para que serve:** Substitui a lista interna de regiões clicáveis com as geometrias calculadas pelo `SkiaRenderer` durante o frame atual.
- **Parâmetros:** `regions` — Nova lista de `ChartElementHitRegion`.
- **Retorno:** `void`.

---

### `HandleElementClickAt` *(internal)*

```csharp
internal bool HandleElementClickAt(float localX, float localY, PointF pointer)
```

- **Para que serve:** Processa o clique em `(localX, localY)`, atualizando `SelectedIndex` e disparando `OnElementClick` com os detalhes do elemento atingido. Se o clique ocorrer fora de qualquer elemento, limpa a seleção.
- **Parâmetros:** `localX`, `localY`, `pointer`.
- **Retorno:** `true` se um elemento do gráfico foi clicado; `false` caso contrário.

---

### `Dispose`

```csharp
public override void Dispose()
```

- **Para que serve:** Remove todos os assinantes de eventos (`OnElementClick`, `OnDataFiltered`, `SourceDataChanged`), limpa as listas de dados e regiões de hit-test e invoca `base.Dispose()`.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**
```csharp
chart.Dispose();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;

record MetricaMensal(string Mes, float Receita, string Canal);

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Dashboard de Vendas", width: 920, height: 560);
    var detalhes = api.CreateText(page, "Clique em uma barra para ver os detalhes.", x: 24, y: 20, width: 640);

    var chart = api.CreateChart(page, new ChartOptions
    {
        Title = "Receita por Mês",
        XAxisLabel = "Mês",
        YAxisLabel = "R$ (mil)",
        ChartType = ChartType.Bar,
        X = 24f,
        Y = 110f,
        Width = 640f,
        Height = 380f,
        ShowGridLines = true,
        ShowLegend = true,
        ShowValueLabels = true,
        OnElementClick = args =>
        {
            detalhes.Text = $"Selecionado: {args.Point.Label} ({args.Point.Category}) = R$ {args.Point.Value:N1}k ({args.Percentage:N1}%)";
        }
    });

    var dados = new List<MetricaMensal>
    {
        new("Jan", 48f, "Web"),
        new("Fev", 62f, "Web"),
        new("Mar", 55f, "Mobile"),
        new("Abr", 79f, "Mobile"),
        new("Mai", 91f, "Loja")
    };
    chart.SetDataSource(dados, d => d.Mes, d => d.Receita, d => d.Canal);

    // Botões para alternar o tipo de gráfico dinamicamente
    api.CreateButton(page, "Barras", x: 690, y: 110, width: 140, height: 36, onClick: () => chart.ChartType = ChartType.Bar);
    api.CreateButton(page, "Pizza", x: 690, y: 156, width: 140, height: 36, onClick: () => chart.ChartType = ChartType.Pie);
    api.CreateButton(page, "Linhas", x: 690, y: 202, width: 140, height: 36, onClick: () => chart.ChartType = ChartType.Line);
    api.CreateButton(page, "Dispersão", x: 690, y: 248, width: 140, height: 36, onClick: () => chart.ChartType = ChartType.Scatter);
});
```
