using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>Tipo visual de gráfico suportado pelo <see cref="FormigaChart"/>.</summary>
public enum ChartType
{
    /// <summary>Gráfico de Barras verticais por categoria/rótulo.</summary>
    Bar,
    /// <summary>Gráfico de Pizza proporcional com fatias interativas.</summary>
    Pie,
    /// <summary>Gráfico de Linhas conectando pontos ao longo dos eixos X e Y.</summary>
    Line,
    /// <summary>Gráfico de Dispersão (Scatter) com pontos distribuídos nos eixos X e Y.</summary>
    Scatter
}

/// <summary>Ponto de dado usado como fonte dos eixos de um <see cref="FormigaChart"/>.</summary>
public sealed class ChartDataPoint
{
    public Guid Id { get; } = Guid.NewGuid();

    /// <summary>Rótulo exibido no eixo X, legenda ou tooltip.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Valor numérico do eixo Y (altura da barra, fatia da pizza ou coordenada Y).</summary>
    public float Value { get; set; }

    /// <summary>Valor numérico opcional do eixo X (usado principalmente em Dispersão e Linhas; se nulo usa o índice).</summary>
    public float? XValue { get; set; }

    /// <summary>Categoria usada para agrupamento, legenda e filtragem via <see cref="FormigaChartFilter"/>.</summary>
    public string Category { get; set; } = "Geral";

    /// <summary>Nome da série (opcional, útil para séries múltiplas em Linhas/Dispersão).</summary>
    public string Series { get; set; } = "Principal";

    /// <summary>Cor customizada opcional para este ponto/barra/fatia.</summary>
    public FormigaColor? Color { get; set; }

    /// <summary>Raio opcional do ponto no gráfico de dispersão (padrão: 6.5).</summary>
    public float PointRadius { get; set; } = 6.5f;

    /// <summary>Dado arbitrário associado ao item original da lista.</summary>
    public object? Tag { get; set; }

    public ChartDataPoint()
    {
    }

    public ChartDataPoint(
        string label,
        float value,
        string category = "Geral",
        float? xValue = null,
        FormigaColor? color = null,
        string series = "Principal",
        float pointRadius = 6.5f,
        object? tag = null)
    {
        Label = label ?? string.Empty;
        Value = value;
        Category = string.IsNullOrWhiteSpace(category) ? "Geral" : category;
        XValue = xValue;
        Color = color;
        Series = string.IsNullOrWhiteSpace(series) ? "Principal" : series;
        PointRadius = Math.Clamp(pointRadius, 3f, 24f);
        Tag = tag;
    }
}

/// <summary>Informações entregues quando o usuário clica em um elemento do gráfico.</summary>
public sealed class ChartElementEventArgs
{
    public required ChartDataPoint Point { get; init; }
    public required int FilteredIndex { get; init; }
    public required ChartType ChartType { get; init; }
    public float Percentage { get; init; }
    public PointF PointerPosition { get; init; }
}

/// <summary>Região geométrica interativa calculada durante a renderização de cada elemento do gráfico.</summary>
public sealed class ChartElementHitRegion
{
    public required int FilteredIndex { get; init; }
    public required ChartDataPoint Point { get; init; }
    public RectF Bounds { get; init; }
    public PointF Center { get; init; }
    public float Radius { get; init; }
    public bool IsPieSlice { get; init; }
    public float PieStartAngleDeg { get; init; }
    public float PieSweepAngleDeg { get; init; }
    public float PieOuterRadius { get; init; }
    public float Percentage { get; init; }

    public bool Contains(float x, float y)
    {
        if (IsPieSlice)
        {
            float dx = x - Center.X;
            float dy = y - Center.Y;
            float dist = MathF.Sqrt(dx * dx + dy * dy);
            if (dist > PieOuterRadius + 4f)
                return false;

            float angle = MathF.Atan2(dy, dx) * (180f / MathF.PI);
            float rel = NormalizeDegrees(angle - PieStartAngleDeg);
            return rel >= 0f && rel <= PieSweepAngleDeg;
        }

        if (Radius > 0f)
        {
            float dx = x - Center.X;
            float dy = y - Center.Y;
            float hitR = Math.Max(10f, Radius + 4f);
            return (dx * dx + dy * dy) <= (hitR * hitR);
        }

        return Bounds.Contains(x, y);
    }

    private static float NormalizeDegrees(float deg)
    {
        float r = deg % 360f;
        return r < 0f ? r + 360f : r;
    }
}

