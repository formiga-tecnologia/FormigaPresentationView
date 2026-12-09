using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>Modo de comportamento de conteúdo que ultrapassa os limites de um painel.</summary>
public enum OverflowMode
{
    /// <summary>Conteúdo visível sem recorte e sem barras de rolagem.</summary>
    Visible,
    /// <summary>Conteúdo recortado aos limites do painel, sem barras de rolagem.</summary>
    Hidden,
    /// <summary>Exibe barra de rolagem automaticamente quando o conteúdo exceder a área visível.</summary>
    Auto,
    /// <summary>Sempre exibe a barra de rolagem correspondente.</summary>
    Scroll
}

/// <summary>Opções de criação de um painel via API <c>CreatePanel</c>.</summary>
public sealed class PanelOptions
{
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; } = 320f;
    public float Height { get; set; } = 180f;
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Left;
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;
    public Thickness Margin { get; set; } = Thickness.Zero;
    public Thickness Padding { get; set; } = new(10f);
    public FormigaColor? BackgroundColor { get; set; }
    public FormigaColor? BorderColor { get; set; }
    public float? CornerRadius { get; set; }
    public float Opacity { get; set; } = 1f;
    public OverflowMode OverflowX { get; set; } = OverflowMode.Visible;
    public OverflowMode OverflowY { get; set; } = OverflowMode.Visible;
    public float? ContentWidth { get; set; }
    public float? ContentHeight { get; set; }
    public float? MinContentWidth { get; set; }
    public float? MinContentHeight { get; set; }
    public float ScrollbarThickness { get; set; } = 12f;
}

/// <summary>
/// Painel decorativo ou contêiner rolável com suporte a Overflow X e Y,
/// barras de rolagem interativas e hospedagem de componentes filhos.
/// </summary>
public sealed class FormigaPanel : FormigaView
{
    private readonly List<FormigaView> _children = new();
    private FormigaColor? _backgroundColor;
    private FormigaColor? _borderColor;
    private float? _cornerRadius;
    private OverflowMode _overflowX = OverflowMode.Visible;
    private OverflowMode _overflowY = OverflowMode.Visible;
    private float _scrollX;
    private float _scrollY;
    private float? _explicitContentWidth;
    private float? _explicitContentHeight;
    private float _scrollbarThickness = 12f;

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

    public float? CornerRadius
    {
        get => _cornerRadius;
        set { _cornerRadius = value; Invalidate(); }
    }

    /// <summary>Comportamento de overflow horizontal (eixo X).</summary>
    public OverflowMode OverflowX
    {
        get => _overflowX;
        set { _overflowX = value; UpdateScrollMetrics(); Invalidate(); }
    }

    /// <summary>Comportamento de overflow vertical (eixo Y).</summary>
    public OverflowMode OverflowY
    {
        get => _overflowY;
        set { _overflowY = value; UpdateScrollMetrics(); Invalidate(); }
    }

    /// <summary>Espessura visual das barras de rolagem em pixels lógicos.</summary>
    public float ScrollbarThickness
    {
        get => _scrollbarThickness;
        set { _scrollbarThickness = Math.Clamp(value, 8f, 24f); UpdateScrollMetrics(); Invalidate(); }
    }

    /// <summary>Largura explícita do conteúdo interno (opcional; quando nula é calculada pelos filhos).</summary>
    public float? ExplicitContentWidth
    {
        get => _explicitContentWidth;
        set { _explicitContentWidth = value; UpdateScrollMetrics(); Invalidate(); }
    }

    /// <summary>Altura explícita do conteúdo interno (opcional; quando nula é calculada pelos filhos).</summary>
    public float? ExplicitContentHeight
    {
        get => _explicitContentHeight;
        set { _explicitContentHeight = value; UpdateScrollMetrics(); Invalidate(); }
    }

    /// <summary>Largura mínima virtual usada ao distribuir filhos percentuais (evita esmagar o layout em janelas pequenas).</summary>
    public float? MinContentWidth { get; set; }

    /// <summary>Altura mínima virtual usada ao distribuir filhos percentuais (evita esmagar o layout em janelas pequenas).</summary>
    public float? MinContentHeight { get; set; }

