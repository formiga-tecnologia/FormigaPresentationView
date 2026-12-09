using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>Modo de fixação/posicionamento da barra lateral (<see cref="FormigaSideBar"/>).</summary>
public enum SideBarDockMode
{
    /// <summary>Fixada na borda esquerda do contêiner.</summary>
    Left,
    /// <summary>Fixada na borda direita do contêiner.</summary>
    Right,
    /// <summary>Flutuante e livremente reposicionável por clique-e-arraste no cabeçalho.</summary>
    Floating
}

/// <summary>Botões de controle rápido exibidos no cabeçalho da barra lateral.</summary>
public enum SideBarHeaderAction
{
    None,
    DockLeft,
    DockFloating,
    DockRight,
    ToggleCollapse
}

/// <summary>Item de navegação clicável exibido na <see cref="FormigaSideBar"/>.</summary>
public sealed class SideBarItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Text { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public string? Badge { get; set; }
    public object? Tag { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool IsSeparator { get; set; }
    public Action? OnClick { get; set; }

    public SideBarItem()
    {
    }

    public SideBarItem(string text, string? icon = null, Action? onClick = null, string? badge = null, object? tag = null)
    {
        Text = text ?? string.Empty;
        Icon = icon;
        OnClick = onClick;
        Badge = badge;
        Tag = tag;
    }

    public static SideBarItem Separator() => new() { IsSeparator = true };
}

/// <summary>Opções de criação de uma barra lateral via API <c>CreateSideBar</c>.</summary>
public sealed class SideBarOptions
{
    public string Title { get; set; } = "Navegação";
    public SideBarDockMode DockMode { get; set; } = SideBarDockMode.Left;
    public float Width { get; set; } = 230f;
    public float CollapsedWidth { get; set; } = 54f;
    public float FloatingHeight { get; set; } = 360f;
    public float FloatingX { get; set; } = 24f;
    public float FloatingY { get; set; } = 84f;
    public float TopOffset { get; set; }
    public float BottomOffset { get; set; }
    public bool IsCollapsed { get; set; }
    public bool ShowHeader { get; set; } = true;
    public bool ShowDockControls { get; set; } = true;
    public bool ShowCollapseButton { get; set; } = true;
    public bool CanDragWhenFloating { get; set; } = true;
    public float ItemHeight { get; set; } = 36f;
    public List<SideBarItem> Items { get; set; } = new();
    public int SelectedIndex { get; set; } = -1;
    public float? CornerRadius { get; set; }
    public float Opacity { get; set; } = 1f;
    public FormigaColor? BackgroundColor { get; set; }
    public FormigaColor? HeaderBackgroundColor { get; set; }
    public FormigaColor? BorderColor { get; set; }
    public FormigaColor? AccentColor { get; set; }
    public FormigaColor? TextColor { get; set; }
    public Thickness Margin { get; set; } = Thickness.Zero;
    public Action<SideBarItem, int>? OnItemSelected { get; set; }
    public Action<SideBarDockMode>? OnDockModeChanged { get; set; }
    public Action<bool>? OnCollapsedChanged { get; set; }
}

/// <summary>
/// Barra lateral versátil que pode ser fixada na <b>Esquerda</b>, na <b>Direita</b> ou em modo
/// <b>Flutuante</b> (arrastável pelo cabeçalho), suportando itens de navegação, recolhimento
/// e hospedagem de componentes filhos.
/// </summary>
public sealed class FormigaSideBar : FormigaView
{
    private readonly List<SideBarItem> _items = new();
    private readonly List<FormigaView> _children = new();
    private string _title = "Navegação";
    private SideBarDockMode _dockMode = SideBarDockMode.Left;
    private float _expandedWidth = 230f;
    private float _collapsedWidth = 54f;
    private float _floatingHeight = 360f;
    private float _floatingX = 24f;
    private float _floatingY = 84f;
    private float _topOffset;
    private float _bottomOffset;
    private bool _isCollapsed;
    private bool _showHeader = true;
    private bool _showDockControls = true;
    private bool _showCollapseButton = true;
    private float _itemHeight = 36f;
    private int _selectedIndex = -1;
    private float _scrollY;
    private float? _cornerRadius;
    private FormigaColor? _backgroundColor;
    private FormigaColor? _headerBackgroundColor;
    private FormigaColor? _borderColor;
    private FormigaColor? _accentColor;
    private FormigaColor? _textColor;