/// <summary>Opções de criação de um gráfico via API <c>CreateChart</c>.</summary>
public sealed class ChartOptions
{
    public string Title { get; set; } = string.Empty;
    public string XAxisLabel { get; set; } = string.Empty;
    public string YAxisLabel { get; set; } = string.Empty;
    public ChartType ChartType { get; set; } = ChartType.Bar;
    public List<ChartDataPoint> Data { get; set; } = new();
    public List<FormigaColor>? Palette { get; set; }
    public bool ShowGridLines { get; set; } = true;
    public bool ShowLegend { get; set; } = true;
    public bool ShowValueLabels { get; set; } = true;
    public bool ShowTooltipOnHover { get; set; } = true;
    public string EmptyText { get; set; } = "Nenhum dado corresponde ao filtro atual.";
    public FormigaChartFilter? Filter { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; } = 520f;
    public float Height { get; set; } = 320f;
    public float? CornerRadius { get; set; }
    public float Opacity { get; set; } = 1f;
    public FormigaColor? BackgroundColor { get; set; }
    public FormigaColor? BorderColor { get; set; }
    public FormigaColor? GridLineColor { get; set; }
    public FormigaColor? AxisColor { get; set; }
    public FormigaColor? TextColor { get; set; }
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Left;
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;
    public Thickness Margin { get; set; } = Thickness.Zero;
    public Action<ChartElementEventArgs>? OnElementClick { get; set; }
    public Action<IReadOnlyList<ChartDataPoint>>? OnDataFiltered { get; set; }
}

/// <summary>
/// Componente de gráficos interativos com fonte de dados baseada em listas, suportando:
/// <b>Barras</b> (<see cref="ChartType.Bar"/>), <b>Pizza</b> (<see cref="ChartType.Pie"/>),
/// <b>Linhas</b> (<see cref="ChartType.Line"/>) e <b>Dispersão</b> (<see cref="ChartType.Scatter"/>),
/// clique interativo nos elementos, tooltip de hover e integração ao vivo com <see cref="FormigaChartFilter"/>.
/// </summary>
public sealed class FormigaChart : FormigaView
{
    public static readonly FormigaColor[] DefaultPalette =
    [
        FormigaColor.FromHex("#2563EB"),
        FormigaColor.FromHex("#10B981"),
        FormigaColor.FromHex("#F59E0B"),
        FormigaColor.FromHex("#EF4444"),
        FormigaColor.FromHex("#8B5CF6"),
        FormigaColor.FromHex("#06B6D4"),
        FormigaColor.FromHex("#EC4899"),
        FormigaColor.FromHex("#84CC16")
    ];

    private readonly List<ChartDataPoint> _sourceData = new();
    private readonly List<ChartDataPoint> _filteredData = new();
    private readonly List<ChartElementHitRegion> _hitRegions = new();
    private readonly List<FormigaColor> _palette = new(DefaultPalette);

    private string _title = string.Empty;
    private string _xAxisLabel = string.Empty;
    private string _yAxisLabel = string.Empty;
    private string _emptyText = "Nenhum dado corresponde ao filtro atual.";
    private ChartType _chartType = ChartType.Bar;
    private bool _showGridLines = true;
    private bool _showLegend = true;
    private bool _showValueLabels = true;
    private bool _showTooltipOnHover = true;
    private float? _cornerRadius;
    private FormigaColor? _backgroundColor;
    private FormigaColor? _borderColor;
    private FormigaColor? _gridLineColor;
    private FormigaColor? _axisColor;
    private FormigaColor? _textColor;
    private Func<ChartDataPoint, bool>? _activeFilterPredicate;
    private int _selectedIndex = -1;

    public override bool CanFocus => true;

    public string Title
    {
        get => _title;
        set { _title = value ?? string.Empty; Invalidate(); }
    }

    public string XAxisLabel
    {
        get => _xAxisLabel;
        set { _xAxisLabel = value ?? string.Empty; Invalidate(); }
    }

    public string YAxisLabel
    {
        get => _yAxisLabel;
        set { _yAxisLabel = value ?? string.Empty; Invalidate(); }
    }

    public string EmptyText
    {
        get => _emptyText;
        set { _emptyText = value ?? string.Empty; Invalidate(); }
    }

    public ChartType ChartType
    {
        get => _chartType;
        set
        {
            if (_chartType == value) return;
            _chartType = value;
            HoveredElementIndex = -1;
            Invalidate();
        }
    }

    public bool ShowGridLines
    {
        get => _showGridLines;
        set { _showGridLines = value; Invalidate(); }
    }

    public bool ShowLegend
    {
        get => _showLegend;
        set { _showLegend = value; Invalidate(); }
    }

    public bool ShowValueLabels
    {
        get => _showValueLabels;
        set { _showValueLabels = value; Invalidate(); }
    }

    public bool ShowTooltipOnHover
    {
        get => _showTooltipOnHover;
        set { _showTooltipOnHover = value; Invalidate(); }
    }

