using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>Visibilidade das linhas de grade da <see cref="FormigaTableView"/>.</summary>
public enum TableGridLinesVisibility
{
    Both,
    Horizontal,
    Vertical,
    None
}

/// <summary>Definição de coluna da <see cref="FormigaTableView"/>.</summary>
public sealed class TableColumn
{
    public string Header { get; set; } = string.Empty;
    public float Width { get; set; } = 130f;
    public float MinWidth { get; set; } = 48f;
    public TextAlignment Alignment { get; set; } = TextAlignment.Left;
    public bool Sortable { get; set; } = true;
    public FormigaColor? HeaderFillColor { get; set; }
    public FormigaColor? HeaderTextColor { get; set; }

    public TableColumn()
    {
    }

    public TableColumn(
        string header,
        float width = 130f,
        TextAlignment alignment = TextAlignment.Left,
        bool sortable = true,
        FormigaColor? headerFillColor = null,
        FormigaColor? headerTextColor = null)
    {
        Header = header ?? string.Empty;
        Width = Math.Max(36f, width);
        Alignment = alignment;
        Sortable = sortable;
        HeaderFillColor = headerFillColor;
        HeaderTextColor = headerTextColor;
    }
}

/// <summary>Célula individual de uma linha da <see cref="FormigaTableView"/> com preenchimento e texto customizáveis.</summary>
public sealed class TableCell
{
    public string Text { get; set; } = string.Empty;
    public FormigaColor? FillColor { get; set; }
    public FormigaColor? TextColor { get; set; }
    public bool Bold { get; set; }
    public TextAlignment? Alignment { get; set; }
    public object? Tag { get; set; }

    public TableCell()
    {
    }

    public TableCell(
        string text,
        FormigaColor? fillColor = null,
        FormigaColor? textColor = null,
        bool bold = false,
        TextAlignment? alignment = null,
        object? tag = null)
    {
        Text = text ?? string.Empty;
        FillColor = fillColor;
        TextColor = textColor;
        Bold = bold;
        Alignment = alignment;
        Tag = tag;
    }

    public static implicit operator TableCell(string text) => new(text);
}

/// <summary>Linha da <see cref="FormigaTableView"/> com cores de preenchimento e linha de grade customizáveis.</summary>
public sealed class TableRow
{
    public Guid Id { get; } = Guid.NewGuid();
    public List<TableCell> Cells { get; set; } = new();
    public FormigaColor? FillColor { get; set; }
    public FormigaColor? TextColor { get; set; }
    public FormigaColor? GridLineColor { get; set; }
    public object? Tag { get; set; }

    public TableRow()
    {
    }

    public TableRow(params string[] values)
    {
        foreach (string val in values)
            Cells.Add(new TableCell(val));
    }

    public TableRow(
        IEnumerable<TableCell> cells,
        FormigaColor? fillColor = null,
        FormigaColor? textColor = null,
        FormigaColor? gridLineColor = null,
        object? tag = null)
    {
        Cells = cells.ToList();
        FillColor = fillColor;
        TextColor = textColor;
        GridLineColor = gridLineColor;
        Tag = tag;
    }
}

/// <summary>Opções de criação de uma visão de tabela via API <c>CreateTableView</c>.</summary>
public sealed class TableViewOptions
{
    public List<TableColumn> Columns { get; set; } = new();
    public List<TableRow> Rows { get; set; } = new();
    public bool ShowHeader { get; set; } = true;
    public float HeaderHeight { get; set; } = 36f;
    public float RowHeight { get; set; } = 34f;
    public bool StretchColumns { get; set; } = true;
    public bool AllowColumnSort { get; set; } = true;

    // Cores de linhas / grade customizáveis
    public TableGridLinesVisibility GridLines { get; set; } = TableGridLinesVisibility.Both;
    public FormigaColor? GridLineColor { get; set; }
    public FormigaColor? HorizontalLineColor { get; set; }
    public FormigaColor? VerticalLineColor { get; set; }
    public FormigaColor? HeaderLineColor { get; set; }
    public float GridLineThickness { get; set; } = 1f;
    public FormigaColor? BorderColor { get; set; }

