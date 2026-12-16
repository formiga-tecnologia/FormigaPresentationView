# FormigaChartFilter

- **Finalidade:** Barra interativa de filtros para um ou mais componentes `FormigaChart`, com chips clicáveis de categorias, controle de valor mínimo/máximo, busca textual, predicado customizado e botão de reset em tempo real.
- **Namespace:** `FormigaPresentationView.APIFormiga.Components`
- **Arquivo fonte:** `APIFormiga/Components/FormigaChartFilter.cs`
- **Herança / Interfaces:** `FormigaChartFilter : FormigaView` (`public sealed class`)

---

## Visão Geral

`FormigaChartFilter` atua como controlador de filtragem ao vivo para gráficos `FormigaChart`. Assim que um gráfico é vinculado (`AttachChart` ou `ChartFilterOptions.TargetCharts` ou `ChartOptions.Filter`), o filtro extrai automaticamente todas as categorias distintas da fonte de dados do gráfico (e continua sincronizando sempre que `SourceDataChanged` ocorre).

O usuário pode clicar em chips de categoria (em modo de seleção simples ou múltipla), ajustar o valor mínimo com os botões de passo (`StepMinValue`), aplicar buscas textuais (`SearchQuery` — pesquisando em `Label`, `Category` e `Series`), combinar um `CustomPredicate` programático ou limpar tudo com `Reset()`. Cada mudança reaplica automaticamente o filtro em todos os gráficos conectados e dispara `OnFilterChanged` com o resumo consolidado (`ChartFilterState`).

---

## Tipos Auxiliares, Opções e Enums

### Classe `ChartFilterChipRect`

Representa a área geométrica interativa de cada chip/botão renderizado dentro do `FormigaChartFilter`.

| Propriedade | Tipo | Acesso | Descrição |
| --- | --- | --- | --- |
| `Key` | `string` | `required init` | Chave identificadora do chip (ex.: nome da categoria ou identificador do botão). |
| `Label` | `string` | `required init` | Texto exibido no chip. |
| `Bounds` | `RectF` | `required init` | Retângulo clicável do chip. |
| `IsAllButton` | `bool` | `init` | Indica o chip "Todos" (limpa seleção de categorias). |
| `IsResetButton` | `bool` | `init` | Indica o botão de reset total. |
| `IsMinStepDown` | `bool` | `init` | Indica o botão de decremento do valor mínimo (`-MinValueStep`). |
| `IsMinStepUp` | `bool` | `init` | Indica o botão de incremento do valor mínimo (`+MinValueStep`). |

### Classe `ChartFilterState`

Snapshot consolidado entregue pelo evento `OnFilterChanged` após cada aplicação de filtro.

| Propriedade | Tipo | Padrão / Acesso | Descrição |
| --- | --- | --- | --- |
| `SelectedCategories` | `IReadOnlyCollection<string>` | `required init` | Categorias atualmente selecionadas. |
| `MinValue` | `float?` | `init` | Valor mínimo ativo do eixo Y (ou `null`). |
| `MaxValue` | `float?` | `init` | Valor máximo ativo do eixo Y (ou `null`). |
| `SearchQuery` | `string` | `string.Empty` | Texto de busca ativo. |
| `TotalMatchingPoints` | `int` | `init` | Soma dos pontos filtrados em todos os gráficos vinculados. |
| `TotalSourcePoints` | `int` | `init` | Soma total dos pontos de origem em todos os gráficos vinculados. |

### Classe `ChartFilterOptions`

Opções de criação do filtro via `new FormigaChartFilter(options)` ou `api.CreateChartFilter(page, options, parentPanel)`.

