using FormigaPresentationView.APIFormiga.Events;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>
/// Classe base abstrata de todos os componentes visuais do framework Formiga.
/// Gerencia identidade, layout cartesiano, estilo, estado de interação, eventos e ciclo de vida.
/// </summary>
public abstract class FormigaView : IDisposable
{
    private bool _isVisible = true;
    private bool _isEnabled = true;
    private bool _isHovered;
    private bool _isFocused;
    private bool _isPressed;
    private float _opacity = 1f;
    private float _scale = 1f;
    private float _rotationDegrees;
    private float _renderOffsetX;
    private float _renderOffsetY;
    private bool _isDragOver;
    private bool _isFileDragOver;
    private ViewStyle? _style;

    /// <summary>Identificador único do componente.</summary>
    public Guid Id { get; } = Guid.NewGuid();

    /// <summary>Nome opcional do componente para depuração ou busca.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Página (janela) proprietária deste componente.</summary>
    public FormigaPage? OwnerPage { get; internal set; }

    /// <summary>Painel pai quando este componente está contido em um <see cref="FormigaPanel"/>.</summary>
    public FormigaPanel? ParentPanel { get; internal set; }

    /// <summary>Menu de contexto opcional exibido ao clicar com o botão direito sobre este componente.</summary>
    public FormigaContextMenu? ContextMenu { get; set; }

    /// <summary>Configuração de posicionamento cartesiano, alinhamento, margens e responsividade.</summary>
    public LayoutConfig Layout { get; } = new();

    /// <summary>Retângulo final calculado pelo motor de layout em coordenadas relativas à área útil da página.</summary>
    public RectF Bounds { get; internal set; }

    /// <summary>Sobrescrita de estilo aplicada via ThemeView (opcional).</summary>
    public ViewStyle? Style
    {
        get => _style;
        set
        {
            _style = value;
            Invalidate();
        }
    }

    /// <summary>Controla visibilidade do componente em tempo de execução.</summary>
    public bool IsVisible
    {
        get => _isVisible;
        set
        {
            if (_isVisible == value) return;
            _isVisible = value;
            Invalidate();
        }
    }