    // Cores de preenchimento customizáveis
    public FormigaColor? BackgroundColor { get; set; }
    public FormigaColor? HeaderFillColor { get; set; }
    public FormigaColor? HeaderTextColor { get; set; }
    public FormigaColor? RowFillColor { get; set; }
    public FormigaColor? AlternateRowFillColor { get; set; }
    public bool UseAlternatingRowColors { get; set; } = true;
    public FormigaColor? SelectedRowFillColor { get; set; }
    public FormigaColor? SelectedRowTextColor { get; set; }
    public FormigaColor? HoverRowFillColor { get; set; }
    public FormigaColor? TextColor { get; set; }

    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; } = 560f;
    public float Height { get; set; } = 260f;
    public float? CornerRadius { get; set; }
    public float? FontSize { get; set; }
    public float? HeaderFontSize { get; set; }
    public float Opacity { get; set; } = 1f;
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Left;
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;
    public Thickness Margin { get; set; } = Thickness.Zero;
    public Action<TableRow, int>? OnRowSelected { get; set; }
    public Action<TableRow, int, int>? OnCellClicked { get; set; }
    public Action<TableColumn, int>? OnHeaderClicked { get; set; }
}

/// <summary>
/// Visão de Tabela interativa com cores de linhas (grade horizontal, vertical, cabeçalho e por linha)
/// e cores de preenchimento (cabeçalho, linhas pares/ímpares, linha individual, célula individual, hover e seleção)
/// totalmente customizáveis, ordenação por coluna e barras de rolagem.
/// </summary>
public sealed class FormigaTableView : FormigaView
{
    private readonly List<TableColumn> _columns = new();
    private readonly List<TableRow> _rows = new();
    private bool _showHeader = true;
    private float _headerHeight = 36f;
    private float _rowHeight = 34f;
    private bool _stretchColumns = true;
    private bool _allowColumnSort = true;
    private TableGridLinesVisibility _gridLines = TableGridLinesVisibility.Both;
    private FormigaColor? _gridLineColor;
    private FormigaColor? _horizontalLineColor;
    private FormigaColor? _verticalLineColor;
    private FormigaColor? _headerLineColor;
    private float _gridLineThickness = 1f;
    private FormigaColor? _borderColor;
    private FormigaColor? _backgroundColor;
    private FormigaColor? _headerFillColor;
    private FormigaColor? _headerTextColor;
    private FormigaColor? _rowFillColor;
    private FormigaColor? _alternateRowFillColor;
    private bool _useAlternatingRowColors = true;
    private FormigaColor? _selectedRowFillColor;
    private FormigaColor? _selectedRowTextColor;
    private FormigaColor? _hoverRowFillColor;
    private FormigaColor? _textColor;
    private float? _cornerRadius;
    private float? _fontSize;
    private float? _headerFontSize;
    private int _selectedRowIndex = -1;
    private int _selectedColumnIndex = -1;
    private float _scrollX;
    private float _scrollY;

    public const float ScrollbarThickness = 10f;

    public override bool CanFocus => true;

    public IReadOnlyList<TableColumn> Columns => _columns;
    public IReadOnlyList<TableRow> Rows => _rows;

    public bool ShowHeader
    {
        get => _showHeader;
        set { _showHeader = value; UpdateScrollBounds(); Invalidate(); }
    }

    public float HeaderHeight
    {
        get => _headerHeight;
        set { _headerHeight = Math.Clamp(value, 24f, 80f); UpdateScrollBounds(); Invalidate(); }
    }

    public float RowHeight
    {
        get => _rowHeight;
        set { _rowHeight = Math.Clamp(value, 22f, 100f); UpdateScrollBounds(); Invalidate(); }
    }

    public bool StretchColumns
    {
        get => _stretchColumns;
        set { _stretchColumns = value; UpdateScrollBounds(); Invalidate(); }
    }

    public bool AllowColumnSort
    {
        get => _allowColumnSort;
        set { _allowColumnSort = value; Invalidate(); }
    }

    public TableGridLinesVisibility GridLines
    {
        get => _gridLines;
        set { _gridLines = value; Invalidate(); }
    }

    /// <summary>Cor padrão das linhas da grade (usada quando HorizontalLineColor / VerticalLineColor não estão definidas).</summary>
    public FormigaColor? GridLineColor
    {
        get => _gridLineColor;
        set { _gridLineColor = value; Invalidate(); }
    }