    public float? CornerRadius
    {
        get => _cornerRadius;
        set { _cornerRadius = value; Invalidate(); }
    }

    public FormigaColor? BackgroundColor
    {
        get => _backgroundColor;
        set { _backgroundColor = value; Invalidate(); }
    }

    public FormigaColor? BorderColor
    {
        get => _borderColor;
        set { _borderColor = value; Invalidate(); }
    }

    public FormigaColor? GridLineColor
    {
        get => _gridLineColor;
        set { _gridLineColor = value; Invalidate(); }
    }

    public FormigaColor? AxisColor
    {
        get => _axisColor;
        set { _axisColor = value; Invalidate(); }
    }

    public FormigaColor? TextColor
    {
        get => _textColor;
        set { _textColor = value; Invalidate(); }
    }

    public IReadOnlyList<FormigaColor> Palette => _palette;

    /// <summary>Fonte de dados completa (antes da aplicação de filtros).</summary>
    public IReadOnlyList<ChartDataPoint> SourceData => _sourceData;

    /// <summary>Dados atualmente exibidos no gráfico (após aplicação do filtro ativo).</summary>
    public IReadOnlyList<ChartDataPoint> FilteredData => _filteredData;

    /// <summary>Regiões clicáveis calculadas para os elementos renderizados.</summary>
    public IReadOnlyList<ChartElementHitRegion> HitRegions => _hitRegions;

    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            int next = value >= 0 && value < _filteredData.Count ? value : -1;
            if (_selectedIndex == next) return;
            _selectedIndex = next;
            Invalidate();
        }
    }

    public ChartDataPoint? SelectedPoint =>
        _selectedIndex >= 0 && _selectedIndex < _filteredData.Count ? _filteredData[_selectedIndex] : null;

    public int HoveredElementIndex { get; internal set; } = -1;

    /// <summary>Disparado quando o usuário clica sobre uma barra, fatia de pizza ou ponto do gráfico.</summary>
    public event Action<ChartElementEventArgs>? OnElementClick;

    /// <summary>Disparado sempre que os dados exibidos mudam após aplicar/limpar um filtro.</summary>
    public event Action<IReadOnlyList<ChartDataPoint>>? OnDataFiltered;

    internal event Action? SourceDataChanged;

    public FormigaChart(ChartOptions? options = null)
    {
        if (options is null)
            return;

        _title = options.Title ?? string.Empty;
        _xAxisLabel = options.XAxisLabel ?? string.Empty;
        _yAxisLabel = options.YAxisLabel ?? string.Empty;
        _emptyText = options.EmptyText ?? "Nenhum dado corresponde ao filtro atual.";
        _chartType = options.ChartType;
        _showGridLines = options.ShowGridLines;
        _showLegend = options.ShowLegend;
        _showValueLabels = options.ShowValueLabels;
        _showTooltipOnHover = options.ShowTooltipOnHover;
        _cornerRadius = options.CornerRadius;
        _backgroundColor = options.BackgroundColor;
        _borderColor = options.BorderColor;
        _gridLineColor = options.GridLineColor;
        _axisColor = options.AxisColor;
        _textColor = options.TextColor;
        Opacity = options.Opacity;

        if (options.Palette is { Count: > 0 })
        {
            _palette.Clear();
            _palette.AddRange(options.Palette);
        }

        Layout.X = options.X;
        Layout.Y = options.Y;
        Layout.Width = options.Width;
        Layout.Height = options.Height;
        Layout.HorizontalAlignment = options.HorizontalAlignment;
        Layout.VerticalAlignment = options.VerticalAlignment;
        Layout.Margin = options.Margin;

        if (options.OnElementClick is not null)
            OnElementClick += options.OnElementClick;
        if (options.OnDataFiltered is not null)
            OnDataFiltered += options.OnDataFiltered;

        if (options.Data is { Count: > 0 })
            _sourceData.AddRange(options.Data);

        RebuildFilteredData(notify: false);

        options.Filter?.AttachChart(this);
    }

    /// <summary>Define a fonte de dados diretamente a partir de uma lista de <see cref="ChartDataPoint"/>.</summary>
    public void SetData(IEnumerable<ChartDataPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        _sourceData.Clear();
        _sourceData.AddRange(points);
        _selectedIndex = -1;
        HoveredElementIndex = -1;
        RebuildFilteredData(notify: true);
        SourceDataChanged?.Invoke();
    }

    /// <summary>
    /// Preenche os eixos do gráfico diretamente a partir de qualquer lista tipada (<see cref="IEnumerable{T}"/>),
    /// mapeando rótulo X, valor Y, categoria, valor X numérico, série e cor opcional.
    /// </summary>
    public void SetDataSource<T>(
        IEnumerable<T> source,
        Func<T, string> labelSelector,
        Func<T, float> yValueSelector,
        Func<T, string>? categorySelector = null,
        Func<T, float?>? xValueSelector = null,
        Func<T, string>? seriesSelector = null,
        Func<T, FormigaColor?>? colorSelector = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(labelSelector);
        ArgumentNullException.ThrowIfNull(yValueSelector);

        var list = new List<ChartDataPoint>();
        int idx = 0;
        foreach (T item in source)
        {
            list.Add(new ChartDataPoint(
                label: labelSelector(item),
                value: yValueSelector(item),
                category: categorySelector?.Invoke(item) ?? "Geral",
                xValue: xValueSelector?.Invoke(item) ?? idx,
                color: colorSelector?.Invoke(item),
                series: seriesSelector?.Invoke(item) ?? "Principal",
                tag: item));
            idx++;
        }

        SetData(list);
    }

    /// <summary>Preenche o gráfico a partir dos itens de um <see cref="FormigaList"/>.</summary>
    public void BindFromList(
        FormigaList list,
        Func<ListItem, float> valueSelector,
        Func<ListItem, string>? categorySelector = null,
        Func<ListItem, float?>? xValueSelector = null)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(valueSelector);

        SetDataSource(
            list.Items,
            item => item.Text,
            valueSelector,
            categorySelector ?? (item => item.Badge ?? "Geral"),
            xValueSelector);
    }

    /// <summary>Adiciona um ponto à fonte de dados e reaplica o filtro ativo.</summary>
    public void AddPoint(ChartDataPoint point)
    {
        ArgumentNullException.ThrowIfNull(point);
        _sourceData.Add(point);
        RebuildFilteredData(notify: true);
        SourceDataChanged?.Invoke();
    }

    /// <summary>Aplica um predicado de filtro sobre <see cref="SourceData"/>, atualizando imediatamente os valores exibidos.</summary>
    public void ApplyFilter(Func<ChartDataPoint, bool>? predicate)
    {
        _activeFilterPredicate = predicate;
        RebuildFilteredData(notify: true);
    }

    /// <summary>Remove o filtro ativo restaurando todos os registros da fonte de dados.</summary>
    public void ClearFilter() => ApplyFilter(null);

    /// <summary>Retorna todas as categorias distintas presentes na fonte de dados.</summary>
    public IReadOnlyList<string> GetDistinctCategories() =>
        _sourceData
            .Select(p => p.Category)
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    public FormigaColor GetColorForPoint(int index, ChartDataPoint point)
    {
        if (point.Color.HasValue)
            return point.Color.Value;

        if (_palette.Count == 0)
            return DefaultPalette[index % DefaultPalette.Length];

        return _palette[Math.Abs(index) % _palette.Count];
    }

    public int HitTestElement(float localX, float localY)
    {
        for (int i = _hitRegions.Count - 1; i >= 0; i--)
        {
            if (_hitRegions[i].Contains(localX, localY))
                return _hitRegions[i].FilteredIndex;
        }
        return -1;
    }

    internal void UpdateHitRegions(List<ChartElementHitRegion> regions)
    {
        _hitRegions.Clear();
        _hitRegions.AddRange(regions);
    }

    internal bool HandleElementClickAt(float localX, float localY, PointF pointer)
    {
        for (int i = _hitRegions.Count - 1; i >= 0; i--)
        {
            ChartElementHitRegion region = _hitRegions[i];
            if (!region.Contains(localX, localY))
                continue;

            _selectedIndex = region.FilteredIndex;
            Invalidate();

            OnElementClick?.Invoke(new ChartElementEventArgs
            {
                Point = region.Point,
                FilteredIndex = region.FilteredIndex,
                ChartType = _chartType,
                Percentage = region.Percentage,
                PointerPosition = pointer
            });
            return true;
        }

        if (_selectedIndex != -1)
        {
            _selectedIndex = -1;
            Invalidate();
        }

        return false;
    }

    private void RebuildFilteredData(bool notify)
    {
        ChartDataPoint? previousSelected = SelectedPoint;
        _filteredData.Clear();

        foreach (ChartDataPoint point in _sourceData)
        {
            if (_activeFilterPredicate is null || _activeFilterPredicate(point))
                _filteredData.Add(point);
        }

        _selectedIndex = previousSelected is not null ? _filteredData.IndexOf(previousSelected) : -1;
        if (HoveredElementIndex >= _filteredData.Count)
            HoveredElementIndex = -1;

        Invalidate();

        if (notify)
            OnDataFiltered?.Invoke(_filteredData);
    }

    public override void Dispose()
    {
        OnElementClick = null;
        OnDataFiltered = null;
        SourceDataChanged = null;
        _sourceData.Clear();
        _filteredData.Clear();
        _hitRegions.Clear();
        base.Dispose();
    }
}