    /// <summary>Largura total calculada do conteúdo interno.</summary>
    public float ContentWidth { get; private set; }

    /// <summary>Altura total calculada do conteúdo interno.</summary>
    public float ContentHeight { get; private set; }

    /// <summary>Deslocamento atual de rolagem horizontal.</summary>
    public float ScrollX
    {
        get => _scrollX;
        set
        {
            float clamped = Math.Clamp(value, 0f, MaxScrollX);
            if (MathF.Abs(_scrollX - clamped) < 0.01f) return;
            _scrollX = clamped;
            Invalidate();
        }
    }

    /// <summary>Deslocamento atual de rolagem vertical.</summary>
    public float ScrollY
    {
        get => _scrollY;
        set
        {
            float clamped = Math.Clamp(value, 0f, MaxScrollY);
            if (MathF.Abs(_scrollY - clamped) < 0.01f) return;
            _scrollY = clamped;
            Invalidate();
        }
    }

    /// <summary>Limite máximo de rolagem horizontal.</summary>
    public float MaxScrollX { get; private set; }

    /// <summary>Limite máximo de rolagem vertical.</summary>
    public float MaxScrollY { get; private set; }

    /// <summary>Indica se a barra de rolagem horizontal está visível.</summary>
    public bool HasHorizontalScrollbar { get; private set; }

    /// <summary>Indica se a barra de rolagem vertical está visível.</summary>
    public bool HasVerticalScrollbar { get; private set; }

    /// <summary>Indica se o conteúdo interno deve ser recortado aos limites do painel.</summary>
    public bool ClipsContent =>
        _overflowX != OverflowMode.Visible || _overflowY != OverflowMode.Visible;

    /// <summary>Indica se a barra vertical está em destaque (hover).</summary>
    public bool IsVerticalScrollbarHovered { get; internal set; }

    /// <summary>Indica se a barra horizontal está em destaque (hover).</summary>
    public bool IsHorizontalScrollbarHovered { get; internal set; }

    /// <summary>Lista de componentes filhos hospedados dentro deste painel.</summary>
    public IReadOnlyList<FormigaView> Children => _children;

    public FormigaPanel(float x = 0, float y = 0, float width = 260, float height = 160)
    {
        Layout.X = x;
        Layout.Y = y;
        Layout.Width = width;
        Layout.Height = height;
        Layout.Padding = new Thickness(10f);
    }

    public FormigaPanel(PanelOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        Layout.X = options.X;
        Layout.Y = options.Y;
        Layout.Width = options.Width;
        Layout.Height = options.Height;
        Layout.HorizontalAlignment = options.HorizontalAlignment;
        Layout.VerticalAlignment = options.VerticalAlignment;
        Layout.Margin = options.Margin;
        Layout.Padding = options.Padding;
        _backgroundColor = options.BackgroundColor;
        _borderColor = options.BorderColor;
        _cornerRadius = options.CornerRadius;
        Opacity = options.Opacity;
        _overflowX = options.OverflowX;
        _overflowY = options.OverflowY;
        _explicitContentWidth = options.ContentWidth;
        _explicitContentHeight = options.ContentHeight;
        MinContentWidth = options.MinContentWidth;
        MinContentHeight = options.MinContentHeight;
        _scrollbarThickness = Math.Clamp(options.ScrollbarThickness, 8f, 24f);
    }

    /// <summary>Adiciona um componente filho dentro deste painel.</summary>
    public void AddChild(FormigaView child)
    {
        ArgumentNullException.ThrowIfNull(child);
        if (IsDisposed || child.IsDisposed || ReferenceEquals(child, this))
            return;

        if (!_children.Contains(child))
        {
            // Se o componente estava diretamente na página, move-o para dentro do painel
            if (child.OwnerPage is not null && child.ParentPanel is null)
                child.OwnerPage.RemoveView(child);

            child.ParentPanel?.RemoveChild(child);
            child.ParentPanel = this;
            child.OwnerPage = OwnerPage;
            _children.Add(child);

            if (OwnerPage is not null)
                OwnerPage.NeedsLayout = true;

            Invalidate();
        }
    }