| Propriedade | Tipo | Padrão | Descrição |
| --- | --- | --- | --- |
| `Title` | `string` | `"Filtro:"` | Texto inicial exibido à esquerda dos chips. |
| `Categories` | `List<string>` | `new()` | Categorias pré-definidas opcionais (complementadas automaticamente pelas categorias dos gráficos vinculados). |
| `TargetCharts` | `List<FormigaChart>` | `new()` | Lista de gráficos já vinculados na criação. |
| `AllowMultipleCategories` | `bool` | `true` | Permite selecionar várias categorias simultaneamente (`true`) ou apenas uma por vez (`false`). |
| `ShowMinValueControl` | `bool` | `true` | Exibe os controles `-`/`+` de valor mínimo na barra. |
| `MinValueStep` | `float` | `10f` | Incremento/decremento por clique no controle de valor mínimo (mínimo garantido: `1f`). |
| `MinValue` | `float?` | `null` | Valor mínimo inicial do eixo Y. |
| `MaxValue` | `float?` | `null` | Valor máximo inicial do eixo Y. |
| `SearchQuery` | `string` | `string.Empty` | Texto inicial de busca. |
| `ShowResetButton` | `bool` | `true` | Exibe ou oculta o botão de limpar filtros. |
| `X` | `float` | `0f` | Posição X inicial. |
| `Y` | `float` | `0f` | Posição Y inicial. |
| `Width` | `float` | `640f` | Largura inicial. |
| `Height` | `float` | `46f` | Altura inicial. |
| `CornerRadius` | `float?` | `null` | Raio de arredondamento opcional. |
| `Opacity` | `float` | `1f` | Opacidade inicial (`0f` a `1f`). |
| `BackgroundColor` | `FormigaColor?` | `null` | Cor de fundo customizada. |
| `BorderColor` | `FormigaColor?` | `null` | Cor de borda customizada. |
| `AccentColor` | `FormigaColor?` | `null` | Cor de destaque dos chips ativos. |
| `TextColor` | `FormigaColor?` | `null` | Cor dos textos. |
| `HorizontalAlignment` | `HorizontalAlignment` | `HorizontalAlignment.Left` | Alinhamento horizontal. |
| `VerticalAlignment` | `VerticalAlignment` | `VerticalAlignment.Top` | Alinhamento vertical. |
| `Margin` | `Thickness` | `Thickness.Zero` | Margens externas. |
| `OnFilterChanged` | `Action<ChartFilterState>?` | `null` | Callback inscrito automaticamente em `OnFilterChanged`. |

---

## Construtores

### `FormigaChartFilter(ChartFilterOptions? options = null)`

```csharp
public FormigaChartFilter(ChartFilterOptions? options = null)
```

- **Parâmetros:**
  - `options`: Opções iniciais opcionais. Se `null`, utiliza os valores padrão.
- **Comportamento:** Configura estilos, layout, deduplica `options.Categories` (ignorando maiúsculas/minúsculas e strings em branco), inscreve `OnFilterChanged` e chama `AttachChart` para cada gráfico presente em `options.TargetCharts`.
- **Exemplo:**
```csharp
var filter = new FormigaChartFilter(new ChartFilterOptions
{
    Title = "Canais:",
    TargetCharts = [chart],
    AllowMultipleCategories = true,
    MinValueStep = 25f
});
```

---

## Propriedades e Eventos

### Propriedades

| Nome | Tipo | Acesso / Padrão | Descrição |
| --- | --- | --- | --- |
| `CanFocus` | `bool` | `override get` (`true`) | Permite foco no componente. |
| `Title` | `string` | `get; set;` (`"Filtro:"`) | Rótulo de título do filtro. |
| `AllowMultipleCategories` | `bool` | `get; set;` (`true`) | Controla seleção simples vs. múltipla de categorias. |
| `ShowMinValueControl` | `bool` | `get; set;` (`true`) | Exibe/oculta controle de valor mínimo. |
| `MinValueStep` | `float` | `get; set;` (`10f`) | Passo mínimo de ajuste (`>= 1f`). |
| `MinValue` | `float?` | `get; set;` (`null`) | Valor mínimo ativo; ao alterar, chama `ApplyToCharts()`. |
| `MaxValue` | `float?` | `get; set;` (`null`) | Valor máximo ativo; ao alterar, chama `ApplyToCharts()`. |
| `SearchQuery` | `string` | `get; set;` (`""`) | Busca textual em `Label`, `Category` e `Series`; ao alterar, chama `ApplyToCharts()`. |
| `ShowResetButton` | `bool` | `get; set;` (`true`) | Exibe/oculta botão de reset. |
| `CustomPredicate` | `Func<ChartDataPoint, bool>?` | `get; set;` (`null`) | Regra extra customizada; ao alterar, chama `ApplyToCharts()`. |
| `CornerRadius` | `float?` | `get; set;` (`null`) | Raio de borda. |
| `BackgroundColor` | `FormigaColor?` | `get; set;` (`null`) | Cor de fundo customizada. |
| `BorderColor` | `FormigaColor?` | `get; set;` (`null`) | Cor de borda customizada. |
| `AccentColor` | `FormigaColor?` | `get; set;` (`null`) | Cor de destaque dos chips ativos. |
| `TextColor` | `FormigaColor?` | `get; set;` (`null`) | Cor de texto customizada. |
| `Categories` | `IReadOnlyList<string>` | `get` | Lista de categorias disponíveis para exibição como chips. |
| `SelectedCategories` | `IReadOnlyCollection<string>` | `get` | Categorias atualmente selecionadas. |
| `AttachedCharts` | `IReadOnlyList<FormigaChart>` | `get` | Lista de gráficos vinculados a este filtro. |
| `ChipRects` | `IReadOnlyList<ChartFilterChipRect>` | `get` | Retângulos interativos dos chips calculados na renderização. |
| `IsAllCategoriesActive` | `bool` | `get` | Retorna `true` quando nenhuma categoria específica está selecionada (`SelectedCategories.Count == 0`). |
| `HasActiveFilter` | `bool` | `get` | Retorna `true` se houver categoria selecionada, `MinValue`, `MaxValue`, `SearchQuery` ou `CustomPredicate`. |
| `HoveredChipKey` | `string?` | `get; internal set;` (`null`) | Chave do chip sob o cursor do mouse. |