    /// <summary>Cor customizada das linhas horizontais entre registros.</summary>
    public FormigaColor? HorizontalLineColor
    {
        get => _horizontalLineColor;
        set { _horizontalLineColor = value; Invalidate(); }
    }

    /// <summary>Cor customizada das linhas verticais entre colunas.</summary>
    public FormigaColor? VerticalLineColor
    {
        get => _verticalLineColor;
        set { _verticalLineColor = value; Invalidate(); }
    }

    /// <summary>Cor customizada da linha separadora do cabeçalho.</summary>
    public FormigaColor? HeaderLineColor
    {
        get => _headerLineColor;
        set { _headerLineColor = value; Invalidate(); }
    }

    public float GridLineThickness
    {
        get => _gridLineThickness;
        set { _gridLineThickness = Math.Clamp(value, 0.5f, 4f); Invalidate(); }
    }

    public FormigaColor? BorderColor
    {
        get => _borderColor;
        set { _borderColor = value; Invalidate(); }
    }

    public FormigaColor? BackgroundColor
    {
        get => _backgroundColor;
        set { _backgroundColor = value; Invalidate(); }
    }

    /// <summary>Cor de preenchimento do cabeçalho da tabela.</summary>
    public FormigaColor? HeaderFillColor
    {
        get => _headerFillColor;
        set { _headerFillColor = value; Invalidate(); }
    }

    public FormigaColor? HeaderTextColor
    {
        get => _headerTextColor;
        set { _headerTextColor = value; Invalidate(); }
    }

    /// <summary>Cor de preenchimento das linhas (linhas pares quando zebrado está ativo).</summary>
    public FormigaColor? RowFillColor
    {
        get => _rowFillColor;
        set { _rowFillColor = value; Invalidate(); }
    }

    /// <summary>Cor de preenchimento das linhas alternadas (ímpares).</summary>
    public FormigaColor? AlternateRowFillColor
    {
        get => _alternateRowFillColor;
        set { _alternateRowFillColor = value; Invalidate(); }
    }

    public bool UseAlternatingRowColors
    {
        get => _useAlternatingRowColors;
        set { _useAlternatingRowColors = value; Invalidate(); }
    }

    /// <summary>Cor de preenchimento da linha selecionada.</summary>
    public FormigaColor? SelectedRowFillColor
    {
        get => _selectedRowFillColor;
        set { _selectedRowFillColor = value; Invalidate(); }
    }

    public FormigaColor? SelectedRowTextColor
    {
        get => _selectedRowTextColor;
        set { _selectedRowTextColor = value; Invalidate(); }
    }

    /// <summary>Cor de preenchimento ao passar o mouse sobre uma linha.</summary>
    public FormigaColor? HoverRowFillColor
    {
        get => _hoverRowFillColor;
        set { _hoverRowFillColor = value; Invalidate(); }
    }

    public FormigaColor? TextColor
    {
        get => _textColor;
        set { _textColor = value; Invalidate(); }
    }

    public float? CornerRadius
    {
        get => _cornerRadius;
        set { _cornerRadius = value; Invalidate(); }
    }

    public float? FontSize
    {
        get => _fontSize;
        set { _fontSize = value; Invalidate(); }
    }

    public float? HeaderFontSize
    {
        get => _headerFontSize;
        set { _headerFontSize = value; Invalidate(); }
    }

    public int SelectedRowIndex
    {
        get => _selectedRowIndex;
        set => SelectRow(value);
    }

    public int SelectedColumnIndex => _selectedColumnIndex;

    public TableRow? SelectedRow =>
        _selectedRowIndex >= 0 && _selectedRowIndex < _rows.Count ? _rows[_selectedRowIndex] : null;

    public int HoveredRowIndex { get; internal set; } = -1;
    public int HoveredHeaderIndex { get; internal set; } = -1;
    public int SortColumnIndex { get; private set; } = -1;
    public bool SortAscending { get; private set; } = true;

    public bool IsVerticalScrollbarHovered { get; internal set; }
    public bool IsHorizontalScrollbarHovered { get; internal set; }

