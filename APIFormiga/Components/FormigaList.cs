using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>Modo de seleção suportado pelo componente <see cref="FormigaList"/>.</summary>
public enum ListSelectionMode
{
    /// <summary>Permite selecionar apenas um item por vez.</summary>
    Single,
    /// <summary>Permite marcar ou desmarcar múltiplos itens simultaneamente.</summary>
    Multiple,
    /// <summary>Apenas exibição (sem seleção ativa).</summary>
    None
}

/// <summary>Item individual exibido em uma <see cref="FormigaList"/>.</summary>
public sealed class ListItem
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Text { get; set; } = string.Empty;
    public string? Subtitle { get; set; }
    public string? Icon { get; set; }
    public string? Badge { get; set; }
    public object? Tag { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool IsSelected { get; set; }
    public FormigaColor? BackgroundColor { get; set; }
    public FormigaColor? TextColor { get; set; }

    public ListItem()
    {
    }

    public ListItem(
        string text,
        string? subtitle = null,
        string? icon = null,
        string? badge = null,
        object? tag = null,
        FormigaColor? backgroundColor = null,
        FormigaColor? textColor = null)
    {
        Text = text ?? string.Empty;
        Subtitle = subtitle;
        Icon = icon;
        Badge = badge;
        Tag = tag;
        BackgroundColor = backgroundColor;
        TextColor = textColor;
    }

    public static implicit operator ListItem(string text) => new(text);
}

/// <summary>Opções de criação de uma lista via API <c>CreateList</c>.</summary>
public sealed class ListOptions
{
    public string Title { get; set; } = string.Empty;
    public string EmptyText { get; set; } = "Nenhum item na lista.";
    public List<ListItem> Items { get; set; } = new();
    public List<string>? TextItems { get; set; }
    public ListSelectionMode SelectionMode { get; set; } = ListSelectionMode.Single;
    public int SelectedIndex { get; set; } = -1;
    public float ItemHeight { get; set; } = 38f;
    public bool ShowDividers { get; set; } = true;
    public bool AlternatingRowColors { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; } = 260f;
    public float Height { get; set; } = 240f;
    public float? CornerRadius { get; set; }
    public float? FontSize { get; set; }
    public float Opacity { get; set; } = 1f;
    public FormigaColor? BackgroundColor { get; set; }
    public FormigaColor? BorderColor { get; set; }
    public FormigaColor? SelectedColor { get; set; }
    public FormigaColor? HoverColor { get; set; }
    public FormigaColor? AlternateRowColor { get; set; }
    public FormigaColor? DividerColor { get; set; }
    public FormigaColor? TextColor { get; set; }
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Left;
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;
    public Thickness Margin { get; set; } = Thickness.Zero;
    public Action<ListItem, int>? OnItemSelected { get; set; }
    public Action<ListItem, int>? OnItemDoubleClick { get; set; }
    public Action<IReadOnlyList<ListItem>>? OnSelectionChanged { get; set; }
}

/// <summary>
/// Componente de lista vertical rolável com suporte a ícones, subtítulos, badges,
/// seleção simples ou múltipla, cores customizáveis, divisores e navegação por teclado.
/// </summary>
public sealed class FormigaList : FormigaView
{
    private readonly List<ListItem> _items = new();
    private string _title = string.Empty;
    private string _emptyText = "Nenhum item na lista.";
    private ListSelectionMode _selectionMode = ListSelectionMode.Single;
    private int _selectedIndex = -1;
    private float _itemHeight = 38f;
    private bool _showDividers = true;
    private bool _alternatingRowColors;
    private float _scrollY;
    private float? _cornerRadius;
    private float? _fontSize;
    private FormigaColor? _backgroundColor;
    private FormigaColor? _borderColor;
    private FormigaColor? _selectedColor;
    private FormigaColor? _hoverColor;
    private FormigaColor? _alternateRowColor;
    private FormigaColor? _dividerColor;
    private FormigaColor? _textColor;

    public const float ScrollbarWidth = 10f;

    public override bool CanFocus => true;

    public string Title
    {
        get => _title;
        set { _title = value ?? string.Empty; UpdateScrollBounds(); Invalidate(); }
    }

    public string EmptyText
    {
        get => _emptyText;
        set { _emptyText = value ?? string.Empty; Invalidate(); }
    }

    public ListSelectionMode SelectionMode
    {
        get => _selectionMode;
        set { _selectionMode = value; Invalidate(); }
    }

    public float ItemHeight
    {
        get => _itemHeight;
        set { _itemHeight = Math.Clamp(value, 24f, 120f); UpdateScrollBounds(); Invalidate(); }
    }

    public bool ShowDividers
    {
        get => _showDividers;
        set { _showDividers = value; Invalidate(); }
    }

