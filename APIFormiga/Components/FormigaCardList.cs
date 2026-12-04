using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>
/// Item individual (card) exibido em uma <see cref="FormigaCardList"/>.
/// Pode ser reordenado na mesma lista ou arrastado para alimentar outra lista.
/// </summary>
public sealed class CardItem
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Title { get; set; } = "Card";
    public string Subtitle { get; set; } = string.Empty;
    public string? Tag { get; set; }
    public FormigaColor? AccentColor { get; set; }
    public object? Data { get; set; }

    public CardItem()
    {
    }

    public CardItem(string title, string subtitle = "", string? tag = null, FormigaColor? accentColor = null, object? data = null)
    {
        Title = title ?? string.Empty;
        Subtitle = subtitle ?? string.Empty;
        Tag = tag;
        AccentColor = accentColor;
        Data = data;
    }
}

/// <summary>Dados entregues quando um card ou componente é solto em uma <see cref="FormigaCardList"/>.</summary>
public sealed class CardDropEventArgs
{
    public required CardItem Card { get; init; }
    public FormigaCardList? SourceList { get; init; }
    public required FormigaCardList TargetList { get; init; }
    public int OldIndex { get; init; } = -1;
    public int NewIndex { get; init; }
    public FormigaView? DroppedView { get; init; }
    public PointF PointerPosition { get; init; }
    public bool IsSameList => ReferenceEquals(SourceList, TargetList);
}

/// <summary>Opções de criação de uma lista de cards arrastáveis via API <c>CreateCardList</c>.</summary>
public sealed class CardListOptions
{
    public string Title { get; set; } = string.Empty;
    public string EmptyText { get; set; } = "Arraste cards aqui...";
    public List<CardItem> Cards { get; set; } = new();
    public float CardHeight { get; set; } = 58f;
    public float CardSpacing { get; set; } = 8f;
    public bool AllowDragOut { get; set; } = true;
    public bool AllowDropIn { get; set; } = true;
    public bool AllowReorder { get; set; } = true;
    public bool AcceptExternalViews { get; set; } = true;
    public string? DragGroup { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; } = 260f;
    public float Height { get; set; } = 260f;
    public float? CornerRadius { get; set; }
    public float Opacity { get; set; } = 1f;
    public FormigaColor? BackgroundColor { get; set; }
    public FormigaColor? BorderColor { get; set; }
    public FormigaColor? AccentColor { get; set; }
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Left;
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;
    public Thickness Margin { get; set; } = Thickness.Zero;
    public Action<CardDropEventArgs>? OnCardDropped { get; set; }
    public Action<CardDropEventArgs>? OnCardReordered { get; set; }
    public Action<CardItem, int>? OnCardSelected { get; set; }
    public Func<FormigaView, object?, CardItem?>? ExternalViewToCard { get; set; }
}

/// <summary>
/// Lista interativa de cards com suporte nativo a Drag and Drop:
/// permite reordenar cards na mesma lista, arrastar cards entre listas diferentes
/// (alimentando a lista destino) ou soltar componentes arrastáveis sobre a lista.
/// </summary>
public sealed class FormigaCardList : FormigaView
{
    private readonly List<CardItem> _cards = new();
    private string _title = string.Empty;
    private string _emptyText = "Arraste cards aqui...";
    private float _cardHeight = 58f;
    private float _cardSpacing = 8f;
    private float _scrollY;
    private int _selectedIndex = -1;
    private float? _cornerRadius;
    private FormigaColor? _backgroundColor;
    private FormigaColor? _borderColor;
    private FormigaColor? _accentColor;

    public const float Padding = 10f;

    public override bool CanFocus => true;

    public string Title
    {
        get => _title;
        set { _title = value ?? string.Empty; Invalidate(); }
    }

    public string EmptyText
    {
        get => _emptyText;
        set { _emptyText = value ?? string.Empty; Invalidate(); }
    }

    public float CardHeight
    {
        get => _cardHeight;
        set { _cardHeight = Math.Clamp(value, 36f, 160f); UpdateScrollBounds(); Invalidate(); }
    }