    public float ScrollX
    {
        get => _scrollX;
        set
        {
            UpdateScrollBounds();
            float clamped = Math.Clamp(value, 0f, MaxScrollX);
            if (MathF.Abs(_scrollX - clamped) < 0.01f) return;
            _scrollX = clamped;
            Invalidate();
        }
    }

    public float ScrollY
    {
        get => _scrollY;
        set
        {
            UpdateScrollBounds();
            float clamped = Math.Clamp(value, 0f, MaxScrollY);
            if (MathF.Abs(_scrollY - clamped) < 0.01f) return;
            _scrollY = clamped;
            Invalidate();
        }
    }

    public float MaxScrollX { get; private set; }
    public float MaxScrollY { get; private set; }
    public bool HasHorizontalScrollbar => MaxScrollX > 0.5f;
    public bool HasVerticalScrollbar => MaxScrollY > 0.5f;

    public event Action<TableRow, int>? OnRowSelected;
    public event Action<TableRow, int, int>? OnCellClicked;
    public event Action<TableColumn, int>? OnHeaderClicked;

    public FormigaTableView(TableViewOptions? options = null)
    {
        if (options is null)
            return;

        _showHeader = options.ShowHeader;
        _headerHeight = Math.Clamp(options.HeaderHeight, 24f, 80f);
        _rowHeight = Math.Clamp(options.RowHeight, 22f, 100f);
        _stretchColumns = options.StretchColumns;
        _allowColumnSort = options.AllowColumnSort;
        _gridLines = options.GridLines;
        _gridLineColor = options.GridLineColor;
        _horizontalLineColor = options.HorizontalLineColor;
        _verticalLineColor = options.VerticalLineColor;
        _headerLineColor = options.HeaderLineColor;
        _gridLineThickness = Math.Clamp(options.GridLineThickness, 0.5f, 4f);
        _borderColor = options.BorderColor;
        _backgroundColor = options.BackgroundColor;
        _headerFillColor = options.HeaderFillColor;
        _headerTextColor = options.HeaderTextColor;
        _rowFillColor = options.RowFillColor;
        _alternateRowFillColor = options.AlternateRowFillColor;
        _useAlternatingRowColors = options.UseAlternatingRowColors;
        _selectedRowFillColor = options.SelectedRowFillColor;
        _selectedRowTextColor = options.SelectedRowTextColor;
        _hoverRowFillColor = options.HoverRowFillColor;
        _textColor = options.TextColor;
        _cornerRadius = options.CornerRadius;
        _fontSize = options.FontSize;
        _headerFontSize = options.HeaderFontSize;
        Opacity = options.Opacity;

        Layout.X = options.X;
        Layout.Y = options.Y;
        Layout.Width = options.Width;
        Layout.Height = options.Height;
        Layout.HorizontalAlignment = options.HorizontalAlignment;
        Layout.VerticalAlignment = options.VerticalAlignment;
        Layout.Margin = options.Margin;

        if (options.Columns is not null)
            _columns.AddRange(options.Columns);
        if (options.Rows is not null)
            _rows.AddRange(options.Rows);

        if (options.OnRowSelected is not null)
            OnRowSelected += options.OnRowSelected;
        if (options.OnCellClicked is not null)
            OnCellClicked += options.OnCellClicked;
        if (options.OnHeaderClicked is not null)
            OnHeaderClicked += options.OnHeaderClicked;
    }

    public RectF GetViewportRect()
    {
        float w = Math.Max(16f, Bounds.Width - (HasVerticalScrollbar ? ScrollbarThickness : 0f));
        float h = Math.Max(16f, Bounds.Height - (HasHorizontalScrollbar ? ScrollbarThickness : 0f));
        return new RectF(Bounds.X, Bounds.Y, w, h);
    }

    public RectF GetHeaderRect()
    {
        RectF vp = GetViewportRect();
        return _showHeader
            ? new RectF(vp.X, vp.Y, vp.Width, Math.Min(_headerHeight, vp.Height))
            : new RectF(vp.X, vp.Y, vp.Width, 0f);
    }