### Eventos

| Nome | Tipo | Descrição |
| --- | --- | --- |
| `OnFilterChanged` | `event Action<ChartFilterState>?` | Disparado ao final de `ApplyToCharts()` com o estado atual e contagens consolidadas. |

---

## Métodos

### `AttachChart`

```csharp
public void AttachChart(FormigaChart chart)
```

- **Para que serve:** Vincula um `FormigaChart` ao filtro (evitando duplicatas), inscreve-se no evento `SourceDataChanged` do gráfico, sincroniza as categorias distintas existentes e aplica imediatamente o predicado `Matches` no gráfico.
- **Parâmetros:** `chart` — Gráfico não nulo a vincular.
- **Retorno:** `void`.
- **Como usar:**
```csharp
filter.AttachChart(barChart);
filter.AttachChart(pieChart);
```

---

### `DetachChart`

```csharp
public bool DetachChart(FormigaChart chart)
```

- **Para que serve:** Desvincula o gráfico do filtro, cancela a inscrição em `SourceDataChanged` e limpa o filtro daquele gráfico chamando `chart.ClearFilter()`.
- **Parâmetros:** `chart` — Gráfico a desvincular.
- **Retorno:** `true` se o gráfico estava vinculado e foi removido; caso contrário `false`.
- **Como usar:**
```csharp
filter.DetachChart(pieChart);
```

---

### `Matches`

```csharp
public bool Matches(ChartDataPoint point)
```

- **Para que serve:** Avalia se um `ChartDataPoint` satisfaz todos os critérios ativos do filtro: categorias selecionadas, faixa `[MinValue, MaxValue]`, correspondência de `SearchQuery` em `Label`/`Category`/`Series` (case-insensitive) e `CustomPredicate`.
- **Parâmetros:** `point` — Ponto de dado a testar.
- **Retorno:** `true` se o ponto deve permanecer visível no gráfico.
- **Como usar:**
```csharp
bool visivel = filter.Matches(new ChartDataPoint("Jan", 85f, "Web"));
```

---

### `IsCategorySelected`

```csharp
public bool IsCategorySelected(string category)
```

- **Para que serve:** Verifica se a categoria informada está atualmente selecionada (comparação insensível a maiúsculas/minúsculas).
- **Parâmetros:** `category` — Nome da categoria.
- **Retorno:** `bool`.
- **Como usar:**
```csharp
if (filter.IsCategorySelected("Web"))
    Console.WriteLine("Categoria Web ativa.");
```

---

### `ToggleCategory`

```csharp
public void ToggleCategory(string category)
```

- **Para que serve:** Alterna a seleção de uma categoria. Quando `AllowMultipleCategories` é `true`, adiciona ou remove apenas aquela categoria; quando é `false`, alterna exclusivamente para ela (ou limpa se já estava selecionada). Chama `ApplyToCharts()` em seguida.
- **Parâmetros:** `category` — Nome da categoria (ignorado se nulo/em branco).
- **Retorno:** `void`.
- **Como usar:**
```csharp
filter.ToggleCategory("Mobile");
```

---

### `SelectOnlyCategory`

```csharp
public void SelectOnlyCategory(string? category)
```

- **Para que serve:** Limpa todas as categorias selecionadas, seleciona exclusivamente `category` (se não nula/em branco) e chama `ApplyToCharts()`.
- **Parâmetros:** `category` — Nome da categoria desejada ou `null` para exibir todas.
- **Retorno:** `void`.
- **Como usar:**
```csharp
filter.SelectOnlyCategory("Loja");
```

---

### `Reset`

```csharp
public void Reset()
```

- **Para que serve:** Limpa todas as categorias selecionadas, zera `MinValue`, `MaxValue`, `SearchQuery` e `CustomPredicate`, e chama `ApplyToCharts()` restaurando todos os dados nos gráficos vinculados.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**
```csharp
filter.Reset();
```

---

### `StepMinValue`

```csharp
public void StepMinValue(float delta)
```

- **Para que serve:** Soma `delta` ao valor mínimo atual (considerando `0f` quando `MinValue` é `null`). Se o resultado for `<= 0f`, define `MinValue = null`; caso contrário, aplica o novo mínimo e chama `ApplyToCharts()`.
- **Parâmetros:** `delta` — Valor de incremento (positivo) ou decremento (negativo).
- **Retorno:** `void`.
- **Como usar:**
```csharp
filter.StepMinValue(20f);  // Aumenta o filtro de valor mínimo em +20
filter.StepMinValue(-20f); // Diminui o filtro de valor mínimo em -20
```

