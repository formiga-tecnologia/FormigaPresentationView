using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>Opções de criação do menu de contexto (botão direito do mouse).</summary>
public sealed class ContextMenuOptions
{
    public List<MenuOption> Items { get; set; } = new();
    public float MinWidth { get; set; } = 195f;
    public float ItemHeight { get; set; } = 30f;
    public float? CornerRadius { get; set; }
    public FormigaColor? BackgroundColor { get; set; }
    public FormigaColor? TextColor { get; set; }
    public FormigaColor? HoverColor { get; set; }
    public FormigaColor? BorderColor { get; set; }
}

/// <summary>
/// Menu de contexto flutuante exibido ao clicar com o botão direito do mouse
/// sobre uma página ou componente específico.
/// </summary>
public sealed class FormigaContextMenu
{
    private readonly List<MenuOption> _items = new();

    public const float SeparatorHeight = 10f;
    public const float PaddingY = 6f;

    public IList<MenuOption> Items => _items;
    public float MinWidth { get; set; } = 195f;
    public float ItemHeight { get; set; } = 30f;
    public float? CornerRadius { get; set; }
    public FormigaColor? BackgroundColor { get; set; }
    public FormigaColor? TextColor { get; set; }
    public FormigaColor? HoverColor { get; set; }
    public FormigaColor? BorderColor { get; set; }

    /// <summary>Indica se o menu de contexto está atualmente aberto na tela.</summary>
    public bool IsOpen { get; internal set; }

    /// <summary>Posição solicitada de abertura (coordenadas lógicas da página raiz).</summary>
    public PointF Position { get; internal set; }

    /// <summary>Retângulo final ajustado dentro dos limites da janela.</summary>
    public RectF Bounds { get; internal set; }

    /// <summary>Índice da opção atualmente destacada pelo mouse.</summary>
    public int HoveredItemIndex { get; internal set; } = -1;

    /// <summary>Página na qual o menu foi aberto.</summary>
    public FormigaPage? OwnerPage { get; internal set; }

    /// <summary>Componente alvo sobre o qual o usuário clicou com o botão direito (se houver).</summary>
    public FormigaView? TargetView { get; internal set; }

    public FormigaContextMenu(ContextMenuOptions? options = null)
    {
        if (options is null)
            return;

        MinWidth = Math.Max(130f, options.MinWidth);
        ItemHeight = Math.Max(24f, options.ItemHeight);
        CornerRadius = options.CornerRadius;
        BackgroundColor = options.BackgroundColor;
        TextColor = options.TextColor;
        HoverColor = options.HoverColor;
        BorderColor = options.BorderColor;

        if (options.Items is not null)
            _items.AddRange(options.Items);
    }

    /// <summary>Adiciona uma opção ao menu de contexto.</summary>
    public void AddOption(MenuOption option)
    {
        ArgumentNullException.ThrowIfNull(option);
        _items.Add(option);
    }

    /// <summary>Abre o menu de contexto na coordenada informada, garantindo contenção na janela.</summary>
    public void Show(FormigaPage rootPage, float x, float y, FormigaView? targetView = null)
    {
        ArgumentNullException.ThrowIfNull(rootPage);
        if (_items.Count == 0)
            return;

        OwnerPage = rootPage;
        TargetView = targetView;
        Position = new PointF(x, y);
        HoveredItemIndex = -1;
        IsOpen = true;
        Bounds = ComputeBounds(rootPage.Width, rootPage.Height);
        rootPage.ActiveContextMenu = this;
        rootPage.MarkDirty();
    }

    /// <summary>Fecha o menu de contexto.</summary>
    public void Hide()
    {
        if (!IsOpen)
            return;

        IsOpen = false;
        HoveredItemIndex = -1;
        FormigaPage? page = OwnerPage;
        if (page is not null && ReferenceEquals(page.ActiveContextMenu, this))
            page.ActiveContextMenu = null;
        page?.MarkDirty();
    }

    /// <summary>Calcula o retângulo do menu ajustado para não sair fora da janela.</summary>
    public RectF ComputeBounds(float containerWidth, float containerHeight)
    {
        float width = MinWidth;
        float height = PaddingY * 2f;

        foreach (MenuOption item in _items)
        {
            if (item.IsSeparator)
            {
                height += SeparatorHeight;
            }
            else
            {
                height += ItemHeight;
                float est = 38f + item.Text.Length * 7.6f + (string.IsNullOrEmpty(item.Shortcut) ? 0f : item.Shortcut.Length * 7f + 24f);
                if (est > width)
                    width = est;
            }
        }

        float x = Position.X;
        float y = Position.Y;

        if (containerWidth > 0f && x + width > containerWidth - 6f)
            x = Math.Max(6f, containerWidth - width - 6f);
        if (containerHeight > 0f && y + height > containerHeight - 6f)
            y = Math.Max(6f, containerHeight - height - 6f);

        return new RectF(x, y, width, height);
    }

    /// <summary>Retângulo de um item específico dentro do menu aberto.</summary>
    public RectF GetItemRect(int index)
    {
        if (index < 0 || index >= _items.Count)
            return new RectF(0, 0, 0, 0);

        float y = Bounds.Y + PaddingY;
        for (int i = 0; i < _items.Count; i++)
        {
            float h = _items[i].IsSeparator ? SeparatorHeight : ItemHeight;
            if (i == index)
                return new RectF(Bounds.X + 4f, y, Bounds.Width - 8f, h);
            y += h;
        }

        return new RectF(0, 0, 0, 0);
    }

    /// <summary>Retorna o índice da opção clicável sob (x, y), ou -1.</summary>
    public int HitTestItem(float x, float y)
    {
        if (!IsOpen || !Bounds.Contains(x, y))
            return -1;

        for (int i = 0; i < _items.Count; i++)
        {
            if (!_items[i].IsSeparator && GetItemRect(i).Contains(x, y))
                return i;
        }

        return -1;
    }
}
