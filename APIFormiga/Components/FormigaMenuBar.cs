using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>Botões de controle de janela exibidos no final da barra de menu quando <c>HideStandartMenu = true</c>.</summary>
public enum MenuBarWindowButton
{
    None = 0,
    Minimize = 1,
    Maximize = 2,
    Close = 3
}

/// <summary>
/// Opção individual (botão) exibida dentro de um menu suspenso da barra de menus ou menu de contexto.
/// </summary>
public sealed class MenuOption
{
    public string Text { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public string? Shortcut { get; set; }
    public bool IsSeparator { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool IsChecked { get; set; }
    public Action? OnClick { get; set; }

    public static MenuOption Separator() => new() { IsSeparator = true, IsEnabled = false };
}

/// <summary>
/// Item de topo da barra de menu superior (ex.: "Arquivo", "Controles", "Ajuda").
/// Ao clicar, expande abaixo a lista de <see cref="Options"/> ou executa <see cref="OnClick"/>.
/// </summary>
public sealed class MenuBarItem
{
    public string Text { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
    public Action? OnClick { get; set; }
    public List<MenuOption> Options { get; set; } = new();
}

/// <summary>Opções de criação do menu superior via API <c>CreateMenuBar</c>.</summary>
public sealed class MenuBarOptions
{
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; } = 600f;
    public float Height { get; set; } = 30f;
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Stretch;
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Top;
    public Thickness Margin { get; set; } = Thickness.Zero;
    public float? FontSize { get; set; }
    public FormigaColor? BackgroundColor { get; set; }
    public FormigaColor? TextColor { get; set; }
    public FormigaColor? HoverColor { get; set; }
    public FormigaColor? DropdownBackgroundColor { get; set; }
    public float Opacity { get; set; } = 1f;

    /// <summary>
    /// Controla explicitamente a exibição dos botões Minimizar, Maximizar e Fechar ao final da barra.
    /// Quando nulo (padrão), exibe automaticamente quando a janela nativa possui <c>HideStandartMenu = true</c>.
    /// </summary>
    public bool? ShowWindowControls { get; set; }

    public List<MenuBarItem> Items { get; set; } = new();
}

/// <summary>
/// Barra de menu superior com textos clicáveis que expandem opções individuais em lista suspensa.
/// </summary>
public sealed class FormigaMenuBar : FormigaView
{
    private readonly List<MenuBarItem> _items = new();
    private float? _fontSize;
    private FormigaColor? _backgroundColor;
    private FormigaColor? _textColor;
    private FormigaColor? _hoverColor;
    private FormigaColor? _dropdownBackgroundColor;
    private bool? _showWindowControls;

    public const float OptionHeight = 30f;
    public const float SeparatorHeight = 10f;
    public const float DropdownPaddingY = 5f;
    public const float MinDropdownWidth = 210f;
    public const float WindowButtonWidth = 38f;

    public IList<MenuBarItem> Items => _items;

    public int OpenMenuIndex { get; internal set; } = -1;
    public int HoveredTopIndex { get; internal set; } = -1;
    public int HoveredOptionIndex { get; internal set; } = -1;
    public MenuBarWindowButton HoveredWindowButton { get; internal set; } = MenuBarWindowButton.None;
    public MenuBarWindowButton PressedWindowButton { get; internal set; } = MenuBarWindowButton.None;

    /// <summary>
    /// Controla se os botões de janela (Minimizar, Maximizar/Restaurar e Fechar) são exibidos no final da barra.
    /// Quando nulo, acompanha automaticamente <c>OwnerPage.HideStandartMenu</c> em janelas nativas.
    /// </summary>
    public bool? ShowWindowControls
    {
        get => _showWindowControls;
        set { _showWindowControls = value; Invalidate(); }
    }

    /// <summary>
    /// Indica se os botões de janela e a região arrastável estão ativos nesta barra de menu.
    /// </summary>
    public bool HasWindowControls =>
        _showWindowControls ?? (OwnerPage is { IsNativeWindow: true, HideStandartMenu: true });

    /// <summary>Indica se existe algum submenu expandido neste momento.</summary>
    public bool IsExpanded =>
        OpenMenuIndex >= 0 && OpenMenuIndex < _items.Count && _items[OpenMenuIndex].Options.Count > 0;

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

    public FormigaColor? TextColor
    {
        get => _textColor;
        set { _textColor = value; Invalidate(); }
    }

    public FormigaColor? HoverColor
    {
        get => _hoverColor;
        set { _hoverColor = value; Invalidate(); }
    }

    public FormigaColor? DropdownBackgroundColor
    {
        get => _dropdownBackgroundColor;
        set { _dropdownBackgroundColor = value; Invalidate(); }
    }

    public FormigaMenuBar(MenuBarOptions? options = null)
    {
        Layout.Height = 30f;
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
        _fontSize = options.FontSize;
        _backgroundColor = options.BackgroundColor;
        _textColor = options.TextColor;
        _hoverColor = options.HoverColor;
        _dropdownBackgroundColor = options.DropdownBackgroundColor;
        _showWindowControls = options.ShowWindowControls;
        Opacity = options.Opacity;

        if (options.Items is not null)
            _items.AddRange(options.Items);
    }

    /// <summary>Adiciona um novo item de topo à barra de menus.</summary>
    public void AddMenu(MenuBarItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _items.Add(item);
        Invalidate();
    }

    /// <summary>Abre o menu suspenso pelo índice informado.</summary>
    public void OpenMenu(int index)
    {
        if (index < 0 || index >= _items.Count)
        {
            CloseMenu();
            return;
        }

        OpenMenuIndex = index;
        HoveredOptionIndex = -1;
        Invalidate();
    }

    /// <summary>Fecha qualquer menu suspenso aberto.</summary>
    public void CloseMenu()
    {
        if (OpenMenuIndex == -1 && HoveredOptionIndex == -1)
            return;

        OpenMenuIndex = -1;
        HoveredOptionIndex = -1;
        Invalidate();
    }

    /// <summary>Retângulo clicável de um item de topo na barra de menus.</summary>
    public RectF GetTopItemRect(int index)
    {
        if (index < 0 || index >= _items.Count)
            return new RectF(0, 0, 0, 0);

        float fontSize = _fontSize ?? 13.5f;
        float cursorX = Bounds.X + 8f;

        for (int i = 0; i < _items.Count; i++)
        {
            float itemW = Math.Max(52f, _items[i].Text.Length * (fontSize * 0.56f) + 24f);
            if (i == index)
                return new RectF(cursorX, Bounds.Y + 3f, itemW, Math.Max(18f, Bounds.Height - 6f));

            cursorX += itemW + 2f;
        }

        return new RectF(0, 0, 0, 0);
    }

    /// <summary>Retângulo do painel suspenso do menu expandido.</summary>
    public RectF GetDropdownRect(int menuIndex, RectF? containerBounds = null)
    {
        if (menuIndex < 0 || menuIndex >= _items.Count)
            return new RectF(0, 0, 0, 0);

        MenuBarItem menu = _items[menuIndex];
        if (menu.Options.Count == 0)
            return new RectF(0, 0, 0, 0);

        RectF topRect = GetTopItemRect(menuIndex);
        float width = MinDropdownWidth;
        float height = DropdownPaddingY * 2f;

        foreach (MenuOption opt in menu.Options)
        {
            if (opt.IsSeparator)
            {
                height += SeparatorHeight;
            }
            else
            {
                height += OptionHeight;
                float est = 36f + opt.Text.Length * 7.6f + (string.IsNullOrEmpty(opt.Shortcut) ? 0f : opt.Shortcut.Length * 7f + 24f);
                if (est > width)
                    width = est;
            }
        }

        float x = topRect.X;
        float y = Bounds.Bottom + 1f;

        if (containerBounds.HasValue && containerBounds.Value.Width > 0f)
        {
            RectF c = containerBounds.Value;
            if (x + width > c.Right - 6f)
                x = Math.Max(c.X + 4f, c.Right - width - 6f);
            if (y + height > c.Bottom - 6f)
                y = Math.Max(Bounds.Bottom + 1f, c.Bottom - height - 6f);
        }

        return new RectF(x, y, width, height);
    }

    /// <summary>Retângulo de um botão de opção individual dentro do dropdown expandido.</summary>
    public RectF GetDropdownOptionRect(int menuIndex, int optionIndex, RectF? containerBounds = null)
    {
        if (menuIndex < 0 || menuIndex >= _items.Count)
            return new RectF(0, 0, 0, 0);

        MenuBarItem menu = _items[menuIndex];
        if (optionIndex < 0 || optionIndex >= menu.Options.Count)
            return new RectF(0, 0, 0, 0);

        RectF dropdown = GetDropdownRect(menuIndex, containerBounds);
        float y = dropdown.Y + DropdownPaddingY;

        for (int i = 0; i < menu.Options.Count; i++)
        {
            float h = menu.Options[i].IsSeparator ? SeparatorHeight : OptionHeight;
            if (i == optionIndex)
                return new RectF(dropdown.X + 4f, y, dropdown.Width - 8f, h);
            y += h;
        }

        return new RectF(0, 0, 0, 0);
    }

    /// <summary>
    /// Calcula os retângulos dos botões Minimizar, Maximizar/Restaurar e Fechar
    /// posicionados no final (canto direito) da barra de menu.
    /// </summary>
    public (RectF MinimizeRect, RectF MaximizeRect, RectF CloseRect) GetWindowButtonRects()
    {
        if (!HasWindowControls || Bounds.Width <= 0f || Bounds.Height <= 0f)
            return (default, default, default);

        float btnW = MathF.Min(WindowButtonWidth, MathF.Max(24f, Bounds.Width / 6f));
        float btnH = MathF.Max(18f, Bounds.Height - 1f);
        float y = Bounds.Y;

        var closeRect = new RectF(Bounds.Right - btnW, y, btnW, btnH);
        var maximizeRect = new RectF(closeRect.X - btnW, y, btnW, btnH);
        var minimizeRect = new RectF(maximizeRect.X - btnW, y, btnW, btnH);

        return (minimizeRect, maximizeRect, closeRect);
    }

    /// <summary>Retorna qual botão de controle de janela está sob (x, y), ou <see cref="MenuBarWindowButton.None"/>.</summary>
    public MenuBarWindowButton HitTestWindowButton(float x, float y)
    {
        if (!HasWindowControls || IsDisposed || !IsVisible || !Bounds.Contains(x, y))
            return MenuBarWindowButton.None;

        var (minRect, maxRect, closeRect) = GetWindowButtonRects();
        if (closeRect.Contains(x, y))
            return MenuBarWindowButton.Close;
        if (maxRect.Contains(x, y))
            return MenuBarWindowButton.Maximize;
        if (minRect.Contains(x, y))
            return MenuBarWindowButton.Minimize;

        return MenuBarWindowButton.None;
    }

    /// <summary>
    /// Retorna <c>true</c> quando o ponto (x, y) está na área arrastável da barra de menu
    /// (ou seja, dentro da barra, fora dos itens de menu e fora dos botões Minimizar/Maximizar/Fechar).
    /// </summary>
    public bool IsDragRegion(float x, float y)
    {
        if (!HasWindowControls || IsDisposed || !IsVisible || !Bounds.Contains(x, y))
            return false;

        if (HitTestWindowButton(x, y) != MenuBarWindowButton.None)
            return false;

        if (HitTestTopItem(x, y) >= 0)
            return false;

        return true;
    }

    /// <summary>Retorna o índice do item de topo sob (x, y), ou -1.</summary>
    public int HitTestTopItem(float x, float y)
    {
        float maxRight = float.MaxValue;
        if (HasWindowControls)
        {
            if (HitTestWindowButton(x, y) != MenuBarWindowButton.None)
                return -1;

            var (minRect, _, _) = GetWindowButtonRects();
            maxRight = minRect.X - 2f;
        }

        if (x >= maxRight)
            return -1;

        for (int i = 0; i < _items.Count; i++)
        {
            if (GetTopItemRect(i).Contains(x, y))
                return i;
        }

        return -1;
    }

    /// <summary>Retorna o índice da opção suspensa sob (x, y), ou -1.</summary>
    public int HitTestDropdownOption(float x, float y, RectF? containerBounds = null)
    {
        if (!IsExpanded)
            return -1;

        MenuBarItem menu = _items[OpenMenuIndex];
        for (int i = 0; i < menu.Options.Count; i++)
        {
            if (!menu.Options[i].IsSeparator && GetDropdownOptionRect(OpenMenuIndex, i, containerBounds).Contains(x, y))
                return i;
        }

        return -1;
    }

    public override bool HitTest(float x, float y)
    {
        if (IsDisposed || !IsVisible)
            return false;

        if (Bounds.Contains(x, y))
            return true;

        if (IsExpanded)
        {
            RectF? container = OwnerPage is not null
                ? new RectF(OwnerPage.IsEmbeddedChild ? OwnerPage.X : 0f, OwnerPage.IsEmbeddedChild ? OwnerPage.Y : 0f, OwnerPage.Width, OwnerPage.Height)
                : null;
            if (GetDropdownRect(OpenMenuIndex, container).Contains(x, y))
                return true;
        }

        return false;
    }
}