---

### `ApplyToCharts`

```csharp
public void ApplyToCharts()
```

- **Para que serve:** Percorre todos os gráficos vinculados (removendo automaticamente instâncias já descartadas com `IsDisposed`), aplica `Matches` (ou `null` se `!HasActiveFilter`), contabiliza `TotalMatchingPoints` e `TotalSourcePoints`, invalida o filtro e dispara `OnFilterChanged`.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**
```csharp
filter.ApplyToCharts();
```

---

### `HitTestChipKey`

```csharp
public string? HitTestChipKey(float localX, float localY)
```

- **Para que serve:** Retorna a chave (`Key`) do chip/botão sob o ponto `(localX, localY)`, ou `null` se nenhum chip estiver nessa posição.
- **Parâmetros:** `localX`, `localY` — Coordenadas do ponto.
- **Retorno:** `string?` com a chave do chip ou `null`.
- **Como usar:**
```csharp
string? hoveredKey = filter.HitTestChipKey(mouseX, mouseY);
```

---

### `HandleClickAt` *(internal)*

```csharp
internal bool HandleClickAt(float localX, float localY)
```

- **Para que serve:** Processa o clique do usuário em um dos chips renderizados (`IsAllButton`, `IsResetButton`, `IsMinStepDown`, `IsMinStepUp` ou alternância de categoria via `ToggleCategory`).
- **Parâmetros:** `localX`, `localY` — Coordenadas do clique.
- **Retorno:** `true` se um chip foi acionado; `false` caso contrário.

---

### `UpdateChipRects` *(internal)*

```csharp
internal void UpdateChipRects(List<ChartFilterChipRect> rects)
```

- **Para que serve:** Atualiza a coleção interna `ChipRects` com os retângulos calculados pelo renderizador no frame atual.
- **Parâmetros:** `rects` — Nova lista de chips posicionados.
- **Retorno:** `void`.

---

### `Dispose`

```csharp
public override void Dispose()
```

- **Para que serve:** Cancela a inscrição em `SourceDataChanged` de todos os gráficos vinculados, limpa todas as listas internas, limpa `OnFilterChanged` e chama `base.Dispose()`.
- **Parâmetros:** Nenhum.
- **Retorno:** `void`.
- **Como usar:**
```csharp
filter.Dispose();
```

---

## Exemplo Completo

```csharp
using FormigaPresentationView.APIFormiga.Application;
using FormigaPresentationView.APIFormiga.Components;

FormigaAPI.Run(api =>
{
    var page = api.CreatePage("Análise com Filtros", width: 960, height: 600);
    var resumo = api.CreateText(page, "Exibindo todos os dados.", x: 24, y: 80, width: 640);

    var dados = new List<ChartDataPoint>
    {
        new("Produto A", 120f, "Eletrônicos"),
        new("Produto B", 85f, "Eletrônicos"),
        new("Produto C", 45f, "Acessórios"),
        new("Produto D", 150f, "Serviços"),
        new("Produto E", 60f, "Acessórios")
    };

    var barChart = api.CreateChart(page, new ChartOptions
    {
        Title = "Vendas (Barras)",
        ChartType = ChartType.Bar,
        X = 24f,
        Y = 120f,
        Width = 440f,
        Height = 360f,
        Data = dados
    });

    var pieChart = api.CreateChart(page, new ChartOptions
    {
        Title = "Participação (Pizza)",
        ChartType = ChartType.Pie,
        X = 484f,
        Y = 120f,
        Width = 440f,
        Height = 360f,
        Data = dados
    });

    var filter = api.CreateChartFilter(page, new ChartFilterOptions
    {
        Title = "Categorias:",
        X = 24f,
        Y = 20f,
        Width = 900f,
        Height = 46f,
        AllowMultipleCategories = true,
        ShowMinValueControl = true,
        MinValueStep = 25f,
        ShowResetButton = true,
        TargetCharts = [barChart, pieChart],
        OnFilterChanged = state =>
        {
            string cats = state.SelectedCategories.Count == 0
                ? "Todas"
                : string.Join(", ", state.SelectedCategories);
            resumo.Text = $"Filtro ativo -> Categorias: {cats} | Mín: {state.MinValue?.ToString("0") ?? "sem limite"} | Pontos exibidos: {state.TotalMatchingPoints}/{state.TotalSourcePoints}";
        }
    });

    // Busca textual integrada com um FormigaInput
    api.CreateInput(page, new InputOptions
    {
        Placeholder = "Filtrar por nome ou categoria...",
        X = 24f,
        Y = 500f,
        Width = 340f,
        Height = 36f,
        OnTextChanged = text => filter.SearchQuery = text
    });
});
```