    public RectF GetBodyRect()
    {
        RectF vp = GetViewportRect();
        float headerH = _showHeader ? Math.Min(_headerHeight, vp.Height) : 0f;
        return new RectF(vp.X, vp.Y + headerH, vp.Width, Math.Max(0f, vp.Height - headerH));
    }

    public float[] ComputeColumnWidths()
    {
        if (_columns.Count == 0)
            return Array.Empty<float>();

        float[] widths = new float[_columns.Count];
        float totalRequested = 0f;
        for (int i = 0; i < _columns.Count; i++)
        {
            widths[i] = Math.Max(_columns[i].MinWidth, _columns[i].Width);
            totalRequested += widths[i];
        }

        RectF vp = GetViewportRect();
        if (_stretchColumns && totalRequested > 0f && totalRequested < vp.Width)
        {
            float scale = vp.Width / totalRequested;
            for (int i = 0; i < widths.Length; i++)
                widths[i] *= scale;
        }

        return widths;
    }

    public float GetTotalColumnsWidth()
    {
        float total = 0f;
        foreach (float w in ComputeColumnWidths())
            total += w;
        return total;
    }

    public RectF GetVerticalScrollbarTrackRect()
    {
        if (!HasVerticalScrollbar)
            return new RectF(0, 0, 0, 0);

        float headerH = _showHeader ? _headerHeight : 0f;
        float h = Math.Max(16f, Bounds.Height - headerH - (HasHorizontalScrollbar ? ScrollbarThickness : 0f));
        return new RectF(Bounds.Right - ScrollbarThickness, Bounds.Y + headerH, ScrollbarThickness, h);
    }

    public RectF GetVerticalScrollbarThumbRect()
    {
        if (!HasVerticalScrollbar)
            return new RectF(0, 0, 0, 0);

        RectF track = GetVerticalScrollbarTrackRect();
        float viewportH = Math.Max(1f, track.Height);
        float totalH = viewportH + MaxScrollY;
        float thumbH = Math.Clamp(track.Height * (viewportH / totalH), 22f, Math.Max(22f, track.Height - 4f));
        float travel = Math.Max(0f, track.Height - 4f - thumbH);
        float ratio = MaxScrollY > 0f ? _scrollY / MaxScrollY : 0f;
        return new RectF(track.X + 2f, track.Y + 2f + travel * ratio, Math.Max(4f, track.Width - 4f), thumbH);
    }

    public RectF GetHorizontalScrollbarTrackRect()
    {
        if (!HasHorizontalScrollbar)
            return new RectF(0, 0, 0, 0);

        float w = Math.Max(16f, Bounds.Width - (HasVerticalScrollbar ? ScrollbarThickness : 0f));
        return new RectF(Bounds.X, Bounds.Bottom - ScrollbarThickness, w, ScrollbarThickness);
    }

    public RectF GetHorizontalScrollbarThumbRect()
    {
        if (!HasHorizontalScrollbar)
            return new RectF(0, 0, 0, 0);

        RectF track = GetHorizontalScrollbarTrackRect();
        float viewportW = Math.Max(1f, track.Width);
        float totalW = viewportW + MaxScrollX;
        float thumbW = Math.Clamp(track.Width * (viewportW / totalW), 24f, Math.Max(24f, track.Width - 4f));
        float travel = Math.Max(0f, track.Width - 4f - thumbW);
        float ratio = MaxScrollX > 0f ? _scrollX / MaxScrollX : 0f;
        return new RectF(track.X + 2f + travel * ratio, track.Y + 2f, thumbW, Math.Max(4f, track.Height - 4f));
    }

    public int HitTestHeaderColumn(float localX, float localY)
    {
        if (!_showHeader || _columns.Count == 0)
            return -1;

        RectF header = GetHeaderRect();
        if (!header.Contains(localX, localY))
            return -1;

        return FindColumnAtX(localX, header.X);
    }

    public (int RowIndex, int ColumnIndex) HitTestCell(float localX, float localY)
    {
        RectF body = GetBodyRect();
        if (!body.Contains(localX, localY))
            return (-1, -1);

        int rowIdx = (int)MathF.Floor((localY - body.Y + _scrollY) / _rowHeight);
        if (rowIdx < 0 || rowIdx >= _rows.Count)
            return (-1, -1);

        int colIdx = FindColumnAtX(localX, body.X);
        return (rowIdx, colIdx);
    }

