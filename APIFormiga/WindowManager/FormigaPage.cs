using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Events;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.WindowManager;

/// <summary>
/// Representa uma janela (principal ou secundária) no framework Formiga.
/// Suporta atualização reativa em tempo de execução, hierarquia pai/filho e
/// operação tanto embarcada dentro da janela pai (padrão) quanto independente (Outside = true).
/// </summary>
public sealed class FormigaPage : IDisposable
{
    private readonly List<FormigaView> _views = new();
    private readonly List<FormigaPage> _childPages = new();
    private readonly List<FormigaToast> _activeToasts = new();
    private string _title;
    private float _x;
    private float _y;
    private int _width;
    private int _height;
    private bool _resizable;
    private bool _hideStandartMenu;
    private WindowDisplayMode _displayMode;
    private FormigaColor? _backgroundColor;
    private ViewStyle? _style;

    // Retângulo salvo antes de maximizar (para restauração em janelas internas)
    internal RectF? RestoreBounds { get; set; }

    /// <summary>Identificador único da página.</summary>
    public Guid Id { get; } = Guid.NewGuid();

    /// <summary>Indica se esta é a janela principal da aplicação.</summary>
    public bool IsMainWindow { get; internal set; }

    /// <summary>Indica se esta janela pertence às ferramentas de desenvolvimento (DevMode).</summary>
    public bool IsDevToolWindow { get; internal set; }

    /// <summary>Indica se esta janela é uma tela de inicialização (SplashScreen).</summary>
    public bool IsSplashScreen { get; internal set; }

    /// <summary>Quando verdadeiro, janelas secundárias rodam como janela nativa independente fora da janela pai.</summary>
    public bool Outside { get; }

    /// <summary>Indica se a janela pode ser redimensionada (atualiza em tempo de execução).</summary>
    public bool Resizable
    {
        get => _resizable;
        set
        {
            if (_resizable == value) return;
            _resizable = value;
            ResizableChanged?.Invoke(this);
            MarkDirty();
        }
    }

    /// <summary>Alias para <see cref="Resizable"/> (flag <c>resize</c>).</summary>
    public bool Resize
    {
        get => Resizable;
        set => Resizable = value;
    }

    /// <summary>
    /// Quando verdadeiro em janelas nativas, oculta a barra de título padrão do sistema operacional
    /// e integra os controles Minimizar, Maximizar/Restaurar e Fechar + arraste da janela na barra de menu superior.
    /// Atualiza imediatamente em tempo de execução.
    /// </summary>
    public bool HideStandartMenu
    {
        get => _hideStandartMenu;
        set
        {
            if (_hideStandartMenu == value) return;
            _hideStandartMenu = value;
            HideStandartMenuChanged?.Invoke(this);
            MarkDirty();
        }
    }

    /// <summary>Largura mínima ao redimensionar a janela.</summary>
    public int MinWidth { get; set; } = 220;

    /// <summary>Altura mínima ao redimensionar a janela.</summary>
    public int MinHeight { get; set; } = 140;

    /// <summary>Escurece levemente o fundo da janela pai quando aberta como janela interna.</summary>
    public bool DimParentBackdrop { get; set; }

    /// <summary>Janela pai (nula para a janela principal).</summary>
    public FormigaPage? Parent { get; internal set; }

    /// <summary>Indica se esta página é renderizada dentro da janela pai (child page com Outside = false).</summary>
    public bool IsEmbeddedChild => !IsMainWindow && !Outside && Parent is not null;

    /// <summary>Indica se esta página possui sua própria janela nativa SDL3.</summary>
    public bool IsNativeWindow => IsMainWindow || Outside;

    /// <summary>Título da janela (atualiza imediatamente em tempo de execução).</summary>
    public string Title
    {
        get => _title;
        set
        {
            if (_title == value) return;
            _title = value ?? string.Empty;
            TitleChanged?.Invoke(this);
            MarkDirty();
        }
    }

    /// <summary>Posição X (para janelas internas, em coordenadas relativas à janela pai).</summary>
    public float X
    {
        get => _x;
        set
        {
            if (MathF.Abs(_x - value) < 0.01f) return;
            _x = value;
            MarkDirty();
        }
    }

    /// <summary>Posição Y (para janelas internas, em coordenadas relativas à janela pai).</summary>
    public float Y
    {
        get => _y;
        set
        {
            if (MathF.Abs(_y - value) < 0.01f) return;
            _y = value;
            MarkDirty();
        }
    }

