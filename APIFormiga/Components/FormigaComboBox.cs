using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>Opções de criação de uma ComboBox via API <c>CreateComboBox</c>.</summary>
public sealed class ComboBoxOptions
{
    public List<string> Items { get; set; } = new();
    public int SelectedIndex { get; set; } = -1;
    public string Placeholder { get; set; } = "Selecione uma opção...";
    public int MaxVisibleItems { get; set; } = 6;
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; } = 220f;
    public float Height { get; set; } = 34f;
    public float? FontSize { get; set; }
    public float? CornerRadius { get; set; }
    public FormigaColor? BackgroundColor { get; set; }
    public FormigaColor? BorderColor { get; set; }
    public FormigaColor? FontColor { get; set; }
    public float Opacity { get; set; } = 1f;
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Left;
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;
    public Thickness Margin { get; set; } = Thickness.Zero;
    public Action<int, string>? OnSelectionChanged { get; set; }
}

/// <summary>
/// Controle de caixa de combinação (ComboBox / dropdown) com lista suspensa selecionável.
/// </summary>
public sealed class FormigaComboBox : FormigaView
{
    private readonly List<string> _items = new();
    private int _selectedIndex = -1;
    private string _placeholder = "Selecione uma opção...";
    private bool _isOpen;
    private float? _fontSize;
    private float? _cornerRadius;
    private FormigaColor? _backgroundColor;
    private FormigaColor? _borderColor;
    private FormigaColor? _fontColor;

    public const float ItemHeight = 30f;

    public override bool CanFocus => true;

    public IList<string> Items => _items;
    public int MaxVisibleItems { get; set; } = 6;
    public int ScrollIndex { get; internal set; }
    public int HoveredItemIndex { get; internal set; } = -1;

    public string Placeholder
    {
        get => _placeholder;
        set { _placeholder = value ?? string.Empty; Invalidate(); }
    }

    public int SelectedIndex
    {
        get => _selectedIndex;
        set => SelectIndex(value);
    }

