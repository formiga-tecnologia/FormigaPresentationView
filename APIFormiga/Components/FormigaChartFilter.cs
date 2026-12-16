using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>Item de botão/chip interativo calculado no <see cref="FormigaChartFilter"/>.</summary>
public sealed class ChartFilterChipRect
{
    public required string Key { get; init; }
    public required string Label { get; init; }
    public required RectF Bounds { get; init; }
    public bool IsAllButton { get; init; }
    public bool IsResetButton { get; init; }
    public bool IsMinStepDown { get; init; }
    public bool IsMinStepUp { get; init; }
}

/// <summary>Estado atual consolidado do <see cref="FormigaChartFilter"/>.</summary>
public sealed class ChartFilterState
{
    public required IReadOnlyCollection<string> SelectedCategories { get; init; }
    public float? MinValue { get; init; }
    public float? MaxValue { get; init; }
    public string SearchQuery { get; init; } = string.Empty;
    public int TotalMatchingPoints { get; init; }
    public int TotalSourcePoints { get; init; }
}

/// <summary>Opções de criação do componente de filtro de gráficos via API <c>CreateChartFilter</c>.</summary>
public sealed class ChartFilterOptions
{
    public string Title { get; set; } = "Filtro:";
    public List<string> Categories { get; set; } = new();
    public List<FormigaChart> TargetCharts { get; set; } = new();
    public bool AllowMultipleCategories { get; set; } = true;
    public bool ShowMinValueControl { get; set; } = true;
    public float MinValueStep { get; set; } = 10f;
    public float? MinValue { get; set; }
    public float? MaxValue { get; set; }
    public string SearchQuery { get; set; } = string.Empty;
    public bool ShowResetButton { get; set; } = true;
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; } = 640f;
    public float Height { get; set; } = 46f;
    public float? CornerRadius { get; set; }
    public float Opacity { get; set; } = 1f;
    public FormigaColor? BackgroundColor { get; set; }
    public FormigaColor? BorderColor { get; set; }
    public FormigaColor? AccentColor { get; set; }
    public FormigaColor? TextColor { get; set; }
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Left;
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;
    public Thickness Margin { get; set; } = Thickness.Zero;
    public Action<ChartFilterState>? OnFilterChanged { get; set; }
}

/// <summary>
/// Componente interativo de filtro para <see cref="FormigaChart"/>.
/// Exibe chips clicáveis de categorias (extraídos automaticamente dos gráficos vinculados ou informados),
/// controle opcional de valor mínimo do eixo Y, filtro textual e botão de reset — atualizando todos os gráficos
/// conectados em tempo real assim que qualquer filtro é aplicado.
/// </summary>
public sealed class FormigaChartFilter : FormigaView
{
    private readonly List<string> _categories = new();
    private readonly HashSet<string> _selectedCategories = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<FormigaChart> _attachedCharts = new();
    private readonly List<ChartFilterChipRect> _chipRects = new();

    private string _title = "Filtro:";
    private bool _allowMultipleCategories = true;
    private bool _showMinValueControl = true;
    private float _minValueStep = 10f;
    private float? _minValue;
    private float? _maxValue;
    private string _searchQuery = string.Empty;
    private bool _showResetButton = true;
    private Func<ChartDataPoint, bool>? _customPredicate;
    private float? _cornerRadius;
    private FormigaColor? _backgroundColor;
    private FormigaColor? _borderColor;
    private FormigaColor? _accentColor;
    private FormigaColor? _textColor;

    public override bool CanFocus => true;

    public string Title
    {
        get => _title;
        set { _title = value ?? string.Empty; Invalidate(); }
    }

    public bool AllowMultipleCategories
    {
        get => _allowMultipleCategories;
        set { _allowMultipleCategories = value; Invalidate(); }
    }

    public bool ShowMinValueControl
    {
        get => _showMinValueControl;
        set { _showMinValueControl = value; Invalidate(); }
    }

    public float MinValueStep
    {
        get => _minValueStep;
        set => _minValueStep = Math.Max(1f, value);
    }

    public float? MinValue
    {
        get => _minValue;
        set
        {
            if (_minValue == value) return;
            _minValue = value;
            ApplyToCharts();
        }
    }

    public float? MaxValue
    {
        get => _maxValue;
        set
        {
            if (_maxValue == value) return;
            _maxValue = value;
            ApplyToCharts();
        }
    }

    public string SearchQuery
    {
        get => _searchQuery;
        set
        {
            string next = value ?? string.Empty;
            if (string.Equals(_searchQuery, next, StringComparison.Ordinal)) return;
            _searchQuery = next;
            ApplyToCharts();
        }
    }

