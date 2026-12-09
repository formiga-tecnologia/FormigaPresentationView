using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>Orientação da faixa de guias em um <see cref="FormigaTabGroup"/>.</summary>
public enum TabOrientation
{
    /// <summary>Guias alinhadas horizontalmente no topo do agrupamento.</summary>
    Horizontal,
    /// <summary>Guias empilhadas verticalmente na lateral esquerda do agrupamento.</summary>
    Vertical
}

/// <summary>Representa uma guia individual dentro de um <see cref="FormigaTabGroup"/>.</summary>
public sealed class TabPageItem
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Title { get; set; } = "Guia";
    public string? Icon { get; set; }
    public string? Badge { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool CanClose { get; set; }
    public object? Tag { get; set; }

    /// <summary>Painel interno que hospeda os componentes desta guia.</summary>
    public FormigaPanel ContentPanel { get; }

    public IReadOnlyList<FormigaView> Children => ContentPanel.Children;

    public TabPageItem() : this("Guia")
    {
    }

    public TabPageItem(
        string title,
        string? icon = null,
        string? badge = null,
        bool canClose = false,
        object? tag = null,
        OverflowMode overflowY = OverflowMode.Auto,
        OverflowMode overflowX = OverflowMode.Auto)
    {
        Title = title ?? "Guia";
        Icon = icon;
        Badge = badge;
        CanClose = canClose;
        Tag = tag;
        ContentPanel = new FormigaPanel(new PanelOptions
        {
            CornerRadius = 0f,
            Padding = new Thickness(12f),
            OverflowX = overflowX,
            OverflowY = overflowY,
            BackgroundColor = FormigaColor.Transparent,
            BorderColor = FormigaColor.Transparent
        })
        {
            Name = $"TabContent_{Title}"
        };
    }

    /// <summary>Adiciona um componente filho ao painel interno desta guia.</summary>
    public void AddChild(FormigaView child) => ContentPanel.AddChild(child);

    /// <summary>Remove um componente filho desta guia.</summary>
    public bool RemoveChild(FormigaView child) => ContentPanel.RemoveChild(child);
}

/// <summary>Opções de criação de um agrupamento de guias via API <c>CreateTabGroup</c>.</summary>
public sealed class TabGroupOptions
{
    public TabOrientation Orientation { get; set; } = TabOrientation.Horizontal;
    public List<TabPageItem> Tabs { get; set; } = new();
    public int SelectedIndex { get; set; }
    public float TabHeaderHeight { get; set; } = 38f;
    public float VerticalTabWidth { get; set; } = 156f;
    public float VerticalTabItemHeight { get; set; } = 38f;
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; } = 520f;
    public float Height { get; set; } = 320f;
    public float? CornerRadius { get; set; }
    public float? FontSize { get; set; }
    public float Opacity { get; set; } = 1f;
    public FormigaColor? BackgroundColor { get; set; }
    public FormigaColor? TabStripBackgroundColor { get; set; }
    public FormigaColor? ActiveTabColor { get; set; }
    public FormigaColor? InactiveTabColor { get; set; }
    public FormigaColor? BorderColor { get; set; }
    public FormigaColor? AccentColor { get; set; }
    public FormigaColor? TextColor { get; set; }
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Left;
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;
    public Thickness Margin { get; set; } = Thickness.Zero;
    public Action<TabPageItem, int>? OnTabChanged { get; set; }
    public Action<TabPageItem, int>? OnTabClosed { get; set; }
}

/// <summary>
/// Agrupamento de guias (abas) com suporte dinâmico à orientação <b>Horizontal</b> ou <b>Vertical</b>.
/// Cada guia possui um <see cref="FormigaPanel"/> gerenciado onde qualquer componente pode ser inserido.
/// </summary>
public sealed class FormigaTabGroup : FormigaView
{
    private readonly List<TabPageItem> _tabs = new();
    private TabOrientation _orientation = TabOrientation.Horizontal;
    private int _selectedIndex = -1;
    private float _tabHeaderHeight = 38f;
    private float _verticalTabWidth = 156f;
    private float _verticalTabItemHeight = 38f;
    private float? _cornerRadius;
    private float? _fontSize;
    private FormigaColor? _backgroundColor;
    private FormigaColor? _tabStripBackgroundColor;
    private FormigaColor? _activeTabColor;
    private FormigaColor? _inactiveTabColor;
    private FormigaColor? _borderColor;
    private FormigaColor? _accentColor;
    private FormigaColor? _textColor;

    public override bool CanFocus => true;

    /// <summary>Orientação atual das guias (<see cref="TabOrientation.Horizontal"/> ou <see cref="TabOrientation.Vertical"/>).</summary>
    public TabOrientation Orientation
    {
        get => _orientation;
        set
        {
            if (_orientation == value) return;
            _orientation = value;
            RequestLayoutRefresh();
        }
    }

