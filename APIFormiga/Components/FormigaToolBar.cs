using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>
/// Botão individual de ícone da barra de ferramentas (<see cref="FormigaToolBar"/>).
/// </summary>
public sealed class ToolBarItem
{
    /// <summary>Identificador opcional do item.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Nome de ícone vetorial embutido ("new", "open", "save", "controls", "theme", "refresh",
    /// "zoom-in", "zoom-out", "info", "settings", "copy", "paste", "trash", "image", "reset", "check", "star")
    /// ou glifo de texto.
    /// </summary>
    public string Icon { get; set; } = "star";

    /// <summary>Texto curto opcional ao lado do ícone (exibido se <see cref="ShowLabel"/> for true).</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>Dica flutuante exibida ao passar o mouse sobre o ícone.</summary>
    public string Tooltip { get; set; } = string.Empty;

    /// <summary>Exibe o texto ao lado do ícone no botão da barra de ferramentas.</summary>
    public bool ShowLabel { get; set; }

    /// <summary>Quando verdadeiro, renderiza uma divisória vertical em vez de botão.</summary>
    public bool IsSeparator { get; set; }

    /// <summary>Indica se o botão está habilitado.</summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>Indica estado alternado/ativo do botão de ferramenta.</summary>
    public bool IsToggled { get; set; }

    /// <summary>Cor de destaque personalizada para o ícone.</summary>
    public FormigaColor? IconColor { get; set; }

    /// <summary>Ação executada ao clicar no ícone.</summary>
    public Action? OnClick { get; set; }

    public static ToolBarItem Separator() => new() { IsSeparator = true, IsEnabled = false };
}

/// <summary>Opções de criação da barra de ferramentas via API <c>CreateToolBar</c>.</summary>
public sealed class ToolBarOptions
{
    public float X { get; set; }
    public float Y { get; set; } = 30f;
    public float Width { get; set; } = 600f;
    public float Height { get; set; } = 42f;
    public float ItemSize { get; set; } = 32f;
    public float Spacing { get; set; } = 6f;
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Stretch;
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;
    public Thickness Margin { get; set; } = Thickness.Zero;
    public FormigaColor? BackgroundColor { get; set; }
    public FormigaColor? BorderColor { get; set; }
    public float Opacity { get; set; } = 1f;
    public List<ToolBarItem> Items { get; set; } = new();
}

/// <summary>
/// Barra de ferramentas com botões de ícones clicáveis que executam ações imediatas
/// e exibem tooltip ao passar o mouse.
/// </summary>
public sealed class FormigaToolBar : FormigaView
{
    private readonly List<ToolBarItem> _items = new();
    private FormigaColor? _backgroundColor;
    private FormigaColor? _borderColor;

    public IList<ToolBarItem> Items => _items;
    public float ItemSize { get; set; } = 32f;
    public float Spacing { get; set; } = 6f;

    public int HoveredItemIndex { get; internal set; } = -1;
    public int PressedItemIndex { get; internal set; } = -1;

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

    public FormigaToolBar(ToolBarOptions? options = null)
    {
        Layout.Height = 42f;
        Layout.HorizontalAlignment = HorizontalAlignment.Stretch;
        Layout.VerticalAlignment = VerticalAlignment.Top;

        if (options is null)
            return;

        Layout.X = options.X;
        Layout.Y = options.Y;
        Layout.Width = options.Width;
        Layout.Height = options.Height;
        Layout.HorizontalAlignment = options.HorizontalAlignment;
        Layout.VerticalAlignment = options.VerticalAlignment;
        Layout.Margin = options.Margin;
        ItemSize = Math.Max(22f, options.ItemSize);
        Spacing = Math.Max(2f, options.Spacing);
        _backgroundColor = options.BackgroundColor;
        _borderColor = options.BorderColor;
        Opacity = options.Opacity;

        if (options.Items is not null)
            _items.AddRange(options.Items);
    }

    /// <summary>Adiciona um novo botão de ícone à barra de ferramentas.</summary>
    public void AddItem(ToolBarItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _items.Add(item);
        Invalidate();
    }

    /// <summary>Retângulo clicável de um item específico na barra de ferramentas.</summary>
    public RectF GetItemRect(int index)
    {
        if (index < 0 || index >= _items.Count)
            return new RectF(0, 0, 0, 0);

        float cursorX = Bounds.X + 10f;
        float itemH = Math.Min(ItemSize, Math.Max(22f, Bounds.Height - 8f));
        float itemY = Bounds.Y + (Bounds.Height - itemH) * 0.5f;

        for (int i = 0; i < _items.Count; i++)
        {
            ToolBarItem item = _items[i];
            float w;
            if (item.IsSeparator)
            {
                w = 10f;
            }
            else if (item.ShowLabel && !string.IsNullOrWhiteSpace(item.Text))
            {
                w = itemH + 8f + (item.Text.Length * 7.2f);
            }
            else
            {
                w = itemH;
            }

            if (i == index)
                return new RectF(cursorX, itemY, w, itemH);

            cursorX += w + Spacing;
        }

        return new RectF(0, 0, 0, 0);
    }

    /// <summary>Retorna o índice do botão clicável sob (x, y), ou -1.</summary>
    public int HitTestItem(float x, float y)
    {
        for (int i = 0; i < _items.Count; i++)
        {
            if (!_items[i].IsSeparator && GetItemRect(i).Contains(x, y))
                return i;
        }

        return -1;
    }
}