    /// <summary>Controla se o componente aceita interações do usuário.</summary>
    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            if (_isEnabled == value) return;
            _isEnabled = value;
            Invalidate();
        }
    }

    /// <summary>Indica se o componente pode receber foco de teclado/mouse.</summary>
    public virtual bool CanFocus => false;

    /// <summary>Indica se o ponteiro do mouse está sobre o componente.</summary>
    public bool IsHovered
    {
        get => _isHovered;
        internal set
        {
            if (_isHovered == value) return;
            _isHovered = value;
            Invalidate();
        }
    }

    /// <summary>Indica se o componente possui foco atualmente.</summary>
    public bool IsFocused
    {
        get => _isFocused;
        internal set
        {
            if (_isFocused == value) return;
            _isFocused = value;
            Invalidate();
        }
    }

    /// <summary>Indica se o componente está sendo pressionado.</summary>
    public bool IsPressed
    {
        get => _isPressed;
        internal set
        {
            if (_isPressed == value) return;
            _isPressed = value;
            Invalidate();
        }
    }

    /// <summary>Progresso suave da animação de hover (0..1).</summary>
    public float HoverProgress { get; internal set; }

    /// <summary>Progresso suave da animação de clique/pressão (0..1).</summary>
    public float PressProgress { get; internal set; }

    /// <summary>
    /// Opacidade do componente (0.0 = totalmente transparente, 1.0 = totalmente opaco).
    /// Pode ser configurada via opções do componente, diretamente por esta propriedade ou via <see cref="ViewStyle.Opacity"/>.
    /// </summary>
    public float Opacity
    {
        get => _opacity;
        set
        {
            float clamped = Math.Clamp(value, 0f, 1f);
            if (MathF.Abs(_opacity - clamped) < 0.0001f) return;
            _opacity = clamped;
            Invalidate();
        }
    }

    /// <summary>Fator de escala visual ao redor do centro do componente (1.0 = tamanho normal). Usado por animações.</summary>
    public float Scale
    {
        get => _scale;
        set
        {
            float clamped = Math.Clamp(value, 0.05f, 10f);
            if (MathF.Abs(_scale - clamped) < 0.0001f) return;
            _scale = clamped;
            Invalidate();
        }
    }

    /// <summary>Ângulo de rotação visual em graus ao redor do centro do componente.</summary>
    public float RotationDegrees
    {
        get => _rotationDegrees;
        set
        {
            if (MathF.Abs(_rotationDegrees - value) < 0.0001f) return;
            _rotationDegrees = value;
            Invalidate();
        }
    }

    /// <summary>Deslocamento visual horizontal em pixels lógicos (não altera <see cref="LayoutConfig.X"/>). Ideal para animações.</summary>
    public float RenderOffsetX
    {
        get => _renderOffsetX;
        set
        {
            if (MathF.Abs(_renderOffsetX - value) < 0.0001f) return;
            _renderOffsetX = value;
            Invalidate();
        }
    }

    /// <summary>Deslocamento visual vertical em pixels lógicos (não altera <see cref="LayoutConfig.Y"/>). Ideal para animações.</summary>
    public float RenderOffsetY
    {
        get => _renderOffsetY;
        set
        {
            if (MathF.Abs(_renderOffsetY - value) < 0.0001f) return;
            _renderOffsetY = value;
            Invalidate();
        }
    }

    /// <summary>Permite que este componente seja arrastado em interações de Drag and Drop.</summary>
    public bool IsDraggable { get; set; }

    /// <summary>Dados opcionais transportados quando este componente é arrastado.</summary>
    public object? DragData { get; set; }

    /// <summary>Indica se este componente aceita soltar (Drop) outros componentes ou cards arrastados.</summary>
    public bool AllowDrop { get; set; }

    /// <summary>Indica se um item arrastado está atualmente sobre este componente.</summary>
    public bool IsDragOver
    {
        get => _isDragOver;
        internal set
        {
            if (_isDragOver == value) return;
            _isDragOver = value;
            Invalidate();
        }
    }

    /// <summary>Indica se este componente aceita arquivos arrastados do sistema operacional (PC).</summary>
    public bool AcceptFileDrop { get; set; }

    /// <summary>Extensões permitidas para Drag and Drop de arquivos (ex.: <c>[".txt", ".md"]</c>). Nulo/vazio aceita qualquer arquivo.</summary>
    public IReadOnlyList<string>? AcceptedFileExtensions { get; set; }

    /// <summary>Indica se arquivos do sistema operacional estão sendo arrastados sobre este componente.</summary>
    public bool IsFileDragOver
    {
        get => _isFileDragOver;
        internal set
        {
            if (_isFileDragOver == value) return;
            _isFileDragOver = value;
            Invalidate();
        }
    }

    /// <summary>Calcula a opacidade efetiva combinando <see cref="Opacity"/> e <see cref="ViewStyle.Opacity"/>.</summary>
    public float GetEffectiveOpacity(ViewStyle? resolvedStyle = null)
    {
        float styleOpacity = resolvedStyle?.Opacity ?? Style?.Opacity ?? 1f;
        return Math.Clamp(_opacity * Math.Clamp(styleOpacity, 0f, 1f), 0f, 1f);
    }

    /// <summary>Indica se o componente já foi removido/descartado.</summary>
    public bool IsDisposed { get; private set; }

    // Eventos diretos de conveniência além do EventManager
    public event Action<ViewEventArgs>? OnClick;
    public event Action<ViewEventArgs>? OnRightClick;
    public event Action<ViewEventArgs>? OnHover;
    public event Action<ViewEventArgs>? OnHoverExit;
    public event Action<ViewEventArgs>? OnFocus;
    public event Action<ViewEventArgs>? OnBlur;
    public event Action<ViewEventArgs>? OnValueChanged;
    public event Action<ViewEventArgs>? OnDragStart;
    public event Action<ViewEventArgs>? OnDragOver;
    public event Action<ViewEventArgs>? OnDrop;
    public event Action<ViewEventArgs>? OnDragEnd;
    public event Action<ViewEventArgs>? OnFileDrop;
    public event Action<ViewEventArgs>? OnFileDragOver;

    /// <summary>Permite que o componente informe um tamanho natural quando AutoSize estiver ativo.</summary>
    public virtual SizeF? MeasureContent(FormigaTheme theme) => null;

    /// <summary>Testa se um ponto (em coordenadas da área útil da página) atinge este componente.</summary>
    public virtual bool HitTest(float x, float y) =>
        !IsDisposed && IsVisible && Bounds.Contains(x, y);

    /// <summary>Notifica a página proprietária para recalcular layout e redesenhar em tempo de execução.</summary>
    public void Invalidate()
    {
        if (!IsDisposed)
            OwnerPage?.MarkDirty();
    }

    internal void RaiseDirectEvent(ViewEventArgs args)
    {
        if (IsDisposed || !IsEnabled || !IsVisible)
            return;

        switch (args.EventType)
        {
            case ViewEventType.OnClick:
                OnClick?.Invoke(args);
                break;
            case ViewEventType.OnRightClick:
                OnRightClick?.Invoke(args);
                break;
            case ViewEventType.OnHover:
                OnHover?.Invoke(args);
                break;
            case ViewEventType.OnHoverExit:
                OnHoverExit?.Invoke(args);
                break;
            case ViewEventType.OnFocus:
                OnFocus?.Invoke(args);
                break;
            case ViewEventType.OnBlur:
                OnBlur?.Invoke(args);
                break;
            case ViewEventType.OnValueChanged:
                OnValueChanged?.Invoke(args);
                break;
            case ViewEventType.OnDragStart:
                OnDragStart?.Invoke(args);
                break;
            case ViewEventType.OnDragOver:
                OnDragOver?.Invoke(args);
                break;
            case ViewEventType.OnDrop:
                OnDrop?.Invoke(args);
                break;
            case ViewEventType.OnDragEnd:
                OnDragEnd?.Invoke(args);
                break;
            case ViewEventType.OnFileDrop:
                OnFileDrop?.Invoke(args);
                break;
            case ViewEventType.OnFileDragOver:
                OnFileDragOver?.Invoke(args);
                break;
        }
    }

    /// <summary>Libera todos os handlers e marca o componente como descartado.</summary>
    public virtual void Dispose()
    {
        if (IsDisposed)
            return;

        IsDisposed = true;
        OnClick = null;
        OnRightClick = null;
        OnHover = null;
        OnHoverExit = null;
        OnFocus = null;
        OnBlur = null;
        OnValueChanged = null;
        OnDragStart = null;
        OnDragOver = null;
        OnDrop = null;
        OnDragEnd = null;
        OnFileDrop = null;
        OnFileDragOver = null;
        ContextMenu = null;
        ParentPanel = null;
        OwnerPage = null;
        GC.SuppressFinalize(this);
    }
}