    public string? SelectedItem =>
        _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex] : null;

    public bool IsOpen
    {
        get => _isOpen;
        set
        {
            if (_isOpen == value) return;
            _isOpen = value;
            if (!_isOpen)
                HoveredItemIndex = -1;
            Invalidate();
        }
    }

    public float? FontSize
    {
        get => _fontSize;
        set { _fontSize = value; Invalidate(); }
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

    public FormigaColor? FontColor
    {
        get => _fontColor;
        set { _fontColor = value; Invalidate(); }
    }

    /// <summary>Evento disparado quando o item selecionado muda (índice, texto).</summary>
    public event Action<int, string>? OnSelectionChanged;

    public FormigaComboBox(ComboBoxOptions? options = null)
    {
        if (options is null)
            return;

        if (options.Items is not null)
            _items.AddRange(options.Items);

        _placeholder = options.Placeholder;
        MaxVisibleItems = Math.Max(1, options.MaxVisibleItems);
        _selectedIndex = options.SelectedIndex >= 0 && options.SelectedIndex < _items.Count
            ? options.SelectedIndex
            : -1;
        _fontSize = options.FontSize;
        _cornerRadius = options.CornerRadius;
        _backgroundColor = options.BackgroundColor;
        _borderColor = options.BorderColor;
        _fontColor = options.FontColor;
        Opacity = options.Opacity;

        Layout.X = options.X;
        Layout.Y = options.Y;
        Layout.Width = options.Width;
        Layout.Height = options.Height;
        Layout.HorizontalAlignment = options.HorizontalAlignment;
        Layout.VerticalAlignment = options.VerticalAlignment;
        Layout.Margin = options.Margin;

        if (options.OnSelectionChanged is not null)
            OnSelectionChanged += options.OnSelectionChanged;
    }

    /// <summary>Seleciona o item pelo índice informado e dispara <see cref="OnSelectionChanged"/>.</summary>
    public void SelectIndex(int index)
    {
        int clamped = index < 0 || index >= _items.Count ? -1 : index;
        if (_selectedIndex == clamped)
            return;

        _selectedIndex = clamped;
        Invalidate();

        if (_selectedIndex >= 0)
            OnSelectionChanged?.Invoke(_selectedIndex, _items[_selectedIndex]);
    }

    /// <summary>Seleciona o próximo item na lista.</summary>
    public void SelectNext()
    {
        if (_items.Count == 0) return;
        SelectIndex((_selectedIndex + 1) % _items.Count);
    }

    /// <summary>Seleciona o item anterior na lista.</summary>
    public void SelectPrevious()
    {
        if (_items.Count == 0) return;
        SelectIndex(_selectedIndex <= 0 ? _items.Count - 1 : _selectedIndex - 1);
    }

    /// <summary>Retângulo do dropdown aberto em coordenadas de tela (considerando scroll de painel pai).</summary>
    public RectF GetDropdownScreenRect()
    {
        RectF screenBounds = GetScreenBounds();
        int visibleCount = Math.Min(_items.Count, Math.Max(1, MaxVisibleItems));
        float height = (visibleCount * ItemHeight) + 8f;
        float y = screenBounds.Bottom + 3f;

        if (OwnerPage is not null)
        {
            float pageTop = OwnerPage.IsEmbeddedChild ? OwnerPage.Y : 0f;
            float pageBottom = pageTop + OwnerPage.Height;
            if (y + height > pageBottom - 6f)
            {
                float aboveY = screenBounds.Y - height - 3f;
                if (aboveY >= pageTop + 4f)
                    y = aboveY;
            }
        }

        return new RectF(screenBounds.X, y, screenBounds.Width, height);
    }

    /// <summary>Retângulo em tela de um item visível do dropdown.</summary>
    public RectF GetDropdownItemScreenRect(int itemIndex)
    {
        RectF dropdown = GetDropdownScreenRect();
        int relativeIdx = itemIndex - ScrollIndex;
        int visibleCount = Math.Min(_items.Count, Math.Max(1, MaxVisibleItems));
        if (relativeIdx < 0 || relativeIdx >= visibleCount)
            return new RectF(0, 0, 0, 0);

        return new RectF(dropdown.X + 4f, dropdown.Y + 4f + (relativeIdx * ItemHeight), dropdown.Width - 8f, ItemHeight);
    }

    /// <summary>Testa qual item do dropdown está sob a coordenada de tela (x, y).</summary>
    public int HitTestDropdownItem(float screenX, float screenY)
    {
        if (!IsOpen)
            return -1;

        RectF dropdown = GetDropdownScreenRect();
        if (!dropdown.Contains(screenX, screenY))
            return -1;

        int visibleCount = Math.Min(_items.Count, Math.Max(1, MaxVisibleItems));
        for (int i = 0; i < visibleCount; i++)
        {
            int itemIdx = ScrollIndex + i;
            if (itemIdx >= _items.Count) break;
            if (GetDropdownItemScreenRect(itemIdx).Contains(screenX, screenY))
                return itemIdx;
        }

        return -1;
    }

    /// <summary>Rola a lista suspensa quando houver mais itens do que <see cref="MaxVisibleItems"/>.</summary>
    public void ScrollDropdown(int deltaItems)
    {
        int maxScroll = Math.Max(0, _items.Count - MaxVisibleItems);
        int next = Math.Clamp(ScrollIndex + deltaItems, 0, maxScroll);
        if (next != ScrollIndex)
        {
            ScrollIndex = next;
            Invalidate();
        }
    }

    /// <summary>Calcula os limites deste controle em coordenadas de tela (descontando scroll dos painéis pais).</summary>
    public RectF GetScreenBounds()
    {
        float x = Bounds.X;
        float y = Bounds.Y;
        FormigaPanel? panel = ParentPanel;
        while (panel is not null)
        {
            x -= panel.ScrollX;
            y -= panel.ScrollY;
            panel = panel.ParentPanel;
        }

        return new RectF(x, y, Bounds.Width, Bounds.Height);
    }

    public override void Dispose()
    {
        OnSelectionChanged = null;
        base.Dispose();
    }
}