    public float CardSpacing
    {
        get => _cardSpacing;
        set { _cardSpacing = Math.Clamp(value, 2f, 24f); UpdateScrollBounds(); Invalidate(); }
    }

    public bool AllowDragOut { get; set; } = true;
    public bool AllowDropIn { get; set; } = true;
    public bool AllowReorder { get; set; } = true;
    public bool AcceptExternalViews { get; set; } = true;
    public string? DragGroup { get; set; }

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

    public IReadOnlyList<CardItem> Cards => _cards;

    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            int next = value >= 0 && value < _cards.Count ? value : -1;
            if (_selectedIndex == next) return;
            _selectedIndex = next;
            Invalidate();
            if (_selectedIndex >= 0)
                OnCardSelected?.Invoke(_cards[_selectedIndex], _selectedIndex);
        }
    }

    public CardItem? SelectedCard =>
        _selectedIndex >= 0 && _selectedIndex < _cards.Count ? _cards[_selectedIndex] : null;

    public int HoveredCardIndex { get; internal set; } = -1;
    public int DraggingCardIndex { get; internal set; } = -1;
    public int DropPreviewIndex { get; internal set; } = -1;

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

    /// <summary>Conversor opcional que transforma um componente externo arrastado em um <see cref="CardItem"/>.</summary>
    public Func<FormigaView, object?, CardItem?>? ExternalViewToCard { get; set; }

    /// <summary>Disparado quando um card (da mesma lista, de outra lista ou de uma view externa) é solto nesta lista.</summary>
    public event Action<CardDropEventArgs>? OnCardDropped;

    /// <summary>Disparado quando um card é reordenado dentro desta mesma lista.</summary>
    public event Action<CardDropEventArgs>? OnCardReordered;

    /// <summary>Disparado quando um card da lista é selecionado por clique.</summary>
    public event Action<CardItem, int>? OnCardSelected;

    public FormigaCardList(CardListOptions? options = null)
    {
        AllowDrop = true;
        IsDraggable = true;

        if (options is null)
            return;

        _title = options.Title ?? string.Empty;
        _emptyText = options.EmptyText ?? "Arraste cards aqui...";
        _cardHeight = Math.Clamp(options.CardHeight, 36f, 160f);
        _cardSpacing = Math.Clamp(options.CardSpacing, 2f, 24f);
        AllowDragOut = options.AllowDragOut;
        AllowDropIn = options.AllowDropIn;
        AllowReorder = options.AllowReorder;
        AcceptExternalViews = options.AcceptExternalViews;
        DragGroup = options.DragGroup;
        AllowDrop = options.AllowDropIn;
        IsDraggable = options.AllowDragOut;

        _cornerRadius = options.CornerRadius;
        _backgroundColor = options.BackgroundColor;
        _borderColor = options.BorderColor;
        _accentColor = options.AccentColor;
        Opacity = options.Opacity;

        Layout.X = options.X;
        Layout.Y = options.Y;
        Layout.Width = options.Width;
        Layout.Height = options.Height;
        Layout.HorizontalAlignment = options.HorizontalAlignment;
        Layout.VerticalAlignment = options.VerticalAlignment;
        Layout.Margin = options.Margin;

        if (options.Cards is not null)
            _cards.AddRange(options.Cards);

        ExternalViewToCard = options.ExternalViewToCard;

        if (options.OnCardDropped is not null)
            OnCardDropped += options.OnCardDropped;
        if (options.OnCardReordered is not null)
            OnCardReordered += options.OnCardReordered;
        if (options.OnCardSelected is not null)
            OnCardSelected += options.OnCardSelected;
    }

    public float GetHeaderHeight() => string.IsNullOrWhiteSpace(_title) ? 0f : 32f;

    public RectF GetContentRect()
    {
        float headerH = GetHeaderHeight();
        float x = Bounds.X + Padding;
        float y = Bounds.Y + headerH + Padding;
        float w = Math.Max(20f, Bounds.Width - Padding * 2f - (HasVerticalScrollbar ? 8f : 0f));
        float h = Math.Max(20f, Bounds.Height - headerH - Padding * 2f);
        return new RectF(x, y, w, h);
    }

    public RectF GetCardRect(int index)
    {
        if (index < 0 || index >= _cards.Count)
            return new RectF(0, 0, 0, 0);

        RectF content = GetContentRect();
        float y = content.Y + index * (_cardHeight + _cardSpacing) - _scrollY;
        return new RectF(content.X, y, content.Width, _cardHeight);
    }

    /// <summary>Retorna o índice do card sob a coordenada local da página/painel, ou -1 se nenhum.</summary>
    public int HitTestCard(float localX, float localY)
    {
        RectF content = GetContentRect();
        if (!content.Contains(localX, localY))
            return -1;

        for (int i = 0; i < _cards.Count; i++)
        {
            if (GetCardRect(i).Contains(localX, localY))
                return i;
        }

        return -1;
    }

    /// <summary>Calcula o índice de inserção (0..Cards.Count) para um ponto Y durante o arraste.</summary>
    public int GetDropInsertionIndex(float localY)
    {
        if (_cards.Count == 0)
            return 0;

        for (int i = 0; i < _cards.Count; i++)
        {
            RectF rect = GetCardRect(i);
            if (localY < rect.CenterY)
                return i;
        }

        return _cards.Count;
    }

    /// <summary>Retorna a coordenada Y da linha indicadora de inserção para o índice informado.</summary>
    public float GetDropIndicatorY(int insertionIndex)
    {
        RectF content = GetContentRect();
        if (_cards.Count == 0 || insertionIndex <= 0)
            return content.Y - 2f;

        if (insertionIndex >= _cards.Count)
            return GetCardRect(_cards.Count - 1).Bottom + _cardSpacing * 0.5f;

        return GetCardRect(insertionIndex).Y - _cardSpacing * 0.5f;
    }

    /// <summary>Adiciona um novo card ao final da lista.</summary>
    public CardItem AddCard(CardItem card)
    {
        ArgumentNullException.ThrowIfNull(card);
        _cards.Add(card);
        UpdateScrollBounds();
        Invalidate();
        return card;
    }

    /// <summary>Cria e adiciona um novo card rapidamente pelo título e subtítulo.</summary>
    public CardItem AddCard(string title, string subtitle = "", string? tag = null, FormigaColor? accentColor = null, object? data = null) =>
        AddCard(new CardItem(title, subtitle, tag, accentColor, data));

    /// <summary>Insere um card na posição especificada.</summary>
    public void InsertCard(int index, CardItem card)
    {
        ArgumentNullException.ThrowIfNull(card);
        int clamped = Math.Clamp(index, 0, _cards.Count);
        _cards.Insert(clamped, card);
        UpdateScrollBounds();
        Invalidate();
    }

    /// <summary>Remove um card da lista.</summary>
    public bool RemoveCard(CardItem card)
    {
        int idx = _cards.IndexOf(card);
        if (idx < 0) return false;

        _cards.RemoveAt(idx);
        if (_selectedIndex == idx) _selectedIndex = -1;
        else if (_selectedIndex > idx) _selectedIndex--;

        UpdateScrollBounds();
        Invalidate();
        return true;
    }

    /// <summary>Remove todos os cards da lista.</summary>
    public void ClearCards()
    {
        _cards.Clear();
        _selectedIndex = -1;
        _scrollY = 0f;
        UpdateScrollBounds();
        Invalidate();
    }

    /// <summary>Verifica se esta lista aceita receber cards da lista de origem informada.</summary>
    public bool CanAcceptCardFrom(FormigaCardList sourceList)
    {
        if (IsDisposed || !IsVisible || !IsEnabled)
            return false;

        if (ReferenceEquals(sourceList, this))
            return AllowReorder;

        if (!AllowDropIn)
            return false;

        if (!string.IsNullOrWhiteSpace(DragGroup) && !string.IsNullOrWhiteSpace(sourceList.DragGroup))
            return string.Equals(DragGroup, sourceList.DragGroup, StringComparison.OrdinalIgnoreCase);

        return true;
    }

    /// <summary>Executa a entrega (Drop) de um card vindo desta ou de outra lista.</summary>
    public CardDropEventArgs? AcceptCardDrop(FormigaCardList sourceList, CardItem card, int targetIndex, PointF pointer)
    {
        if (!CanAcceptCardFrom(sourceList))
            return null;

        int oldIndex = sourceList._cards.IndexOf(card);
        if (oldIndex < 0)
            return null;

        bool sameList = ReferenceEquals(sourceList, this);
        int insertIndex = Math.Clamp(targetIndex, 0, _cards.Count);

        if (sameList)
        {
            if (insertIndex > oldIndex)
                insertIndex--;

            insertIndex = Math.Clamp(insertIndex, 0, _cards.Count - 1);
            if (insertIndex == oldIndex)
                return null;

            _cards.RemoveAt(oldIndex);
            _cards.Insert(insertIndex, card);
            _selectedIndex = insertIndex;
            UpdateScrollBounds();
            Invalidate();

            var reorderArgs = new CardDropEventArgs
            {
                Card = card,
                SourceList = sourceList,
                TargetList = this,
                OldIndex = oldIndex,
                NewIndex = insertIndex,
                PointerPosition = pointer
            };

            OnCardReordered?.Invoke(reorderArgs);
            OnCardDropped?.Invoke(reorderArgs);
            return reorderArgs;
        }
        else
        {
            sourceList.RemoveCard(card);
            int clampedTarget = Math.Clamp(insertIndex, 0, _cards.Count);
            _cards.Insert(clampedTarget, card);
            _selectedIndex = clampedTarget;
            UpdateScrollBounds();
            Invalidate();

            var dropArgs = new CardDropEventArgs
            {
                Card = card,
                SourceList = sourceList,
                TargetList = this,
                OldIndex = oldIndex,
                NewIndex = clampedTarget,
                PointerPosition = pointer
            };

            OnCardDropped?.Invoke(dropArgs);
            return dropArgs;
        }
    }

    /// <summary>Aceita um componente externo arrastável solto sobre esta lista, convertendo-o em card.</summary>
    public CardDropEventArgs? AcceptExternalViewDrop(FormigaView sourceView, object? dragData, int targetIndex, PointF pointer)
    {
        if (!AllowDropIn || !AcceptExternalViews || IsDisposed || !IsVisible || !IsEnabled)
            return null;

        CardItem? card = ExternalViewToCard?.Invoke(sourceView, dragData);
        if (card is null)
        {
            if (dragData is CardItem directCard)
            {
                card = directCard;
            }
            else
            {
                string title = dragData as string
                    ?? (sourceView is FormigaButton btn ? btn.Text
                    : sourceView is FormigaText txt ? txt.Text
                    : !string.IsNullOrWhiteSpace(sourceView.Name) ? sourceView.Name
                    : sourceView.GetType().Name);

                card = new CardItem(title, "Adicionado via Drag & Drop", "Drop", data: dragData);
            }
        }

        int insertIndex = Math.Clamp(targetIndex, 0, _cards.Count);
        _cards.Insert(insertIndex, card);
        _selectedIndex = insertIndex;
        UpdateScrollBounds();
        Invalidate();

        var args = new CardDropEventArgs
        {
            Card = card,
            SourceList = null,
            TargetList = this,
            OldIndex = -1,
            NewIndex = insertIndex,
            DroppedView = sourceView,
            PointerPosition = pointer
        };

        OnCardDropped?.Invoke(args);
        return args;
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
        float viewportH = Math.Max(20f, Bounds.Height - headerH - Padding * 2f);
        float totalH = _cards.Count == 0
            ? 0f
            : _cards.Count * _cardHeight + Math.Max(0, _cards.Count - 1) * _cardSpacing;

        MaxScrollY = Math.Max(0f, totalH - viewportH);
        _scrollY = Math.Clamp(_scrollY, 0f, MaxScrollY);
    }

    public override void Dispose()
    {
        OnCardDropped = null;
        OnCardReordered = null;
        OnCardSelected = null;
        ExternalViewToCard = null;
        _cards.Clear();
        base.Dispose();
    }
}