    public float TabHeaderHeight
    {
        get => _tabHeaderHeight;
        set { _tabHeaderHeight = Math.Clamp(value, 28f, 72f); RequestLayoutRefresh(); }
    }

    public float VerticalTabWidth
    {
        get => _verticalTabWidth;
        set { _verticalTabWidth = Math.Clamp(value, 84f, 340f); RequestLayoutRefresh(); }
    }

    public float VerticalTabItemHeight
    {
        get => _verticalTabItemHeight;
        set { _verticalTabItemHeight = Math.Clamp(value, 28f, 72f); RequestLayoutRefresh(); }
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

    public FormigaColor? TabStripBackgroundColor
    {
        get => _tabStripBackgroundColor;
        set { _tabStripBackgroundColor = value; Invalidate(); }
    }

    public FormigaColor? ActiveTabColor
    {
        get => _activeTabColor;
        set { _activeTabColor = value; Invalidate(); }
    }

    public FormigaColor? InactiveTabColor
    {
        get => _inactiveTabColor;
        set { _inactiveTabColor = value; Invalidate(); }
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

    public IReadOnlyList<TabPageItem> Tabs => _tabs;

    public int SelectedIndex
    {
        get => _selectedIndex;
        set => SelectTab(value);
    }

    public TabPageItem? SelectedTab =>
        _selectedIndex >= 0 && _selectedIndex < _tabs.Count ? _tabs[_selectedIndex] : null;

    public int HoveredTabIndex { get; internal set; } = -1;
    public int HoveredCloseTabIndex { get; internal set; } = -1;

    public event Action<TabPageItem, int>? OnTabChanged;
    public event Action<TabPageItem, int>? OnTabClosed;

    public FormigaTabGroup(TabGroupOptions? options = null)
    {
        if (options is null)
            return;

        _orientation = options.Orientation;
        _tabHeaderHeight = Math.Clamp(options.TabHeaderHeight, 28f, 72f);
        _verticalTabWidth = Math.Clamp(options.VerticalTabWidth, 84f, 340f);
        _verticalTabItemHeight = Math.Clamp(options.VerticalTabItemHeight, 28f, 72f);
        _cornerRadius = options.CornerRadius;
        _fontSize = options.FontSize;
        _backgroundColor = options.BackgroundColor;
        _tabStripBackgroundColor = options.TabStripBackgroundColor;
        _activeTabColor = options.ActiveTabColor;
        _inactiveTabColor = options.InactiveTabColor;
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

        if (options.Tabs is not null)
            _tabs.AddRange(options.Tabs);

        if (options.OnTabChanged is not null)
            OnTabChanged += options.OnTabChanged;
        if (options.OnTabClosed is not null)
            OnTabClosed += options.OnTabClosed;

        if (_tabs.Count > 0)
        {
            int initial = Math.Clamp(options.SelectedIndex, 0, _tabs.Count - 1);
            _selectedIndex = initial;
            SyncTabVisibility();
        }
    }

    public RectF GetTabStripRect()
    {
        if (_orientation == TabOrientation.Vertical)
        {
            float w = Math.Min(_verticalTabWidth, Math.Max(60f, Bounds.Width * 0.45f));
            return new RectF(Bounds.X, Bounds.Y, w, Bounds.Height);
        }

        float h = Math.Min(_tabHeaderHeight, Math.Max(28f, Bounds.Height * 0.4f));
        return new RectF(Bounds.X, Bounds.Y, Bounds.Width, h);
    }

    public RectF GetContentRect()
    {
        RectF strip = GetTabStripRect();
        if (_orientation == TabOrientation.Vertical)
            return new RectF(strip.Right, Bounds.Y, Math.Max(0f, Bounds.Right - strip.Right), Bounds.Height);

        return new RectF(Bounds.X, strip.Bottom, Bounds.Width, Math.Max(0f, Bounds.Bottom - strip.Bottom));
    }

    public RectF GetTabHeaderRect(int index)
    {
        if (index < 0 || index >= _tabs.Count)
            return new RectF(0, 0, 0, 0);

        RectF strip = GetTabStripRect();
        if (_orientation == TabOrientation.Vertical)
        {
            float pad = 4f;
            float y = strip.Y + pad + index * (_verticalTabItemHeight + 3f);
            return new RectF(strip.X + pad, y, Math.Max(20f, strip.Width - pad * 2f), _verticalTabItemHeight);
        }
        else
        {
            float pad = 4f;
            float availW = Math.Max(40f, strip.Width - pad * 2f);
            float tabW = Math.Clamp(availW / Math.Max(1, _tabs.Count), 72f, 190f);
            float x = strip.X + pad + index * (tabW + 3f);
            return new RectF(x, strip.Y + pad, tabW, Math.Max(22f, strip.Height - pad));
        }
    }

    public RectF GetTabCloseButtonRect(int index)
    {
        if (index < 0 || index >= _tabs.Count || !_tabs[index].CanClose)
            return new RectF(0, 0, 0, 0);

        RectF tabRect = GetTabHeaderRect(index);
        const float size = 16f;
        return new RectF(tabRect.Right - size - 6f, tabRect.CenterY - size * 0.5f, size, size);
    }

    public int HitTestTabHeader(float localX, float localY)
    {
        if (!GetTabStripRect().Contains(localX, localY))
            return -1;

        for (int i = 0; i < _tabs.Count; i++)
        {
            if (GetTabHeaderRect(i).Contains(localX, localY))
                return i;
        }

        return -1;
    }

    public int HitTestTabCloseButton(float localX, float localY)
    {
        for (int i = 0; i < _tabs.Count; i++)
        {
            if (_tabs[i].CanClose && GetTabCloseButtonRect(i).Contains(localX, localY))
                return i;
        }
        return -1;
    }

    public TabPageItem AddTab(TabPageItem tab)
    {
        ArgumentNullException.ThrowIfNull(tab);
        tab.ContentPanel.SyncOwnerPage(OwnerPage);
        _tabs.Add(tab);

        if (_selectedIndex < 0)
            _selectedIndex = 0;

        SyncTabVisibility();
        RequestLayoutRefresh();
        return tab;
    }

    public TabPageItem AddTab(string title, string? icon = null, string? badge = null, bool canClose = false, object? tag = null) =>
        AddTab(new TabPageItem(title, icon, badge, canClose, tag));

    public T AddChildToTab<T>(int tabIndex, T child) where T : FormigaView
    {
        ArgumentNullException.ThrowIfNull(child);
        if (tabIndex < 0 || tabIndex >= _tabs.Count)
            throw new ArgumentOutOfRangeException(nameof(tabIndex));

        TabPageItem tab = _tabs[tabIndex];
        tab.ContentPanel.SyncOwnerPage(OwnerPage);
        tab.AddChild(child);
        RequestLayoutRefresh();
        return child;
    }

    public T AddChildToTab<T>(TabPageItem tab, T child) where T : FormigaView
    {
        ArgumentNullException.ThrowIfNull(tab);
        int idx = _tabs.IndexOf(tab);
        if (idx < 0)
            throw new ArgumentException("A guia informada não pertence a este FormigaTabGroup.", nameof(tab));
        return AddChildToTab(idx, child);
    }

    public void SelectTab(int index)
    {
        if (index < 0 || index >= _tabs.Count)
            return;

        TabPageItem tab = _tabs[index];
        if (!tab.IsEnabled)
            return;

        if (_selectedIndex == index)
            return;

        _selectedIndex = index;
        SyncTabVisibility();
        RequestLayoutRefresh();
        OnTabChanged?.Invoke(tab, index);
    }

    public void SelectNextTab()
    {
        if (_tabs.Count <= 1) return;
        for (int step = 1; step <= _tabs.Count; step++)
        {
            int idx = (_selectedIndex + step) % _tabs.Count;
            if (_tabs[idx].IsEnabled)
            {
                SelectTab(idx);
                return;
            }
        }
    }

    public void SelectPreviousTab()
    {
        if (_tabs.Count <= 1) return;
        for (int step = 1; step <= _tabs.Count; step++)
        {
            int idx = (_selectedIndex - step + _tabs.Count) % _tabs.Count;
            if (_tabs[idx].IsEnabled)
            {
                SelectTab(idx);
                return;
            }
        }
    }

    public bool CloseTab(int index)
    {
        if (index < 0 || index >= _tabs.Count)
            return false;

        TabPageItem tab = _tabs[index];
        _tabs.RemoveAt(index);

        if (_tabs.Count == 0)
        {
            _selectedIndex = -1;
        }
        else if (_selectedIndex >= _tabs.Count)
        {
            _selectedIndex = _tabs.Count - 1;
        }

        SyncTabVisibility();
        RequestLayoutRefresh();
        OnTabClosed?.Invoke(tab, index);
        tab.ContentPanel.Dispose();

        if (_selectedIndex >= 0 && _selectedIndex < _tabs.Count)
            OnTabChanged?.Invoke(_tabs[_selectedIndex], _selectedIndex);

        return true;
    }

    internal void SyncTabVisibility()
    {
        for (int i = 0; i < _tabs.Count; i++)
        {
            _tabs[i].ContentPanel.IsVisible = i == _selectedIndex;
        }
    }

    internal void SyncOwnerPage(FormigaPage? page)
    {
        OwnerPage = page;
        foreach (TabPageItem tab in _tabs)
            tab.ContentPanel.SyncOwnerPage(page);
    }

    private void RequestLayoutRefresh()
    {
        if (OwnerPage is not null)
            OwnerPage.NeedsLayout = true;
        Invalidate();
    }

    public override void Dispose()
    {
        if (IsDisposed)
            return;

        foreach (TabPageItem tab in _tabs.ToArray())
            tab.ContentPanel.Dispose();
        _tabs.Clear();
        OnTabChanged = null;
        OnTabClosed = null;
        base.Dispose();
    }
}
