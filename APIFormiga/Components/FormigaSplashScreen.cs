using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;

namespace FormigaPresentationView.APIFormiga.Components;

/// <summary>Opções de criação da tela de inicialização (<see cref="FormigaSplashScreen"/>).</summary>
public sealed class SplashScreenOptions
{
    public string Title { get; set; } = "Formiga Presentation View";
    public string Subtitle { get; set; } = "Inicializando aplicação...";
    public string VersionText { get; set; } = "v1.2.0";
    public string StatusText { get; set; } = "Carregando módulos...";
    public int Width { get; set; } = 500;
    public int Height { get; set; } = 300;

    /// <summary>Duração em segundos para concluir automaticamente quando <see cref="AutoAdvance"/> for verdadeiro.</summary>
    public float DurationSeconds { get; set; } = 2.2f;

    /// <summary>Quando verdadeiro, a barra de progresso avança automaticamente até 100% e fecha o SplashScreen.</summary>
    public bool AutoAdvance { get; set; } = true;

    /// <summary>Fecha o SplashScreen automaticamente assim que o progresso atingir 100%.</summary>
    public bool AutoCloseOnComplete { get; set; } = true;

    public bool ShowProgressBar { get; set; } = true;
    public string? LogoPath { get; set; }
    public byte[]? LogoBytes { get; set; }
    public FormigaColor? BackgroundColor { get; set; }
    public FormigaColor? BackgroundGradientEnd { get; set; }
    public FormigaColor? AccentColor { get; set; }
    public FormigaColor? TextColor { get; set; }

    /// <summary>Fábrica opcional que cria a página principal assim que o SplashScreen concluir.</summary>
    public Func<FormigaPage>? MainPageFactory { get; set; }

    /// <summary>Callback opcional executado quando o SplashScreen concluir e encerrar.</summary>
    public Action? OnCompleted { get; set; }
}

/// <summary>
/// Tela de inicialização (SplashScreen) sem bordas do sistema operacional, com título, subtítulo,
/// logotipo opcional, mensagem de status e barra de progresso integrada (automática ou manual).
/// </summary>
public sealed class FormigaSplashScreen
{
    private readonly Action<FormigaSplashScreen> _completeHandler;
    private bool _completed;

    public FormigaPage Page { get; }
    public FormigaProgressBar ProgressBar { get; }
    public FormigaText TitleLabel { get; }
    public FormigaText SubtitleLabel { get; }
    public FormigaText StatusLabel { get; }
    public FormigaImage? LogoImage { get; }
    public bool AutoCloseOnComplete { get; }
    public Func<FormigaPage>? MainPageFactory { get; }
    public float DurationSeconds { get; }

    public float Progress => ProgressBar.Percentage;
    public bool IsCompleted => _completed;
    public bool IsClosed => Page.IsClosed;

    public event Action? OnCompleted;

    internal FormigaSplashScreen(
        FormigaPage page,
        FormigaProgressBar progressBar,
        FormigaText titleLabel,
        FormigaText subtitleLabel,
        FormigaText statusLabel,
        FormigaImage? logoImage,
        SplashScreenOptions options,
        Action<FormigaSplashScreen> completeHandler)
    {
        Page = page;
        ProgressBar = progressBar;
        TitleLabel = titleLabel;
        SubtitleLabel = subtitleLabel;
        StatusLabel = statusLabel;
        LogoImage = logoImage;
        AutoCloseOnComplete = options.AutoCloseOnComplete;
        MainPageFactory = options.MainPageFactory;
        DurationSeconds = Math.Max(0.2f, options.DurationSeconds);
        _completeHandler = completeHandler;

        if (options.OnCompleted is not null)
            OnCompleted += options.OnCompleted;

        ProgressBar.OnCompleted += () =>
        {
            if (AutoCloseOnComplete)
                Complete();
        };
    }

    /// <summary>Atualiza manualmente o percentual de progresso (0..100) e opcionalmente a mensagem de status.</summary>
    public void SetProgress(float percent, string? statusMessage = null)
    {
        if (!string.IsNullOrWhiteSpace(statusMessage) && !StatusLabel.IsDisposed)
            StatusLabel.Text = statusMessage;

        if (!ProgressBar.IsDisposed)
        {
            ProgressBar.Mode = ProgressBarMode.Determinate;
            ProgressBar.SetPercentage(percent, immediate: false);
        }
    }

    /// <summary>Atualiza somente o texto de status exibido acima da barra de progresso.</summary>
    public void SetStatus(string statusMessage)
    {
        if (!StatusLabel.IsDisposed)
            StatusLabel.Text = statusMessage ?? string.Empty;
    }

    /// <summary>Finaliza o SplashScreen, fecha sua janela e libera a exibição da tela principal.</summary>
    public void Complete()
    {
        if (_completed)
            return;

        _completed = true;
        _completeHandler(this);
        OnCompleted?.Invoke();
    }
}
