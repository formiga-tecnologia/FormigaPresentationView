using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.WindowManager;

namespace FormigaPresentationView.APIFormiga.InputManager;

/// <summary>Estado atual de entrada (mouse, toque, foco e arraste de janelas internas).</summary>
public sealed class InputState
{
    public PointF PointerPosition { get; internal set; }
    public bool IsPrimaryButtonDown { get; internal set; }

    public FormigaView? HoveredView { get; internal set; }
    public FormigaView? PressedView { get; internal set; }
    public FormigaView? FocusedView { get; internal set; }

    public FormigaPage? DraggingEmbeddedPage { get; internal set; }
    public PointF DragOffset { get; internal set; }

    // Estado de arraste de componentes no Modo Desenvolvimento (DevMode)
    public FormigaView? DevDragCandidateView { get; internal set; }
    public PointF DevDragStartPointer { get; internal set; }
    public PointF DevDragStartLayout { get; internal set; }
    public bool IsDevDraggingView { get; internal set; }

    /// <summary>Remove referências a componentes ou páginas que já foram encerrados.</summary>
    public void Sanitize()
    {
        if (HoveredView is not null && HoveredView.IsDisposed)
            HoveredView = null;

        if (PressedView is not null && PressedView.IsDisposed)
            PressedView = null;

        if (FocusedView is not null && FocusedView.IsDisposed)
            FocusedView = null;

        if (DraggingEmbeddedPage is not null && DraggingEmbeddedPage.IsClosed)
            DraggingEmbeddedPage = null;

        if (DevDragCandidateView is not null && DevDragCandidateView.IsDisposed)
        {
            DevDragCandidateView = null;
            IsDevDraggingView = false;
        }
    }
}