    private int FindColumnAtX(float localX, float originX)
    {
        float[] widths = ComputeColumnWidths();
        float cursor = originX - _scrollX;
        for (int i = 0; i < widths.Length; i++)
        {
            if (localX >= cursor && localX <= cursor + widths[i])
                return i;
            cursor += widths[i];
        }
        return -1;
    }

    public TableColumn AddColumn(TableColumn column)
    {
        ArgumentNullException.ThrowIfNull(column);
        _columns.Add(column);
        UpdateScrollBounds();
        Invalidate();
        return column;
    }

    public TableColumn AddColumn(string header, float width = 130f, TextAlignment alignment = TextAlignment.Left) =>
        AddColumn(new TableColumn(header, width, alignment));

    public TableRow AddRow(TableRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        _rows.Add(row);
        UpdateScrollBounds();
        Invalidate();
        return row;
    }

    public TableRow AddRow(params string[] values) => AddRow(new TableRow(values));

    public bool RemoveRow(int index)
    {
        if (index < 0 || index >= _rows.Count)
            return false;

        _rows.RemoveAt(index);
        if (_selectedRowIndex == index)
            _selectedRowIndex = -1;
        else if (_selectedRowIndex > index)
            _selectedRowIndex--;

        UpdateScrollBounds();
        Invalidate();
        return true;
    }

    public void ClearRows()
    {
        _rows.Clear();
        _selectedRowIndex = -1;
        _selectedColumnIndex = -1;
        _scrollY = 0f;
        UpdateScrollBounds();
        Invalidate();
    }

    /// <summary>Define a cor de preenchimento de uma linha específica.</summary>
    public void SetRowFillColor(int rowIndex, FormigaColor? fillColor)
    {
        if (rowIndex < 0 || rowIndex >= _rows.Count) return;
        _rows[rowIndex].FillColor = fillColor;
        Invalidate();
    }

    /// <summary>Define a cor da linha de grade inferior de uma linha específica.</summary>
    public void SetRowGridLineColor(int rowIndex, FormigaColor? lineColor)
    {
        if (rowIndex < 0 || rowIndex >= _rows.Count) return;
        _rows[rowIndex].GridLineColor = lineColor;
        Invalidate();
    }

    /// <summary>Define a cor de preenchimento de uma célula específica.</summary>
    public void SetCellFillColor(int rowIndex, int columnIndex, FormigaColor? fillColor)
    {
        if (rowIndex < 0 || rowIndex >= _rows.Count) return;
        TableRow row = _rows[rowIndex];
        if (columnIndex < 0 || columnIndex >= row.Cells.Count) return;
        row.Cells[columnIndex].FillColor = fillColor;
        Invalidate();
    }

    public void SelectRow(int rowIndex, int columnIndex = -1)
    {
        if (rowIndex < 0 || rowIndex >= _rows.Count)
        {
            _selectedRowIndex = -1;
            _selectedColumnIndex = -1;
            Invalidate();
            return;
        }

        _selectedRowIndex = rowIndex;
        _selectedColumnIndex = columnIndex;
        EnsureRowVisible(rowIndex);
        Invalidate();

        TableRow row = _rows[rowIndex];
        OnRowSelected?.Invoke(row, rowIndex);
        if (columnIndex >= 0)
            OnCellClicked?.Invoke(row, rowIndex, columnIndex);
    }

    public void HandleHeaderClick(int columnIndex)
    {
        if (columnIndex < 0 || columnIndex >= _columns.Count)
            return;

        TableColumn col = _columns[columnIndex];
        if (_allowColumnSort && col.Sortable)
            SortByColumn(columnIndex);

        OnHeaderClicked?.Invoke(col, columnIndex);
    }