    public bool AlternatingRowColors
    {
        get => _alternatingRowColors;
        set { _alternatingRowColors = value; Invalidate(); }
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

    public FormigaColor? SelectedColor
    {
        get => _selectedColor;
        set { _selectedColor = value; Invalidate(); }
    }

    public FormigaColor? HoverColor
    {
        get => _hoverColor;
        set { _hoverColor = value; Invalidate(); }
    }

    public FormigaColor? AlternateRowColor
    {
        get => _alternateRowColor;
        set { _alternateRowColor = value; Invalidate(); }
    }

    public FormigaColor? DividerColor
    {
        get => _dividerColor;
        set { _dividerColor = value; Invalidate(); }
    }

    public FormigaColor? TextColor
    {
        get => _textColor;
        set { _textColor = value; Invalidate(); }
    }

    public IReadOnlyList<ListItem> Items => _items;

    public int SelectedIndex
    {
        get => _selectedIndex;
        set => SelectIndex(value);
    }

    public ListItem? SelectedItem =>
        _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex] : null;

    public IReadOnlyList<ListItem> SelectedItems =>
        _items.Where(i => i.IsSelected).ToList();

    public int HoveredItemIndex { get; internal set; } = -1;
    public bool IsVerticalScrollbarHovered { get; internal set; }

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

    public float MaxScrollY { get; private set; }
    public bool HasVerticalScrollbar => MaxScrollY > 0.5f;

    public event Action<ListItem, int>? OnItemSelected;
    public event Action<ListItem, int>? OnItemDoubleClick;
    public event Action<IReadOnlyList<ListItem>>? OnSelectionChanged;

    public FormigaList(ListOptions? options = null)
    {
        if (options is null)
            return;

        _title = options.Title ?? string.Empty;
        _emptyText = options.EmptyText ?? "Nenhum item na lista.";
        _selectionMode = options.SelectionMode;
        _itemHeight = Math.Clamp(options.ItemHeight, 24f, 120f);
        _showDividers = options.ShowDividers;
        _alternatingRowColors = options.AlternatingRowColors;
        _cornerRadius = options.CornerRadius;
        _fontSize = options.FontSize;
        _backgroundColor = options.BackgroundColor;
        _borderColor = options.BorderColor;
        _selectedColor = options.SelectedColor;
        _hoverColor = options.HoverColor;
        _alternateRowColor = options.AlternateRowColor;
        _dividerColor = options.DividerColor;
        _textColor = options.TextColor;
        Opacity = options.Opacity;

        Layout.X = options.X;
        Layout.Y = options.Y;
        Layout.Width = options.Width;
        Layout.Height = options.Height;
        Layout.HorizontalAlignment = options.HorizontalAlignment;
        Layout.VerticalAlignment = options.VerticalAlignment;
        Layout.Margin = options.Margin;

        if (options.Items is not null)
            _items.AddRange(options.Items);

        if (options.TextItems is not null)
        {
            foreach (string text in options.TextItems)
                _items.Add(new ListItem(text));
        }

        if (options.OnItemSelected is not null)
            OnItemSelected += options.OnItemSelected;
        if (options.OnItemDoubleClick is not null)
            OnItemDoubleClick += options.OnItemDoubleClick;
        if (options.OnSelectionChanged is not null)
            OnSelectionChanged += options.OnSelectionChanged;

        if (options.SelectedIndex >= 0 && options.SelectedIndex < _items.Count && _selectionMode != ListSelectionMode.None)
        {
            _selectedIndex = options.SelectedIndex;
            _items[_selectedIndex].IsSelected = true;
        }
    }

    public float GetHeaderHeight() => string.IsNullOrWhiteSpace(_title) ? 0f : 34f;

    public RectF GetContentRect()
    {
        float headerH = GetHeaderHeight();
        float w = Math.Max(16f, Bounds.Width - (HasVerticalScrollbar ? ScrollbarWidth : 0f));
        float h = Math.Max(16f, Bounds.Height - headerH);
        return new RectF(Bounds.X, Bounds.Y + headerH, w, h);
    }

    public RectF GetItemRect(int index)
    {
        if (index < 0 || index >= _items.Count)
            return new RectF(0, 0, 0, 0);

        RectF content = GetContentRect();
        float y = content.Y + (index * _itemHeight) - _scrollY;
        return new RectF(content.X, y, content.Width, _itemHeight);
    }