    public const float HeaderHeight = 40f;
    public const float ItemPadding = 8f;

    public override bool CanFocus => true;

    public string Title
    {
        get => _title;
        set { _title = value ?? string.Empty; Invalidate(); }
    }

    /// <summary>Modo de fixação atual: Esquerda, Direita ou Flutuante.</summary>
    public SideBarDockMode DockMode
    {
        get => _dockMode;
        set
        {
            if (_dockMode == value) return;
            _dockMode = value;
            RequestLayoutRefresh();
            OnDockModeChanged?.Invoke(_dockMode);
        }
    }

    public float ExpandedWidth
    {
        get => _expandedWidth;
        set { _expandedWidth = Math.Clamp(value, 110f, 600f); RequestLayoutRefresh(); }
    }

    public float CollapsedWidth
    {
        get => _collapsedWidth;
        set { _collapsedWidth = Math.Clamp(value, 40f, 120f); RequestLayoutRefresh(); }
    }

    public float FloatingHeight
    {
        get => _floatingHeight;
        set { _floatingHeight = Math.Clamp(value, 120f, 1400f); RequestLayoutRefresh(); }
    }

    public float FloatingX
    {
        get => _floatingX;
        set { _floatingX = value; if (_dockMode == SideBarDockMode.Floating) RequestLayoutRefresh(); }
    }

    public float FloatingY
    {
        get => _floatingY;
        set { _floatingY = value; if (_dockMode == SideBarDockMode.Floating) RequestLayoutRefresh(); }
    }

    public float TopOffset
    {
        get => _topOffset;
        set { _topOffset = Math.Max(0f, value); RequestLayoutRefresh(); }
    }

    public float BottomOffset
    {
        get => _bottomOffset;
        set { _bottomOffset = Math.Max(0f, value); RequestLayoutRefresh(); }
    }

    public bool IsCollapsed
    {
        get => _isCollapsed;
        set
        {
            if (_isCollapsed == value) return;
            _isCollapsed = value;
            RequestLayoutRefresh();
            OnCollapsedChanged?.Invoke(_isCollapsed);
        }
    }

    public bool ShowHeader
    {
        get => _showHeader;
        set { _showHeader = value; RequestLayoutRefresh(); }
    }

    public bool ShowDockControls
    {
        get => _showDockControls;
        set { _showDockControls = value; Invalidate(); }
    }

    public bool ShowCollapseButton
    {
        get => _showCollapseButton;
        set { _showCollapseButton = value; Invalidate(); }
    }

    public bool CanDragWhenFloating { get; set; } = true;

