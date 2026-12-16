using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.WindowManager;

/// <summary>
/// Configurações de criação de uma página/janela via <c>CreatePage</c>.
/// </summary>
public sealed class PageOptions
{
    /// <summary>Título exibido na barra de título da janela.</summary>
    public string Title { get; set; } = "Formiga Window";

    /// <summary>Largura inicial da janela em pixels lógicos.</summary>
    public int Width { get; set; } = 800;

    /// <summary>Altura inicial da janela em pixels lógicos.</summary>
    public int Height { get; set; } = 540;

    /// <summary>Posição inicial X (opcional; quando nula, centraliza na janela pai ou tela).</summary>
    public float? X { get; set; }

    /// <summary>Posição inicial Y (opcional; quando nula, centraliza na janela pai ou tela).</summary>
    public float? Y { get; set; }

    /// <summary>Modo de exibição inicial (Normal, Maximized ou Minimized).</summary>
    public WindowDisplayMode DisplayMode { get; set; } = WindowDisplayMode.Normal;

    /// <summary>Cor de fundo opcional (sobrescreve a cor do tema para esta janela).</summary>
    public FormigaColor? BackgroundColor { get; set; }

    /// <summary>
    /// Define se uma janela secundária pode ser movida para fora da janela principal.
    /// Por padrão (<c>false</c>), janelas secundárias abrem dentro da janela pai e ficam contidas nela.
    /// Defina como <c>true</c> para abrir como janela nativa independente do sistema operacional.
    /// </summary>
    public bool Outside { get; set; }

    /// <summary>Permite redimensionar a janela (nativa ou interna). Equivalente à flag <see cref="Resize"/>.</summary>
    public bool Resizable { get; set; } = true;

    /// <summary>Alias para <see cref="Resizable"/>: quando <c>true</c>, permite redimensionar a janela pelas bordas/cantos.</summary>
    public bool Resize
    {
        get => Resizable;
        set => Resizable = value;
    }

    /// <summary>Largura mínima permitida ao redimensionar a janela.</summary>
    public int MinWidth { get; set; } = 220;

    /// <summary>Altura mínima permitida ao redimensionar a janela.</summary>
    public int MinHeight { get; set; } = 140;

    /// <summary>Escurece levemente o fundo da janela pai enquanto esta janela interna estiver aberta.</summary>
    public bool DimParentBackdrop { get; set; } = true;

    /// <summary>Página pai (se nula e já existir janela principal, associa-se automaticamente à janela principal).</summary>
    public FormigaPage? Parent { get; set; }

    /// <summary>
    /// Oculta a barra de título padrão do sistema operacional nesta janela nativa,
    /// integrando os botões Minimizar, Maximizar e Fechar ao final do <c>FormigaMenuBar</c>
    /// com suporte a arrastar a janela pela barra de menu.
    /// Quando nulo (padrão), herda a configuração global <c>HideStandartMenu</c> da aplicação.
    /// </summary>
    public bool? HideStandartMenu { get; set; }

    /// <summary>Sobrescrita opcional de estilo da janela.</summary>
    public ViewStyle? Style { get; set; }

    /// <summary>Uso interno do framework: identifica janelas auxiliares de ferramentas (ex.: DevMode).</summary>
    internal bool IsDevToolWindow { get; set; }

    /// <summary>Uso interno do framework: identifica telas de inicialização (SplashScreen).</summary>
    internal bool IsSplashScreen { get; set; }
}
