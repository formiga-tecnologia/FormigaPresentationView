using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>Nó hierárquico de um <see cref="FormigaTreeView"/> que pode conter nós filhos em múltiplos níveis.</summary>
public sealed class TreeNode
{
    private readonly List<TreeNode> _children = new();

    public Guid Id { get; } = Guid.NewGuid();
    public string Text { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public string? Badge { get; set; }
    public object? Tag { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool IsExpanded { get; set; }
    public FormigaColor? TextColor { get; set; }
    public TreeNode? Parent { get; internal set; }

    public IReadOnlyList<TreeNode> Children => _children;
    public bool HasChildren => _children.Count > 0;

    public TreeNode()
    {
    }

    public TreeNode(
        string text,
        string? icon = null,
        bool isExpanded = false,
        string? badge = null,
        object? tag = null,
        IEnumerable<TreeNode>? children = null)
    {
        Text = text ?? string.Empty;
        Icon = icon;
        IsExpanded = isExpanded;
        Badge = badge;
        Tag = tag;
        if (children is not null)
        {
            foreach (TreeNode child in children)
                AddChild(child);
        }
    }

    public TreeNode AddChild(TreeNode child)
    {
        ArgumentNullException.ThrowIfNull(child);
        if (ReferenceEquals(child, this))
            return child;

        child.Parent = this;
        _children.Add(child);
        return child;
    }

    public TreeNode AddChild(string text, string? icon = null, bool isExpanded = false, string? badge = null, object? tag = null) =>
        AddChild(new TreeNode(text, icon, isExpanded, badge, tag));

    public bool RemoveChild(TreeNode child)
    {
        if (_children.Remove(child))
        {
            child.Parent = null;
            return true;
        }
        return false;
    }

    public void ExpandAll()
    {
        if (HasChildren)
            IsExpanded = true;
        foreach (TreeNode child in _children)
            child.ExpandAll();
    }

    public void CollapseAll()
    {
        IsExpanded = false;
        foreach (TreeNode child in _children)
            child.CollapseAll();
    }
}

/// <summary>Opções de criação de um <see cref="FormigaTreeView"/> via API <c>CreateTreeView</c>.</summary>
public sealed class TreeViewOptions
{
    public string Title { get; set; } = string.Empty;
    public List<TreeNode> Nodes { get; set; } = new();
    public float ItemHeight { get; set; } = 30f;
    public float IndentWidth { get; set; } = 20f;
    public bool ShowLines { get; set; } = true;

    /// <summary>Quando verdadeiro (padrão), clicar sobre um nó pai encolhe/revela seus níveis filhos automaticamente.</summary>
    public bool ToggleOnNodeClick { get; set; } = true;

    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; } = 280f;
    public float Height { get; set; } = 280f;
    public float? CornerRadius { get; set; }
    public float? FontSize { get; set; }
    public float Opacity { get; set; } = 1f;
    public FormigaColor? BackgroundColor { get; set; }
    public FormigaColor? BorderColor { get; set; }
    public FormigaColor? SelectedColor { get; set; }
    public FormigaColor? HoverColor { get; set; }
    public FormigaColor? LineColor { get; set; }
    public FormigaColor? TextColor { get; set; }
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Left;
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;
    public Thickness Margin { get; set; } = Thickness.Zero;
    public Action<TreeNode>? OnNodeSelected { get; set; }
    public Action<TreeNode>? OnNodeExpanded { get; set; }
    public Action<TreeNode>? OnNodeCollapsed { get; set; }
    public Action<TreeNode>? OnNodeDoubleClick { get; set; }
}

/// <summary>
/// Componente hierárquico <see cref="FormigaTreeView"/> que encolhe e revela subníveis
/// conforme o usuário clica em cada nó ou seta de expansão, com linhas de hierarquia, ícones,
/// badges, barra de rolagem e navegação por teclado.
/// </summary>
public sealed class FormigaTreeView : FormigaView
{
    private readonly List<TreeNode> _nodes = new();
    private string _title = string.Empty;
    private float _itemHeight = 30f;
    private float _indentWidth = 20f;
    private bool _showLines = true;
    private bool _toggleOnNodeClick = true;
    private float _scrollY;
    private TreeNode? _selectedNode;
    private TreeNode? _lastClickedNode;
    private float? _cornerRadius;
    private float? _fontSize;
    private FormigaColor? _backgroundColor;
    private FormigaColor? _borderColor;
    private FormigaColor? _selectedColor;
    private FormigaColor? _hoverColor;
    private FormigaColor? _lineColor;
    private FormigaColor? _textColor;

    public const float ScrollbarWidth = 10f;

    public override bool CanFocus => true;

    public string Title
    {
        get => _title;
        set { _title = value ?? string.Empty; UpdateScrollBounds(); Invalidate(); }
    }