    /// <summary>Largura atual da janela em pixels lógicos.</summary>
    public int Width
    {
        get => _width;
        set
        {
            int clamped = Math.Max(180, value);
            if (_width == clamped) return;
            _width = clamped;
            NeedsLayout = true;
            SizeChanged?.Invoke(this);
            MarkDirty();
        }
    }

    /// <summary>Altura atual da janela em pixels lógicos.</summary>
    public int Height
    {
        get => _height;
        set
        {
            int clamped = Math.Max(90, value);
            if (_height == clamped) return;
            _height = clamped;
            NeedsLayout = true;
            SizeChanged?.Invoke(this);
            MarkDirty();
        }
    }

    /// <summary>Modo de exibição atual (Normal, Maximized ou Minimized).</summary>
    public WindowDisplayMode DisplayMode
    {
        get => _displayMode;
        set
        {
            if (_displayMode == value) return;
            _displayMode = value;
            NeedsLayout = true;
            DisplayModeChanged?.Invoke(this);
            MarkDirty();
        }
    }

    /// <summary>Cor de fundo personalizada (nula = usa cor do tema).</summary>
    public FormigaColor? BackgroundColor
    {
        get => _backgroundColor;
        set
        {
            _backgroundColor = value;
            MarkDirty();
        }
    }

    /// <summary>Sobrescrita de estilo aplicada à página.</summary>
    public ViewStyle? Style
    {
        get => _style;
        set
        {
            _style = value;
            MarkDirty();
        }
    }

    /// <summary>Progresso da animação de abertura/transição da janela (0..1).</summary>
    public float TransitionProgress { get; internal set; } = 1f;

    /// <summary>Indica se a janela foi encerrada.</summary>
    public bool IsClosed { get; private set; }

    /// <summary>Indica se precisa redesenhar o quadro atual.</summary>
    public bool IsDirty { get; internal set; } = true;

    /// <summary>Indica se os componentes precisam ter o layout recalculado.</summary>
    public bool NeedsLayout { get; internal set; } = true;

    /// <summary>Lista somente leitura dos componentes visuais desta janela.</summary>
    public IReadOnlyList<FormigaView> Views => _views;

    /// <summary>Lista somente leitura das janelas filhas criadas a partir desta janela.</summary>
    public IReadOnlyList<FormigaPage> ChildPages => _childPages;

    /// <summary>Menu de contexto padrão exibido ao clicar com o botão direito nesta página.</summary>
    public FormigaContextMenu? ContextMenu { get; set; }

    /// <summary>Menu de contexto atualmente aberto sobre esta janela raiz (se houver).</summary>
    public FormigaContextMenu? ActiveContextMenu { get; internal set; }

    /// <summary>Notificações toast atualmente ativas sobre esta janela.</summary>
    public IReadOnlyList<FormigaToast> ActiveToasts => _activeToasts;

    /// <summary>Indica se arquivos do sistema operacional estão sendo arrastados sobre esta janela.</summary>
    public bool IsFileDragHovering { get; internal set; }

    /// <summary>Evento disparado quando a janela é fechada.</summary>
    public event Action<FormigaPage>? Closed;

    /// <summary>Evento disparado após o recálculo responsivo de layout desta janela.</summary>
    public event Action<FormigaPage>? LayoutRecalculated;

    /// <summary>Evento disparado quando arquivos do computador são soltos (Drag and Drop) sobre esta página.</summary>
    public event Action<FileDropEventArgs>? OnFileDrop;

    internal event Action<FormigaPage>? TitleChanged;
    internal event Action<FormigaPage>? SizeChanged;
    internal event Action<FormigaPage>? ResizableChanged;
    internal event Action<FormigaPage>? DisplayModeChanged;
    internal event Action<FormigaPage>? HideStandartMenuChanged;
    internal event Action<FormigaPage>? MinimizeRequested;
    internal event Action<FormigaPage>? Invalidated;