    /// <summary>Remove um componente filho deste painel.</summary>
    public bool RemoveChild(FormigaView child)
    {
        if (_children.Remove(child))
        {
            child.ParentPanel = null;
            if (OwnerPage is not null)
                OwnerPage.NeedsLayout = true;
            Invalidate();
            return true;
        }

        return false;
    }

    /// <summary>Remove todos os componentes filhos deste painel.</summary>
    public void ClearChildren()
    {
        foreach (FormigaView child in _children.ToArray())
            child.ParentPanel = null;
        _children.Clear();
        UpdateScrollMetrics();
        Invalidate();
    }

    /// <summary>Área visível interna do painel (excluindo as barras de rolagem ativas).</summary>
    public RectF GetViewportRect()
    {
        float w = Math.Max(0f, Bounds.Width - (HasVerticalScrollbar ? _scrollbarThickness : 0f));
        float h = Math.Max(0f, Bounds.Height - (HasHorizontalScrollbar ? _scrollbarThickness : 0f));
        return new RectF(Bounds.X, Bounds.Y, w, h);
    }

    /// <summary>Retângulo da trilha da barra de rolagem vertical (em coordenadas de tela).</summary>
    public RectF GetVerticalScrollbarTrackRect()
    {
        if (!HasVerticalScrollbar)
            return new RectF(0, 0, 0, 0);

        float trackH = Math.Max(0f, Bounds.Height - (HasHorizontalScrollbar ? _scrollbarThickness : 0f));
        return new RectF(Bounds.Right - _scrollbarThickness, Bounds.Y, _scrollbarThickness, trackH);
    }

    /// <summary>Retângulo do polegar (thumb) da barra de rolagem vertical.</summary>
    public RectF GetVerticalScrollbarThumbRect()
    {
        if (!HasVerticalScrollbar)
            return new RectF(0, 0, 0, 0);

        RectF track = GetVerticalScrollbarTrackRect();
        float viewportH = Math.Max(1f, track.Height);
        float contentH = Math.Max(viewportH, ContentHeight);
        float thumbH = Math.Clamp(track.Height * (viewportH / contentH), 24f, Math.Max(24f, track.Height - 4f));
        float availableTravel = Math.Max(0f, track.Height - 4f - thumbH);
        float ratio = MaxScrollY > 0f ? ScrollY / MaxScrollY : 0f;
        float thumbY = track.Y + 2f + (availableTravel * ratio);

        return new RectF(track.X + 2f, thumbY, Math.Max(4f, track.Width - 4f), thumbH);
    }

    /// <summary>Retângulo da trilha da barra de rolagem horizontal (em coordenadas de tela).</summary>
    public RectF GetHorizontalScrollbarTrackRect()
    {
        if (!HasHorizontalScrollbar)
            return new RectF(0, 0, 0, 0);

        float trackW = Math.Max(0f, Bounds.Width - (HasVerticalScrollbar ? _scrollbarThickness : 0f));
        return new RectF(Bounds.X, Bounds.Bottom - _scrollbarThickness, trackW, _scrollbarThickness);
    }

    /// <summary>Retângulo do polegar (thumb) da barra de rolagem horizontal.</summary>
    public RectF GetHorizontalScrollbarThumbRect()
    {
        if (!HasHorizontalScrollbar)
            return new RectF(0, 0, 0, 0);

        RectF track = GetHorizontalScrollbarTrackRect();
        float viewportW = Math.Max(1f, track.Width);
        float contentW = Math.Max(viewportW, ContentWidth);
        float thumbW = Math.Clamp(track.Width * (viewportW / contentW), 24f, Math.Max(24f, track.Width - 4f));
        float availableTravel = Math.Max(0f, track.Width - 4f - thumbW);
        float ratio = MaxScrollX > 0f ? ScrollX / MaxScrollX : 0f;
        float thumbX = track.X + 2f + (availableTravel * ratio);

        return new RectF(thumbX, track.Y + 2f, thumbW, Math.Max(4f, track.Height - 4f));
    }

