using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.ThemeManager;
using SkiaSharp;

namespace FormigaPresentationView.APIFormiga.Rendering;

/// <summary>
/// Contexto de renderização passado ao SkiaRenderer durante o desenho de um quadro.
/// </summary>
public sealed class RenderContext
{
    public required SKCanvas Canvas { get; init; }
    public required FormigaTheme Theme { get; init; }
    public required ThemeManager.ThemeManager ThemeManager { get; init; }
    public float DpiScale { get; init; } = 1f;
    public int LogicalWidth { get; init; }
    public int LogicalHeight { get; init; }

    /// <summary>Indica se o DevMode está ativo neste quadro.</summary>
    public bool DevModeEnabled { get; init; }

    /// <summary>Componente atualmente sendo arrastado no DevMode (se houver).</summary>
    public FormigaView? DevDraggingView { get; init; }

    /// <summary>Componente atualmente selecionado no DevMode (se houver).</summary>
    public FormigaView? DevSelectedView { get; init; }
}
