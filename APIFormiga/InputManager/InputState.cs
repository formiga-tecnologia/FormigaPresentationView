using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.WindowManager;

namespace FormigaPresentationView.APIFormiga.InputManager;

/// <summary>Bordas ativas durante o redimensionamento de uma janela interna.</summary>
[Flags]
public enum WindowResizeEdges
{
    None = 0,
    Left = 1,
    Right = 2,
    Top = 4,
    Bottom = 8
}

/// <summary>Estado atual de entrada (mouse, toque, foco, seleção de texto, overlays, scrollbars, resize e arraste).</summary>
public sealed class InputState
{
    public PointF PointerPosition { get; internal set; }
    public bool IsPrimaryButtonDown { get; internal set; }

    public FormigaView? HoveredView { get; internal set; }
    public FormigaView? PressedView { get; internal set; }
    public FormigaView? FocusedView { get; internal set; }

    // Arraste e redimensionamento de janelas internas (Outside = false)
    public FormigaPage? DraggingEmbeddedPage { get; internal set; }
    public PointF DragOffset { get; internal set; }
    public FormigaPage? ResizingEmbeddedPage { get; internal set; }
    public WindowResizeEdges ResizeEdges { get; internal set; }
    public PointF ResizeStartPointer { get; internal set; }
    public RectF ResizeStartBounds { get; internal set; }

    // Controles interativos ativos (overlays, seleção de texto e arraste de controles)
    public FormigaMenuBar? ActiveMenuBar { get; internal set; }
    public FormigaComboBox? ActiveComboBox { get; internal set; }
    public FormigaSlider? DraggingSlider { get; internal set; }
    public FormigaView? SelectingTextView { get; internal set; }
    public FormigaPanel? DraggingScrollbarPanel { get; internal set; }
    public FormigaRichBox? DraggingRichBoxScrollbar { get; internal set; }
    public bool DraggingHorizontalScrollbar { get; internal set; }
    public float ScrollbarDragStartPointer { get; internal set; }
    public float ScrollbarDragStartScroll { get; internal set; }

    // Controle de duplo clique para seleção rápida
    public FormigaView? LastClickView { get; internal set; }
    public DateTimeOffset LastClickTimeUtc { get; internal set; }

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

        if (ResizingEmbeddedPage is not null && ResizingEmbeddedPage.IsClosed)
        {
            ResizingEmbeddedPage = null;
            ResizeEdges = WindowResizeEdges.None;
        }

        if (ActiveMenuBar is not null && ActiveMenuBar.IsDisposed)
            ActiveMenuBar = null;

        if (ActiveComboBox is not null && ActiveComboBox.IsDisposed)
            ActiveComboBox = null;

        if (DraggingSlider is not null && DraggingSlider.IsDisposed)
            DraggingSlider = null;

        if (SelectingTextView is not null && SelectingTextView.IsDisposed)
            SelectingTextView = null;

        if (DraggingScrollbarPanel is not null && DraggingScrollbarPanel.IsDisposed)
            DraggingScrollbarPanel = null;

        if (DraggingRichBoxScrollbar is not null && DraggingRichBoxScrollbar.IsDisposed)
            DraggingRichBoxScrollbar = null;

        if (LastClickView is not null && LastClickView.IsDisposed)
            LastClickView = null;

        if (DevDragCandidateView is not null && DevDragCandidateView.IsDisposed)
        {
            DevDragCandidateView = null;
            IsDevDraggingView = false;
        }
    }
}