    public float ItemHeight
    {
        get => _itemHeight;
        set { _itemHeight = Math.Clamp(value, 22f, 64f); UpdateScrollBounds(); Invalidate(); }
    }

    public float IndentWidth
    {
        get => _indentWidth;
        set { _indentWidth = Math.Clamp(value, 12f, 44f); Invalidate(); }
    }

    public bool ShowLines
    {
        get => _showLines;
        set { _showLines = value; Invalidate(); }
    }

    public bool ToggleOnNodeClick
    {
        get => _toggleOnNodeClick;
        set => _toggleOnNodeClick = value;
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

    public FormigaColor? LineColor
    {
        get => _lineColor;
        set { _lineColor = value; Invalidate(); }
    }

    public FormigaColor? TextColor
    {
        get => _textColor;
        set { _textColor = value; Invalidate(); }
    }

    public IReadOnlyList<TreeNode> Nodes => _nodes;

    public TreeNode? SelectedNode
    {
        get => _selectedNode;
        set => SelectNode(value);
    }

    public int HoveredVisibleIndex { get; internal set; } = -1;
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

    public event Action<TreeNode>? OnNodeSelected;
    public event Action<TreeNode>? OnNodeExpanded;
    public event Action<TreeNode>? OnNodeCollapsed;
    public event Action<TreeNode>? OnNodeDoubleClick;

    public FormigaTreeView(TreeViewOptions? options = null)
    {
        if (options is null)
            return;

        _title = options.Title ?? string.Empty;
        _itemHeight = Math.Clamp(options.ItemHeight, 22f, 64f);
        _indentWidth = Math.Clamp(options.IndentWidth, 12f, 44f);
        _showLines = options.ShowLines;
        _toggleOnNodeClick = options.ToggleOnNodeClick;
        _cornerRadius = options.CornerRadius;
        _fontSize = options.FontSize;
        _backgroundColor = options.BackgroundColor;
        _borderColor = options.BorderColor;
        _selectedColor = options.SelectedColor;
        _hoverColor = options.HoverColor;
        _lineColor = options.LineColor;
        _textColor = options.TextColor;
        Opacity = options.Opacity;

        Layout.X = options.X;
        Layout.Y = options.Y;
        Layout.Width = options.Width;
        Layout.Height = options.Height;
        Layout.HorizontalAlignment = options.HorizontalAlignment;
        Layout.VerticalAlignment = options.VerticalAlignment;
        Layout.Margin = options.Margin;

        if (options.Nodes is not null)
            _nodes.AddRange(options.Nodes);

        if (options.OnNodeSelected is not null) OnNodeSelected += options.OnNodeSelected;
        if (options.OnNodeExpanded is not null) OnNodeExpanded += options.OnNodeExpanded;
        if (options.OnNodeCollapsed is not null) OnNodeCollapsed += options.OnNodeCollapsed;
        if (options.OnNodeDoubleClick is not null) OnNodeDoubleClick += options.OnNodeDoubleClick;
    }

    public float GetHeaderHeight() => string.IsNullOrWhiteSpace(_title) ? 0f : 34f;

    public RectF GetContentRect()
    {
        float headerH = GetHeaderHeight();
        float w = Math.Max(16f, Bounds.Width - (HasVerticalScrollbar ? ScrollbarWidth : 0f));
        float h = Math.Max(16f, Bounds.Height - headerH);
        return new RectF(Bounds.X, Bounds.Y + headerH, w, h);
    }

    /// <summary>Retorna a lista achatada de nós visíveis (respeitando quais níveis estão expandidos).</summary>
    public List<(TreeNode Node, int Depth)> GetVisibleNodes()
    {
        var result = new List<(TreeNode, int)>();
        foreach (TreeNode root in _nodes)
            CollectVisible(root, 0, result);
        return result;
    }

    private static void CollectVisible(TreeNode node, int depth, List<(TreeNode, int)> list)
    {
        list.Add((node, depth));
        if (node.IsExpanded && node.HasChildren)
        {
            foreach (TreeNode child in node.Children)
                CollectVisible(child, depth + 1, list);
        }
    }

    public RectF GetRowRect(int visibleIndex)
    {
        RectF content = GetContentRect();
        float y = content.Y + (visibleIndex * _itemHeight) - _scrollY;
        return new RectF(content.X, y, content.Width, _itemHeight);
    }

    public RectF GetChevronRect(int visibleIndex, int depth)
    {
        RectF row = GetRowRect(visibleIndex);
        float x = row.X + 8f + depth * _indentWidth;
        return new RectF(x, row.CenterY - 9f, 18f, 18f);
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

    public int HitTestVisibleRow(float localX, float localY)
    {
        RectF content = GetContentRect();
        if (!content.Contains(localX, localY))
            return -1;

        var visible = GetVisibleNodes();
        int idx = (int)MathF.Floor((localY - content.Y + _scrollY) / _itemHeight);
        return idx >= 0 && idx < visible.Count ? idx : -1;
    }

    public TreeNode AddRootNode(TreeNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.Parent = null;
        _nodes.Add(node);
        UpdateScrollBounds();
        Invalidate();
        return node;
    }

    public TreeNode AddRootNode(string text, string? icon = null, bool isExpanded = false, string? badge = null, object? tag = null) =>
        AddRootNode(new TreeNode(text, icon, isExpanded, badge, tag));

    public void ClearNodes()
    {
        _nodes.Clear();
        _selectedNode = null;
        _scrollY = 0f;
        UpdateScrollBounds();
        Invalidate();
    }

    public void SelectNode(TreeNode? node)
    {
        if (node is not null && !node.IsEnabled)
            return;

        if (ReferenceEquals(_selectedNode, node))
            return;

        _selectedNode = node;
        Invalidate();
        if (node is not null)
            OnNodeSelected?.Invoke(node);
    }

    public void ToggleNode(TreeNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (!node.HasChildren || !node.IsEnabled)
            return;

        node.IsExpanded = !node.IsExpanded;
        UpdateScrollBounds();
        Invalidate();

        if (node.IsExpanded)
            OnNodeExpanded?.Invoke(node);
        else
            OnNodeCollapsed?.Invoke(node);
    }

    public void ExpandNode(TreeNode node)
    {
        if (!node.HasChildren || node.IsExpanded) return;
        ToggleNode(node);
    }

    public void CollapseNode(TreeNode node)
    {
        if (!node.HasChildren || !node.IsExpanded) return;
        ToggleNode(node);
    }

    public void ExpandAll()
    {
        foreach (TreeNode node in _nodes)
            node.ExpandAll();
        UpdateScrollBounds();
        Invalidate();
    }

    public void CollapseAll()
    {
        foreach (TreeNode node in _nodes)
            node.CollapseAll();
        UpdateScrollBounds();
        Invalidate();
    }

    internal void HandleRowClick(int visibleIndex, float localX, float localY, bool isDoubleClick)
    {
        var visible = GetVisibleNodes();
        if (visibleIndex < 0 || visibleIndex >= visible.Count)
            return;

        var (node, depth) = visible[visibleIndex];
        if (!node.IsEnabled)
            return;

        bool sameNodeDoubleClick = isDoubleClick && ReferenceEquals(_lastClickedNode, node);
        _lastClickedNode = node;

        bool hitChevron = node.HasChildren && GetChevronRect(visibleIndex, depth).Contains(localX, localY);
        SelectNode(node);

        if (hitChevron || (_toggleOnNodeClick && node.HasChildren))
        {
            ToggleNode(node);
        }

        if (sameNodeDoubleClick)
        {
            if (!_toggleOnNodeClick && node.HasChildren)
                ToggleNode(node);
            OnNodeDoubleClick?.Invoke(node);
        }
    }

    public void SelectNextVisible()
    {
        var visible = GetVisibleNodes();
        if (visible.Count == 0) return;
        int cur = _selectedNode is null ? -1 : visible.FindIndex(x => ReferenceEquals(x.Node, _selectedNode));
        int next = Math.Min(visible.Count - 1, cur + 1);
        SelectNode(visible[next].Node);
        EnsureVisibleIndex(next);
    }

    public void SelectPreviousVisible()
    {
        var visible = GetVisibleNodes();
        if (visible.Count == 0) return;
        int cur = _selectedNode is null ? visible.Count : visible.FindIndex(x => ReferenceEquals(x.Node, _selectedNode));
        int prev = Math.Max(0, cur - 1);
        SelectNode(visible[prev].Node);
        EnsureVisibleIndex(prev);
    }

    private void EnsureVisibleIndex(int visibleIndex)
    {
        UpdateScrollBounds();
        RectF content = GetContentRect();
        float top = visibleIndex * _itemHeight;
        float bottom = top + _itemHeight;
        if (top < _scrollY)
            _scrollY = Math.Clamp(top, 0f, MaxScrollY);
        else if (bottom > _scrollY + content.Height)
            _scrollY = Math.Clamp(bottom - content.Height, 0f, MaxScrollY);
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
        float totalH = GetVisibleNodes().Count * _itemHeight;
        MaxScrollY = Math.Max(0f, totalH - viewportH);
        _scrollY = Math.Clamp(_scrollY, 0f, MaxScrollY);
    }

    public override void Dispose()
    {
        OnNodeSelected = null;
        OnNodeExpanded = null;
        OnNodeCollapsed = null;
        OnNodeDoubleClick = null;
        _nodes.Clear();
        base.Dispose();
    }
}