    public RectF GetVerticalScrollbarTrackRect()
    {
        if (!HasVerticalScrollbar)
            return new RectF(0, 0, 0, 0);

        float headerH = GetHeaderHeight();
        return new RectF(Bounds.Right - ScrollbarWidth, Bounds.Y + headerH, ScrollbarWidth, Math.Max(16f, Bounds.Height - headerH));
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

    public int HitTestItem(float localX, float localY)
    {
        RectF content = GetContentRect();
        if (!content.Contains(localX, localY))
            return -1;

        float relY = localY - content.Y + _scrollY;
        int idx = (int)MathF.Floor(relY / _itemHeight);
        return idx >= 0 && idx < _items.Count ? idx : -1;
    }

    public ListItem AddItem(ListItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _items.Add(item);
        UpdateScrollBounds();
        Invalidate();
        return item;
    }

    public ListItem AddItem(string text, string? subtitle = null, string? icon = null, string? badge = null, object? tag = null) =>
        AddItem(new ListItem(text, subtitle, icon, badge, tag));

    public bool RemoveItem(ListItem item)
    {
        int idx = _items.IndexOf(item);
        return idx >= 0 && RemoveAt(idx);
    }

    public bool RemoveAt(int index)
    {
        if (index < 0 || index >= _items.Count)
            return false;

        _items.RemoveAt(index);
        if (_selectedIndex == index)
            _selectedIndex = -1;
        else if (_selectedIndex > index)
            _selectedIndex--;

        UpdateScrollBounds();
        Invalidate();
        return true;
    }

    public void ClearItems()
    {
        _items.Clear();
        _selectedIndex = -1;
        _scrollY = 0f;
        UpdateScrollBounds();
        Invalidate();
    }

    public void SelectIndex(int index, bool toggleInMultiMode = false)
    {
        if (_selectionMode == ListSelectionMode.None)
            return;

        if (index < 0 || index >= _items.Count)
        {
            foreach (ListItem item in _items)
                item.IsSelected = false;
            _selectedIndex = -1;
            Invalidate();
            OnSelectionChanged?.Invoke(SelectedItems);
            return;
        }

        ListItem target = _items[index];
        if (!target.IsEnabled)
            return;

        if (_selectionMode == ListSelectionMode.Multiple && toggleInMultiMode)
        {
            target.IsSelected = !target.IsSelected;
            _selectedIndex = target.IsSelected ? index : _items.FindIndex(i => i.IsSelected);
        }
        else
        {
            for (int i = 0; i < _items.Count; i++)
                _items[i].IsSelected = i == index;
            _selectedIndex = index;
        }

        EnsureIndexVisible(index);
        Invalidate();

        if (target.IsSelected)
            OnItemSelected?.Invoke(target, index);

        OnSelectionChanged?.Invoke(SelectedItems);
    }

    internal void RaiseItemDoubleClick(int index)
    {
        if (index >= 0 && index < _items.Count && _items[index].IsEnabled)
            OnItemDoubleClick?.Invoke(_items[index], index);
    }

    public void SelectNext()
    {
        if (_items.Count == 0 || _selectionMode == ListSelectionMode.None)
            return;

        int start = _selectedIndex < 0 ? 0 : _selectedIndex + 1;
        for (int i = start; i < _items.Count; i++)
        {
            if (_items[i].IsEnabled)
            {
                SelectIndex(i);
                return;
            }
        }
    }

    public void SelectPrevious()
    {
        if (_items.Count == 0 || _selectionMode == ListSelectionMode.None)
            return;

        int start = _selectedIndex < 0 ? _items.Count - 1 : _selectedIndex - 1;
        for (int i = start; i >= 0; i--)
        {
            if (_items[i].IsEnabled)
            {
                SelectIndex(i);
                return;
            }
        }
    }

    public void EnsureIndexVisible(int index)
    {
        if (index < 0 || index >= _items.Count)
            return;

        UpdateScrollBounds();
        RectF content = GetContentRect();
        float itemTop = index * _itemHeight;
        float itemBottom = itemTop + _itemHeight;

        if (itemTop < _scrollY)
            _scrollY = Math.Clamp(itemTop, 0f, MaxScrollY);
        else if (itemBottom > _scrollY + content.Height)
            _scrollY = Math.Clamp(itemBottom - content.Height, 0f, MaxScrollY);
    }

    public void ScrollBy(float deltaY)
    {
        UpdateScrollBounds();
        if (MaxScrollY <= 0f) return;
        ScrollY = _scrollY + deltaY;
    }

    internal void UpdateScrollBounds()
    {
        float headerH = GetHeaderHeight();
        float viewportH = Math.Max(16f, Bounds.Height - headerH);
        float totalH = _items.Count * _itemHeight;
        MaxScrollY = Math.Max(0f, totalH - viewportH);
        _scrollY = Math.Clamp(_scrollY, 0f, MaxScrollY);
    }

    public override void Dispose()
    {
        OnItemSelected = null;
        OnItemDoubleClick = null;
        OnSelectionChanged = null;
        _items.Clear();
        base.Dispose();
    }
}