    public FormigaPage(PageOptions options, bool isMainWindow, bool defaultHideStandartMenu = false)
    {
        ArgumentNullException.ThrowIfNull(options);

        IsMainWindow = isMainWindow;
        IsDevToolWindow = options.IsDevToolWindow;
        IsSplashScreen = options.IsSplashScreen;
        Outside = options.Outside;
        _resizable = options.Resizable;
        _hideStandartMenu = options.HideStandartMenu ?? (!options.IsDevToolWindow && defaultHideStandartMenu);
        MinWidth = Math.Max(180, options.MinWidth);
        MinHeight = Math.Max(90, options.MinHeight);
        DimParentBackdrop = options.DimParentBackdrop;
        Parent = isMainWindow ? null : options.Parent;
        _title = options.Title;
        _width = Math.Max(180, options.Width);
        _height = Math.Max(90, options.Height);
        _displayMode = options.DisplayMode;
        _backgroundColor = options.BackgroundColor;
        _style = options.Style;
        _x = options.X ?? 0f;
        _y = options.Y ?? 0f;

        // Janelas secundárias internas iniciam em 0 para animação suave de entrada
        TransitionProgress = IsEmbeddedChild ? 0f : 1f;
    }

    /// <summary>Retângulo externo da janela interna em coordenadas do pai.</summary>
    public RectF GetOuterBounds(float titleBarHeight)
    {
        float effectiveHeight = DisplayMode == WindowDisplayMode.Minimized ? titleBarHeight : Height;
        return new RectF(X, Y, Width, effectiveHeight);
    }

    /// <summary>Retângulo da barra de título da janela interna em coordenadas do pai.</summary>
    public RectF GetTitleBarRect(float titleBarHeight) =>
        new(X, Y, Width, titleBarHeight);

    /// <summary>Área útil onde os componentes são posicionados.</summary>
    public RectF GetClientRect(float titleBarHeight)
    {
        if (IsEmbeddedChild)
        {
            if (DisplayMode == WindowDisplayMode.Minimized)
                return new RectF(X, Y + titleBarHeight, Width, 0);

            return new RectF(X, Y + titleBarHeight, Width, Math.Max(0f, Height - titleBarHeight));
        }

        return new RectF(0f, 0f, Width, Height);
    }

    /// <summary>Adiciona um componente à página e agenda recálculo de layout e renderização.</summary>
    public void AddView(FormigaView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (IsClosed || view.IsDisposed)
            return;

        if (!_views.Contains(view))
        {
            if (view is FormigaPanel panel)
                panel.SyncOwnerPage(this);
            else if (view is FormigaSideBar sideBar)
                sideBar.SyncOwnerPage(this);
            else if (view is FormigaTabGroup tabGroup)
                tabGroup.SyncOwnerPage(this);
            else
                view.OwnerPage = this;

            _views.Add(view);
            NeedsLayout = true;
            MarkDirty();
        }
    }

    /// <summary>Enumera todos os componentes da página, incluindo filhos dentro de painéis, barras laterais e guias.</summary>
    public IEnumerable<FormigaView> EnumerateAllViews()
    {
        foreach (FormigaView view in _views)
        {
            if (view.IsDisposed) continue;
            foreach (FormigaView item in EnumerateViewTree(view))
                yield return item;
        }
    }

    private static IEnumerable<FormigaView> EnumerateViewTree(FormigaView view)
    {
        yield return view;

        if (view is FormigaPanel panel)
        {
            foreach (FormigaView child in panel.Children)
            {
                if (child.IsDisposed) continue;
                foreach (FormigaView desc in EnumerateViewTree(child))
                    yield return desc;
            }
        }
        else if (view is FormigaSideBar sideBar)
        {
            foreach (FormigaView child in sideBar.Children)
            {
                if (child.IsDisposed) continue;
                foreach (FormigaView desc in EnumerateViewTree(child))
                    yield return desc;
            }
        }
        else if (view is FormigaTabGroup tabGroup)
        {
            foreach (TabPageItem tab in tabGroup.Tabs)
            {
                if (tab.ContentPanel.IsDisposed) continue;
                foreach (FormigaView desc in EnumerateViewTree(tab.ContentPanel))
                    yield return desc;
            }
        }
    }

    /// <summary>Remove um componente da página.</summary>
    public bool RemoveView(FormigaView view)
    {
        if (_views.Remove(view))
        {
            NeedsLayout = true;
            MarkDirty();
            return true;
        }

        return false;
    }

    internal void RegisterChild(FormigaPage child)
    {
        if (!_childPages.Contains(child))
        {
            _childPages.Add(child);
            MarkDirty();
        }
    }

    internal void UnregisterChild(FormigaPage child)
    {
        if (_childPages.Remove(child))
            MarkDirty();
    }