    public bool ShowResetButton
    {
        get => _showResetButton;
        set { _showResetButton = value; Invalidate(); }
    }

    public Func<ChartDataPoint, bool>? CustomPredicate
    {
        get => _customPredicate;
        set { _customPredicate = value; ApplyToCharts(); }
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

    public FormigaColor? AccentColor
    {
        get => _accentColor;
        set { _accentColor = value; Invalidate(); }
    }

    public FormigaColor? TextColor
    {
        get => _textColor;
        set { _textColor = value; Invalidate(); }
    }

    public IReadOnlyList<string> Categories => _categories;
    public IReadOnlyCollection<string> SelectedCategories => _selectedCategories;
    public IReadOnlyList<FormigaChart> AttachedCharts => _attachedCharts;
    public IReadOnlyList<ChartFilterChipRect> ChipRects => _chipRects;

    public bool IsAllCategoriesActive => _selectedCategories.Count == 0;
    public bool HasActiveFilter =>
        _selectedCategories.Count > 0 || _minValue.HasValue || _maxValue.HasValue
        || !string.IsNullOrWhiteSpace(_searchQuery) || _customPredicate is not null;

    public string? HoveredChipKey { get; internal set; }

    public event Action<ChartFilterState>? OnFilterChanged;

    public FormigaChartFilter(ChartFilterOptions? options = null)
    {
        if (options is null)
            return;

        _title = options.Title ?? "Filtro:";
        _allowMultipleCategories = options.AllowMultipleCategories;
        _showMinValueControl = options.ShowMinValueControl;
        _minValueStep = Math.Max(1f, options.MinValueStep);
        _minValue = options.MinValue;
        _maxValue = options.MaxValue;
        _searchQuery = options.SearchQuery ?? string.Empty;
        _showResetButton = options.ShowResetButton;
        _cornerRadius = options.CornerRadius;
        _backgroundColor = options.BackgroundColor;
        _borderColor = options.BorderColor;
        _accentColor = options.AccentColor;
        _textColor = options.TextColor;
        Opacity = options.Opacity;

        Layout.X = options.X;
        Layout.Y = options.Y;
        Layout.Width = options.Width;
        Layout.Height = options.Height;
        Layout.HorizontalAlignment = options.HorizontalAlignment;
        Layout.VerticalAlignment = options.VerticalAlignment;
        Layout.Margin = options.Margin;

        if (options.Categories is { Count: > 0 })
        {
            foreach (string c in options.Categories.Distinct(StringComparer.OrdinalIgnoreCase))
                if (!string.IsNullOrWhiteSpace(c)) _categories.Add(c);
        }

        if (options.OnFilterChanged is not null)
            OnFilterChanged += options.OnFilterChanged;

        if (options.TargetCharts is { Count: > 0 })
        {
            foreach (FormigaChart chart in options.TargetCharts)
                AttachChart(chart);
        }
    }

    /// <summary>Vincula um gráfico a este filtro, sincronizando categorias e aplicando o filtro imediatamente.</summary>
    public void AttachChart(FormigaChart chart)
    {
        ArgumentNullException.ThrowIfNull(chart);
        if (_attachedCharts.Contains(chart))
            return;

        _attachedCharts.Add(chart);
        chart.SourceDataChanged += SyncCategoriesFromCharts;
        SyncCategoriesFromCharts();
        chart.ApplyFilter(Matches);
        Invalidate();
    }

    /// <summary>Desvincula um gráfico deste filtro.</summary>
    public bool DetachChart(FormigaChart chart)
    {
        if (_attachedCharts.Remove(chart))
        {
            chart.SourceDataChanged -= SyncCategoriesFromCharts;
            chart.ClearFilter();
            Invalidate();
            return true;
        }
        return false;
    }

    /// <summary>Avalia se um ponto de dado atende aos critérios atuais do filtro.</summary>
    public bool Matches(ChartDataPoint point)
    {
        if (_selectedCategories.Count > 0 && !_selectedCategories.Contains(point.Category))
            return false;

        if (_minValue.HasValue && point.Value < _minValue.Value)
            return false;

        if (_maxValue.HasValue && point.Value > _maxValue.Value)
            return false;

        if (!string.IsNullOrWhiteSpace(_searchQuery))
        {
            bool matchLabel = point.Label.Contains(_searchQuery, StringComparison.OrdinalIgnoreCase);
            bool matchCategory = point.Category.Contains(_searchQuery, StringComparison.OrdinalIgnoreCase);
            bool matchSeries = point.Series.Contains(_searchQuery, StringComparison.OrdinalIgnoreCase);
            if (!matchLabel && !matchCategory && !matchSeries)
                return false;
        }

        if (_customPredicate is not null && !_customPredicate(point))
            return false;

        return true;
    }

    public bool IsCategorySelected(string category) =>
        _selectedCategories.Contains(category);

    /// <summary>Alterna a seleção de uma categoria no filtro (suportando seleção simples ou múltipla).</summary>
    public void ToggleCategory(string category)
    {
        if (string.IsNullOrWhiteSpace(category))
            return;

        if (_allowMultipleCategories)
        {
            if (!_selectedCategories.Remove(category))
                _selectedCategories.Add(category);
        }
        else
        {
            bool wasSelected = _selectedCategories.Contains(category);
            _selectedCategories.Clear();
            if (!wasSelected)
                _selectedCategories.Add(category);
        }

        ApplyToCharts();
    }

    /// <summary>Seleciona exclusivamente uma categoria (ou limpa se nula/vazia).</summary>
    public void SelectOnlyCategory(string? category)
    {
        _selectedCategories.Clear();
        if (!string.IsNullOrWhiteSpace(category))
            _selectedCategories.Add(category);
        ApplyToCharts();
    }

    /// <summary>Limpa todas as seleções, faixa de valores e busca, exibindo todos os dados nos gráficos.</summary>
    public void Reset()
    {
        _selectedCategories.Clear();
        _minValue = null;
        _maxValue = null;
        _searchQuery = string.Empty;
        _customPredicate = null;
        ApplyToCharts();
    }

    public void StepMinValue(float delta)
    {
        float current = _minValue ?? 0f;
        float next = current + delta;
        _minValue = next <= 0f ? null : next;
        ApplyToCharts();
    }

    /// <summary>Reaplica o filtro atual em todos os gráficos vinculados.</summary>
    public void ApplyToCharts()
    {
        int totalMatch = 0;
        int totalSource = 0;

        for (int i = _attachedCharts.Count - 1; i >= 0; i--)
        {
            FormigaChart chart = _attachedCharts[i];
            if (chart.IsDisposed)
            {
                _attachedCharts.RemoveAt(i);
                continue;
            }

            chart.ApplyFilter(HasActiveFilter ? Matches : null);
            totalMatch += chart.FilteredData.Count;
            totalSource += chart.SourceData.Count;
        }

        Invalidate();

        OnFilterChanged?.Invoke(new ChartFilterState
        {
            SelectedCategories = _selectedCategories.ToList(),
            MinValue = _minValue,
            MaxValue = _maxValue,
            SearchQuery = _searchQuery,
            TotalMatchingPoints = totalMatch,
            TotalSourcePoints = totalSource
        });
    }

    public string? HitTestChipKey(float localX, float localY)
    {
        for (int i = 0; i < _chipRects.Count; i++)
        {
            if (_chipRects[i].Bounds.Contains(localX, localY))
                return _chipRects[i].Key;
        }
        return null;
    }

    internal bool HandleClickAt(float localX, float localY)
    {
        for (int i = 0; i < _chipRects.Count; i++)
        {
            ChartFilterChipRect chip = _chipRects[i];
            if (!chip.Bounds.Contains(localX, localY))
                continue;

            if (chip.IsAllButton)
            {
                _selectedCategories.Clear();
                ApplyToCharts();
                return true;
            }

            if (chip.IsResetButton)
            {
                Reset();
                return true;
            }

            if (chip.IsMinStepDown)
            {
                StepMinValue(-_minValueStep);
                return true;
            }

            if (chip.IsMinStepUp)
            {
                StepMinValue(_minValueStep);
                return true;
            }

            ToggleCategory(chip.Key);
            return true;
        }

        return false;
    }

    internal void UpdateChipRects(List<ChartFilterChipRect> rects)
    {
        _chipRects.Clear();
        _chipRects.AddRange(rects);
    }

    private void SyncCategoriesFromCharts()
    {
        var seen = new HashSet<string>(_categories, StringComparer.OrdinalIgnoreCase);
        foreach (FormigaChart chart in _attachedCharts)
        {
            if (chart.IsDisposed) continue;
            foreach (string cat in chart.GetDistinctCategories())
            {
                if (seen.Add(cat))
                    _categories.Add(cat);
            }
        }
        Invalidate();
    }

    public override void Dispose()
    {
        foreach (FormigaChart chart in _attachedCharts)
            chart.SourceDataChanged -= SyncCategoriesFromCharts;
        _attachedCharts.Clear();
        _categories.Clear();
        _selectedCategories.Clear();
        _chipRects.Clear();
        OnFilterChanged = null;
        base.Dispose();
    }
}