    public void SortByColumn(int columnIndex, bool? ascending = null)
    {
        if (columnIndex < 0 || columnIndex >= _columns.Count)
            return;

        if (ascending.HasValue)
            SortAscending = ascending.Value;
        else if (SortColumnIndex == columnIndex)
            SortAscending = !SortAscending;
        else
            SortAscending = true;

        SortColumnIndex = columnIndex;

        TableRow? prevSelected = SelectedRow;
        _rows.Sort((a, b) =>
        {
            string va = columnIndex < a.Cells.Count ? a.Cells[columnIndex].Text : string.Empty;
            string vb = columnIndex < b.Cells.Count ? b.Cells[columnIndex].Text : string.Empty;

            int cmp;
            if (double.TryParse(va, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double da) &&
                double.TryParse(vb, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double db))
            {
                cmp = da.CompareTo(db);
            }
            else
            {
                cmp = StringComparer.CurrentCultureIgnoreCase.Compare(va, vb);
            }

            return SortAscending ? cmp : -cmp;
        });

        if (prevSelected is not null)
            _selectedRowIndex = _rows.IndexOf(prevSelected);

        Invalidate();
    }

    public void SelectNextRow()
    {
        if (_rows.Count == 0) return;
        int next = _selectedRowIndex < 0 ? 0 : Math.Min(_rows.Count - 1, _selectedRowIndex + 1);
        SelectRow(next, _selectedColumnIndex);
    }

    public void SelectPreviousRow()
    {
        if (_rows.Count == 0) return;
        int prev = _selectedRowIndex < 0 ? _rows.Count - 1 : Math.Max(0, _selectedRowIndex - 1);
        SelectRow(prev, _selectedColumnIndex);
    }

    public void EnsureRowVisible(int rowIndex)
    {
        if (rowIndex < 0 || rowIndex >= _rows.Count)
            return;

        UpdateScrollBounds();
        RectF body = GetBodyRect();
        float top = rowIndex * _rowHeight;
        float bottom = top + _rowHeight;

        if (top < _scrollY)
            _scrollY = Math.Clamp(top, 0f, MaxScrollY);
        else if (bottom > _scrollY + body.Height)
            _scrollY = Math.Clamp(bottom - body.Height, 0f, MaxScrollY);
    }

    public void ScrollBy(float deltaX, float deltaY)
    {
        UpdateScrollBounds();
        bool changed = false;
        if (MathF.Abs(deltaX) > 0.01f && MaxScrollX > 0f)
        {
            float next = Math.Clamp(_scrollX + deltaX, 0f, MaxScrollX);
            if (MathF.Abs(next - _scrollX) > 0.01f) { _scrollX = next; changed = true; }
        }
        if (MathF.Abs(deltaY) > 0.01f && MaxScrollY > 0f)
        {
            float next = Math.Clamp(_scrollY + deltaY, 0f, MaxScrollY);
            if (MathF.Abs(next - _scrollY) > 0.01f) { _scrollY = next; changed = true; }
        }
        if (changed) Invalidate();
    }

    internal void UpdateScrollBounds()
    {
        float headerH = _showHeader ? _headerHeight : 0f;
        float rawBodyH = Math.Max(16f, Bounds.Height - headerH);
        float totalRowsH = _rows.Count * _rowHeight;

        float rawTotalColW = 0f;
        foreach (TableColumn c in _columns)
            rawTotalColW += Math.Max(c.MinWidth, c.Width);

        bool needV = totalRowsH > rawBodyH + 0.5f;
        float availW = Math.Max(16f, Bounds.Width - (needV ? ScrollbarThickness : 0f));
        bool needH = rawTotalColW > availW + 0.5f;

        if (needH && !needV)
        {
            float adjBodyH = Math.Max(16f, rawBodyH - ScrollbarThickness);
            if (totalRowsH > adjBodyH + 0.5f)
                needV = true;
        }

        float finalW = Math.Max(16f, Bounds.Width - (needV ? ScrollbarThickness : 0f));
        float finalH = Math.Max(16f, rawBodyH - (needH ? ScrollbarThickness : 0f));

        MaxScrollX = Math.Max(0f, rawTotalColW - finalW);
        MaxScrollY = Math.Max(0f, totalRowsH - finalH);
        _scrollX = Math.Clamp(_scrollX, 0f, MaxScrollX);
        _scrollY = Math.Clamp(_scrollY, 0f, MaxScrollY);
    }

    public override void Dispose()
    {
        OnRowSelected = null;
        OnCellClicked = null;
        OnHeaderClicked = null;
        _columns.Clear();
        _rows.Clear();
        base.Dispose();
    }
}