    /// <summary>Move uma janela interna para a frente (topo do Z-order) dentro do pai.</summary>
    internal void BringChildToFront(FormigaPage child)
    {
        if (_childPages.Remove(child))
        {
            _childPages.Add(child);
            MarkDirty();
        }
    }

    /// <summary>Atualiza dimensões vindas do sistema operacional sem disparar loop de redimensionamento.</summary>
    internal void SyncNativeSize(int width, int height)
    {
        int w = Math.Max(180, width);
        int h = Math.Max(90, height);
        if (_width == w && _height == h) return;

        _width = w;
        _height = h;
        NeedsLayout = true;
        MarkDirty();
    }

    /// <summary>Sincroniza o estado de exibição (Normal/Maximized/Minimized) vindo do sistema operacional sem loop.</summary>
    internal void SyncNativeDisplayMode(WindowDisplayMode mode)
    {
        if (_displayMode == mode) return;
        _displayMode = mode;
        NeedsLayout = true;
        MarkDirty();
    }

    /// <summary>Solicita minimização da janela nativa mesmo que o estado interno já esteja marcado como Minimized.</summary>
    internal void RequestNativeMinimize()
    {
        if (_displayMode != WindowDisplayMode.Minimized)
        {
            DisplayMode = WindowDisplayMode.Minimized;
        }
        else
        {
            MinimizeRequested?.Invoke(this);
            MarkDirty();
        }
    }

    /// <summary>Marca a janela (e seu ancestral nativo, se interna) para redesenho imediato.</summary>
    public void MarkDirty()
    {
        if (IsClosed) return;
        IsDirty = true;
        Invalidated?.Invoke(this);
        if (IsEmbeddedChild)
            Parent?.MarkDirty();
    }

    /// <summary>Obtém a janela nativa raiz que hospeda esta página.</summary>
    public FormigaPage GetRootNativePage()
    {
        FormigaPage current = this;
        while (current.IsEmbeddedChild && current.Parent is not null)
            current = current.Parent;
        return current;
    }

    /// <summary>Adiciona uma notificação toast à janela raiz que hospeda esta página.</summary>
    public void AddToast(FormigaToast toast)
    {
        ArgumentNullException.ThrowIfNull(toast);
        if (IsClosed) return;
        FormigaPage host = GetRootNativePage();
        if (!host._activeToasts.Contains(toast))
        {
            host._activeToasts.Add(toast);
            host.MarkDirty();
        }
    }

    /// <summary>Remove uma notificação toast da janela.</summary>
    public bool RemoveToast(FormigaToast toast)
    {
        FormigaPage host = GetRootNativePage();
        bool removed = host._activeToasts.Remove(toast);
        if (removed) host.MarkDirty();
        return removed;
    }

    /// <summary>Avança o temporizador e o fade-out em opacidade de todos os toasts ativos nesta página.</summary>
    internal bool AdvanceToasts(float dt)
    {
        if (_activeToasts.Count == 0)
            return false;

        bool changed = false;
        for (int i = _activeToasts.Count - 1; i >= 0; i--)
        {
            FormigaToast toast = _activeToasts[i];
            if (toast.Advance(dt))
                changed = true;
            if (toast.IsExpired)
            {
                _activeToasts.RemoveAt(i);
                changed = true;
            }
        }

        if (changed)
            MarkDirty();
        return changed;
    }

    internal void RaiseFileDrop(FileDropEventArgs args)
    {
        if (!IsClosed)
            OnFileDrop?.Invoke(args);
    }

    internal void RaiseLayoutRecalculated() => LayoutRecalculated?.Invoke(this);

    /// <summary>Marca a página como fechada e libera seus componentes.</summary>
    public void Dispose()
    {
        if (IsClosed)
            return;

        IsClosed = true;
        ActiveContextMenu?.Hide();
        ActiveContextMenu = null;
        ContextMenu = null;
        _activeToasts.Clear();

        foreach (FormigaView view in _views.ToArray())
            view.Dispose();
        _views.Clear();

        Closed?.Invoke(this);
        Closed = null;
        LayoutRecalculated = null;
        OnFileDrop = null;
        TitleChanged = null;
        SizeChanged = null;
        ResizableChanged = null;
        DisplayModeChanged = null;
        HideStandartMenuChanged = null;
        MinimizeRequested = null;
        Invalidated = null;
        GC.SuppressFinalize(this);
    }
}
