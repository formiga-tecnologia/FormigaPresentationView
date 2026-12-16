using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>Severidade visual do toast de notificação (<see cref="FormigaToast"/>).</summary>
public enum ToastType
{
    Info,
    Success,
    Warning,
    Error
}

/// <summary>Posição na tela onde o toast de notificação é exibido.</summary>
public enum ToastPosition
{
    TopRight,
    TopLeft,
    TopCenter,
    BottomRight,
    BottomLeft,
    BottomCenter
}

/// <summary>Opções de exibição de um toast de notificação via <c>api.ShowToast</c>.</summary>
public sealed class ToastOptions
{
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public ToastType Type { get; set; } = ToastType.Info;
    public ToastPosition Position { get; set; } = ToastPosition.TopRight;

    /// <summary>Tempo em segundos em que o toast permanece visível em tela antes de desaparecer em leve opacidade.</summary>
    public float DurationSeconds { get; set; } = 3.5f;

    /// <summary>Duração em segundos da animação suave de entrada.</summary>
    public float FadeInDurationSeconds { get; set; } = 0.18f;

    /// <summary>Duração em segundos da animação suave de saída em leve opacidade.</summary>
    public float FadeOutDurationSeconds { get; set; } = 0.65f;

    public float Width { get; set; } = 330f;
    public bool DismissOnClick { get; set; } = true;
    public bool ShowCloseButton { get; set; } = true;
    public bool ShowTimerBar { get; set; } = true;
    public FormigaColor? BackgroundColor { get; set; }
    public FormigaColor? AccentColor { get; set; }
    public FormigaColor? TextColor { get; set; }
    public Action? OnClosed { get; set; }
}

/// <summary>
/// Toast de notificação flutuante que permanece em tela por <see cref="DurationSeconds"/> segundos
/// e desaparece suavemente reduzindo sua opacidade (<see cref="CurrentOpacity"/>).
/// </summary>
public sealed class FormigaToast
{
    private bool _closedInvoked;

    public Guid Id { get; } = Guid.NewGuid();
    public string Title { get; }
    public string Message { get; }
    public ToastType Type { get; }
    public ToastPosition Position { get; }
    public float DurationSeconds { get; }
    public float FadeInDurationSeconds { get; }
    public float FadeOutDurationSeconds { get; }
    public float Width { get; }
    public bool DismissOnClick { get; }
    public bool ShowCloseButton { get; }
    public bool ShowTimerBar { get; }
    public FormigaColor? BackgroundColor { get; }
    public FormigaColor? AccentColor { get; }
    public FormigaColor? TextColor { get; }

    public float ElapsedSeconds { get; private set; }
    public float CurrentOpacity { get; private set; }
    public float SlideOffsetY { get; private set; }
    public bool IsFadingOut { get; private set; }
    public bool IsExpired { get; private set; }
    public bool IsDismissed { get; private set; }

    /// <summary>Progresso restante da barra de tempo (1.0 no início até 0.0 ao iniciar o fade-out).</summary>
    public float RemainingRatio =>
        DurationSeconds <= 0.01f ? 0f : Math.Clamp(1f - (ElapsedSeconds / DurationSeconds), 0f, 1f);

    /// <summary>Retângulo final em tela calculado durante a renderização/hit-test.</summary>
    public RectF Bounds { get; internal set; }

    /// <summary>Retângulo do botão de fechar ('×') do toast.</summary>
    public RectF CloseButtonRect { get; internal set; }

    public event Action? OnClosed;

    public FormigaToast(ToastOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        Title = options.Title ?? string.Empty;
        Message = options.Message ?? string.Empty;
        Type = options.Type;
        Position = options.Position;
        DurationSeconds = Math.Max(0.2f, options.DurationSeconds);
        FadeInDurationSeconds = Math.Clamp(options.FadeInDurationSeconds, 0f, 1.5f);
        FadeOutDurationSeconds = Math.Clamp(options.FadeOutDurationSeconds, 0.05f, 3f);
        Width = Math.Clamp(options.Width, 200f, 560f);
        DismissOnClick = options.DismissOnClick;
        ShowCloseButton = options.ShowCloseButton;
        ShowTimerBar = options.ShowTimerBar;
        BackgroundColor = options.BackgroundColor;
        AccentColor = options.AccentColor;
        TextColor = options.TextColor;

        if (options.OnClosed is not null)
            OnClosed += options.OnClosed;

        CurrentOpacity = FadeInDurationSeconds <= 0.001f ? 1f : 0f;
        SlideOffsetY = FadeInDurationSeconds <= 0.001f ? 0f : -10f;
    }

    /// <summary>Inicia imediatamente o desaparecimento suave em leve opacidade.</summary>
    public void Dismiss()
    {
        if (IsExpired || IsDismissed)
            return;

        IsDismissed = true;
        IsFadingOut = true;
        if (ElapsedSeconds < DurationSeconds)
            ElapsedSeconds = DurationSeconds;
    }

    /// <summary>Avança o ciclo de vida do toast (entrada → permanência por X segundos → saída em leve opacidade).</summary>
    internal bool Advance(float dt)
    {
        if (IsExpired)
            return false;

        ElapsedSeconds += Math.Max(0f, dt);

        if (ElapsedSeconds < FadeInDurationSeconds && !IsFadingOut)
        {
            float t = Math.Clamp(ElapsedSeconds / FadeInDurationSeconds, 0f, 1f);
            CurrentOpacity = t;
            SlideOffsetY = (1f - t) * -10f;
            return true;
        }

        if (ElapsedSeconds < DurationSeconds && !IsFadingOut)
        {
            CurrentOpacity = 1f;
            SlideOffsetY = 0f;
            return true;
        }

        IsFadingOut = true;
        float fadeElapsed = ElapsedSeconds - DurationSeconds;
        float fadeT = Math.Clamp(fadeElapsed / FadeOutDurationSeconds, 0f, 1f);
        // Curva suave de opacidade desaparecendo levemente até 0
        float eased = 1f - (fadeT * fadeT * (3f - 2f * fadeT));
        CurrentOpacity = Math.Clamp(eased, 0f, 1f);
        SlideOffsetY = -fadeT * 8f;

        if (fadeT >= 1f)
        {
            CurrentOpacity = 0f;
            IsExpired = true;
            if (!_closedInvoked)
            {
                _closedInvoked = true;
                OnClosed?.Invoke();
            }
        }

        return true;
    }

    internal float ComputeHeight()
    {
        bool hasTitle = !string.IsNullOrWhiteSpace(Title);
        int msgLines = Math.Clamp((Message.Length / 40) + 1 + Message.Count(c => c == '\n'), 1, 4);
        return (hasTitle ? 34f : 16f) + (msgLines * 18f) + (ShowTimerBar ? 8f : 4f);
    }
}