    /// <summary>Desloca a rolagem do painel pelos deltas informados.</summary>
    public void ScrollBy(float deltaX, float deltaY)
    {
        bool changed = false;
        if (MathF.Abs(deltaX) > 0.01f && MaxScrollX > 0f)
        {
            float nextX = Math.Clamp(_scrollX + deltaX, 0f, MaxScrollX);
            if (MathF.Abs(nextX - _scrollX) > 0.01f)
            {
                _scrollX = nextX;
                changed = true;
            }
        }

        if (MathF.Abs(deltaY) > 0.01f && MaxScrollY > 0f)
        {
            float nextY = Math.Clamp(_scrollY + deltaY, 0f, MaxScrollY);
            if (MathF.Abs(nextY - _scrollY) > 0.01f)
            {
                _scrollY = nextY;
                changed = true;
            }
        }

        if (changed)
            Invalidate();
    }

    /// <summary>Recalcula dimensões de conteúdo, visibilidade das barras de rolagem e limites de scroll.</summary>
    internal void UpdateScrollMetrics()
    {
        float maxRight = 0f;
        float maxBottom = 0f;

        foreach (FormigaView child in _children)
        {
            if (child.IsDisposed || !child.IsVisible)
                continue;

            float relRight = (child.Bounds.Right - Bounds.X) + Layout.Padding.Right;
            float relBottom = (child.Bounds.Bottom - Bounds.Y) + Layout.Padding.Bottom;
            if (relRight > maxRight) maxRight = relRight;
            if (relBottom > maxBottom) maxBottom = relBottom;
        }

        ContentWidth = Math.Max(_explicitContentWidth ?? 0f, maxRight);
        ContentHeight = Math.Max(_explicitContentHeight ?? 0f, maxBottom);

        // Primeira passada de decisão de visibilidade das scrollbars
        bool needH = _overflowX == OverflowMode.Scroll ||
                     (_overflowX == OverflowMode.Auto && ContentWidth > Bounds.Width + 0.5f);
        bool needV = _overflowY == OverflowMode.Scroll ||
                     (_overflowY == OverflowMode.Auto && ContentHeight > Bounds.Height + 0.5f);

        // Segunda passada: se uma barra apareceu, a área útil diminui e pode exigir a outra barra
        if (needV && !needH && _overflowX == OverflowMode.Auto)
        {
            float availW = Math.Max(0f, Bounds.Width - _scrollbarThickness);
            if (ContentWidth > availW + 0.5f)
                needH = true;
        }

        if (needH && !needV && _overflowY == OverflowMode.Auto)
        {
            float availH = Math.Max(0f, Bounds.Height - _scrollbarThickness);
            if (ContentHeight > availH + 0.5f)
                needV = true;
        }

        HasHorizontalScrollbar = needH;
        HasVerticalScrollbar = needV;

        RectF viewport = GetViewportRect();
        MaxScrollX = (_overflowX is OverflowMode.Auto or OverflowMode.Scroll)
            ? Math.Max(0f, ContentWidth - viewport.Width)
            : 0f;
        MaxScrollY = (_overflowY is OverflowMode.Auto or OverflowMode.Scroll)
            ? Math.Max(0f, ContentHeight - viewport.Height)
            : 0f;

        _scrollX = Math.Clamp(_scrollX, 0f, MaxScrollX);
        _scrollY = Math.Clamp(_scrollY, 0f, MaxScrollY);
    }

    /// <summary>Propaga a página proprietária para todos os filhos recursivamente.</summary>
    internal void SyncOwnerPage(WindowManager.FormigaPage? page)
    {
        OwnerPage = page;
        foreach (FormigaView child in _children)
        {
            if (child is FormigaPanel subPanel)
                subPanel.SyncOwnerPage(page);
            else if (child is FormigaSideBar subSideBar)
                subSideBar.SyncOwnerPage(page);
            else if (child is FormigaTabGroup subTabGroup)
                subTabGroup.SyncOwnerPage(page);
            else
                child.OwnerPage = page;
        }
    }

    public override void Dispose()
    {
        if (IsDisposed)
            return;

        foreach (FormigaView child in _children.ToArray())
            child.Dispose();
        _children.Clear();

        base.Dispose();
    }
}