    public float ItemHeight
    {
        get => _itemHeight;
        set { _itemHeight = Math.Clamp(value, 26f, 80f); RequestLayoutRefresh(); }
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

    public FormigaColor? HeaderBackgroundColor
    {
        get => _headerBackgroundColor;
        set { _headerBackgroundColor = value; Invalidate(); }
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

    public float EffectiveWidth => _isCollapsed ? _collapsedWidth : _expandedWidth;

    public IReadOnlyList<SideBarItem> Items => _items;
    public IReadOnlyList<FormigaView> Children => _children;

    public int SelectedIndex
    {
        get => _selectedIndex;
        set => SelectItem(value);
    }

    public SideBarItem? SelectedItem =>
        _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex] : null;

    public int HoveredItemIndex { get; internal set; } = -1;
    public SideBarHeaderAction HoveredHeaderAction { get; internal set; } = SideBarHeaderAction.None;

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

    public event Action<SideBarItem, int>? OnItemSelected;
    public event Action<SideBarDockMode>? OnDockModeChanged;
    public event Action<bool>? OnCollapsedChanged;

    public FormigaSideBar(SideBarOptions? options = null)
    {
        if (options is null)
            return;

        _title = options.Title ?? "Navegação";
        _dockMode = options.DockMode;
        _expandedWidth = Math.Clamp(options.Width, 110f, 600f);
        _collapsedWidth = Math.Clamp(options.CollapsedWidth, 40f, 120f);
        _floatingHeight = Math.Clamp(options.FloatingHeight, 120f, 1400f);
        _floatingX = options.FloatingX;
        _floatingY = options.FloatingY;
        _topOffset = Math.Max(0f, options.TopOffset);
        _bottomOffset = Math.Max(0f, options.BottomOffset);
        _isCollapsed = options.IsCollapsed;
        _showHeader = options.ShowHeader;
        _showDockControls = options.ShowDockControls;
        _showCollapseButton = options.ShowCollapseButton;
        CanDragWhenFloating = options.CanDragWhenFloating;
        _itemHeight = Math.Clamp(options.ItemHeight, 26f, 80f);
        _cornerRadius = options.CornerRadius;
        _backgroundColor = options.BackgroundColor;
        _headerBackgroundColor = options.HeaderBackgroundColor;
        _borderColor = options.BorderColor;
        _accentColor = options.AccentColor;
        _textColor = options.TextColor;
        Opacity = options.Opacity;

        Layout.Width = _expandedWidth;
        Layout.Height = _floatingHeight;
        Layout.Margin = options.Margin;

        if (options.Items is not null)
            _items.AddRange(options.Items);

        if (options.SelectedIndex >= 0 && options.SelectedIndex < _items.Count && !_items[options.SelectedIndex].IsSeparator)
            _selectedIndex = options.SelectedIndex;

        if (options.OnItemSelected is not null)
            OnItemSelected += options.OnItemSelected;
        if (options.OnDockModeChanged is not null)
            OnDockModeChanged += options.OnDockModeChanged;
        if (options.OnCollapsedChanged is not null)
            OnCollapsedChanged += options.OnCollapsedChanged;
    }

    /// <summary>Calcula os limites finais da barra lateral dentro do contêiner informado.</summary>
    public RectF ComputeDockedBounds(RectF containerRect)
    {
        float availX = containerRect.X + Layout.Margin.Left;
        float availY = containerRect.Y + Layout.Margin.Top + _topOffset;
        float availW = Math.Max(40f, containerRect.Width - Layout.Margin.Horizontal);
        float availH = Math.Max(60f, containerRect.Height - Layout.Margin.Vertical - _topOffset - _bottomOffset);

        float width = Math.Min(EffectiveWidth, availW);

        return _dockMode switch
        {
            SideBarDockMode.Right => new RectF(
                containerRect.Right - Layout.Margin.Right - width,
                availY,
                width,
                availH),

            SideBarDockMode.Floating => ComputeClampedFloatingBounds(containerRect, width),

            _ => new RectF(availX, availY, width, availH)
        };
    }

    private RectF ComputeClampedFloatingBounds(RectF containerRect, float width)
    {
        float maxH = Math.Max(80f, containerRect.Height - 16f);
        float height = Math.Min(_floatingHeight, maxH);
        float maxX = Math.Max(containerRect.X, containerRect.Right - width);
        float maxY = Math.Max(containerRect.Y, containerRect.Bottom - height);
        float x = Math.Clamp(containerRect.X + _floatingX, containerRect.X, maxX);
        float y = Math.Clamp(containerRect.Y + _floatingY, containerRect.Y, maxY);
        return new RectF(x, y, width, height);
    }

    /// <summary>Move a barra lateral quando estiver em modo Flutuante, mantendo-a dentro do contêiner.</summary>
    public void MoveFloating(float targetFloatingX, float targetFloatingY, RectF containerRect)
    {
        if (_dockMode != SideBarDockMode.Floating)
            return;

        float width = Math.Min(EffectiveWidth, Math.Max(40f, containerRect.Width));
        float height = Math.Min(_floatingHeight, Math.Max(80f, containerRect.Height));
        float maxX = Math.Max(0f, containerRect.Width - width);
        float maxY = Math.Max(0f, containerRect.Height - height);

        _floatingX = Math.Clamp(targetFloatingX, 0f, maxX);
        _floatingY = Math.Clamp(targetFloatingY, 0f, maxY);
        RequestLayoutRefresh();
    }

    public RectF GetHeaderRect() =>
        _showHeader
            ? new RectF(Bounds.X, Bounds.Y, Bounds.Width, Math.Min(HeaderHeight, Bounds.Height))
            : new RectF(Bounds.X, Bounds.Y, Bounds.Width, 0f);

    public (RectF LeftBtn, RectF FloatBtn, RectF RightBtn, RectF CollapseBtn) GetHeaderActionRects()
    {
        if (!_showHeader)
            return default;

        RectF header = GetHeaderRect();
        const float btnSize = 22f;
        const float gap = 3f;
        float y = header.Y + (header.Height - btnSize) * 0.5f;
        float rightCursor = header.Right - 6f;

        RectF collapseBtn = default;
        if (_showCollapseButton)
        {
            if (_isCollapsed)
            {
                collapseBtn = new RectF(header.CenterX - btnSize * 0.5f, y, btnSize, btnSize);
                return (default, default, default, collapseBtn);
            }

            rightCursor -= btnSize;
            collapseBtn = new RectF(rightCursor, y, btnSize, btnSize);
            rightCursor -= gap;
        }

        if (_isCollapsed || !_showDockControls)
            return (default, default, default, collapseBtn);

        rightCursor -= btnSize;
        var rightBtn = new RectF(rightCursor, y, btnSize, btnSize);
        rightCursor -= (btnSize + gap);
        var floatBtn = new RectF(rightCursor, y, btnSize, btnSize);
        rightCursor -= (btnSize + gap);
        var leftBtn = new RectF(rightCursor, y, btnSize, btnSize);

        return (leftBtn, floatBtn, rightBtn, collapseBtn);
    }

    public SideBarHeaderAction HitTestHeaderAction(float localX, float localY)
    {
        if (!_showHeader)
            return SideBarHeaderAction.None;

        var (leftBtn, floatBtn, rightBtn, collapseBtn) = GetHeaderActionRects();
        if (collapseBtn.Width > 0 && collapseBtn.Contains(localX, localY))
            return SideBarHeaderAction.ToggleCollapse;
        if (leftBtn.Width > 0 && leftBtn.Contains(localX, localY))
            return SideBarHeaderAction.DockLeft;
        if (floatBtn.Width > 0 && floatBtn.Contains(localX, localY))
            return SideBarHeaderAction.DockFloating;
        if (rightBtn.Width > 0 && rightBtn.Contains(localX, localY))
            return SideBarHeaderAction.DockRight;

        return SideBarHeaderAction.None;
    }

    public bool IsPointInFloatingDragHeader(float localX, float localY)
    {
        if (_dockMode != SideBarDockMode.Floating || !CanDragWhenFloating || !_showHeader)
            return false;

        return GetHeaderRect().Contains(localX, localY)
            && HitTestHeaderAction(localX, localY) == SideBarHeaderAction.None;
    }

    public RectF GetItemsViewportRect()
    {
        float top = Bounds.Y + (_showHeader ? HeaderHeight : 0f);
        return new RectF(Bounds.X, top, Bounds.Width, Math.Max(0f, Bounds.Bottom - top));
    }

    public float GetItemsContentHeight()
    {
        float y = ItemPadding;
        foreach (SideBarItem item in _items)
            y += item.IsSeparator ? 12f : (_itemHeight + 4f);
        return y;
    }

    public RectF GetItemRect(int index)
    {
        if (index < 0 || index >= _items.Count)
            return new RectF(0, 0, 0, 0);

        RectF vp = GetItemsViewportRect();
        float y = vp.Y + ItemPadding - _scrollY;
        for (int i = 0; i < index; i++)
            y += _items[i].IsSeparator ? 12f : (_itemHeight + 4f);

        float h = _items[index].IsSeparator ? 12f : _itemHeight;
        return new RectF(vp.X + ItemPadding, y, Math.Max(16f, vp.Width - ItemPadding * 2f), h);
    }

    public int HitTestItem(float localX, float localY)
    {
        RectF vp = GetItemsViewportRect();
        if (!vp.Contains(localX, localY))
            return -1;

        for (int i = 0; i < _items.Count; i++)
        {
            if (_items[i].IsSeparator)
                continue;
            if (GetItemRect(i).Contains(localX, localY))
                return i;
        }

        return -1;
    }

    /// <summary>Retângulo disponível para hospedar componentes filhos adicionados à barra lateral.</summary>
    public RectF GetChildrenContainerRect()
    {
        RectF vp = GetItemsViewportRect();
        float itemsH = _items.Count > 0 ? GetItemsContentHeight() + 6f : ItemPadding;
        float top = vp.Y + itemsH;
        return new RectF(vp.X + ItemPadding, top, Math.Max(16f, vp.Width - ItemPadding * 2f), Math.Max(0f, vp.Bottom - top - ItemPadding));
    }

    public SideBarItem AddItem(SideBarItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _items.Add(item);
        RequestLayoutRefresh();
        return item;
    }

    public SideBarItem AddItem(string text, string? icon = null, Action? onClick = null, string? badge = null, object? tag = null) =>
        AddItem(new SideBarItem(text, icon, onClick, badge, tag));

    public void SelectItem(int index)
    {
        if (index < 0 || index >= _items.Count)
        {
            _selectedIndex = -1;
            Invalidate();
            return;
        }

        SideBarItem item = _items[index];
        if (item.IsSeparator || !item.IsEnabled)
            return;

        _selectedIndex = index;
        Invalidate();
        item.OnClick?.Invoke();
        OnItemSelected?.Invoke(item, index);
    }

    public void AddChild(FormigaView child)
    {
        ArgumentNullException.ThrowIfNull(child);
        if (IsDisposed || child.IsDisposed || ReferenceEquals(child, this))
            return;

        if (!_children.Contains(child))
        {
            if (child.OwnerPage is not null && child.ParentPanel is null)
                child.OwnerPage.RemoveView(child);
            child.ParentPanel?.RemoveChild(child);
            child.OwnerPage = OwnerPage;
            _children.Add(child);
            RequestLayoutRefresh();
        }
    }

    public bool RemoveChild(FormigaView child)
    {
        if (_children.Remove(child))
        {
            RequestLayoutRefresh();
            return true;
        }
        return false;
    }

    public void ExecuteHeaderAction(SideBarHeaderAction action)
    {
        switch (action)
        {
            case SideBarHeaderAction.DockLeft:
                DockMode = SideBarDockMode.Left;
                break;
            case SideBarHeaderAction.DockFloating:
                DockMode = SideBarDockMode.Floating;
                break;
            case SideBarHeaderAction.DockRight:
                DockMode = SideBarDockMode.Right;
                break;
            case SideBarHeaderAction.ToggleCollapse:
                IsCollapsed = !IsCollapsed;
                break;
        }
    }

    public void ScrollBy(float deltaY)
    {
        UpdateScrollBounds();
        if (MaxScrollY <= 0f) return;
        ScrollY = _scrollY + deltaY;
    }

    internal void UpdateScrollBounds()
    {
        RectF vp = GetItemsViewportRect();
        float totalH = GetItemsContentHeight() + ItemPadding;
        MaxScrollY = Math.Max(0f, totalH - vp.Height);
        _scrollY = Math.Clamp(_scrollY, 0f, MaxScrollY);
    }

    internal void SyncOwnerPage(FormigaPage? page)
    {
        OwnerPage = page;
        foreach (FormigaView child in _children)
        {
            if (child is FormigaPanel panel)
                panel.SyncOwnerPage(page);
            else if (child is FormigaSideBar subSideBar)
                subSideBar.SyncOwnerPage(page);
            else if (child is FormigaTabGroup subTabs)
                subTabs.SyncOwnerPage(page);
            else
                child.OwnerPage = page;
        }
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

        foreach (FormigaView child in _children.ToArray())
            child.Dispose();
        _children.Clear();
        _items.Clear();
        OnItemSelected = null;
        OnDockModeChanged = null;
        OnCollapsedChanged = null;
        base.Dispose();
    }
}
