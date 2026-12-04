using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;

namespace FormigaPresentationView.APIFormiga.Events;

/// <summary>Tipos de eventos suportados nos componentes e janelas do Formiga.</summary>
public enum ViewEventType
{
    OnClick,
    OnRightClick,
    OnHover,
    OnHoverExit,
    OnFocus,
    OnBlur,
    OnKeyDown,
    OnValueChanged,
    OnResize,
    OnClose
}

/// <summary>Dados de contexto entregues aos handlers de eventos de componentes.</summary>
public sealed class ViewEventArgs
{
    public required ViewEventType EventType { get; init; }
    public FormigaView? TargetView { get; init; }
    public PointF PointerPosition { get; init; }
    public uint KeyCode { get; init; }
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>Permite ao handler cancelar a propagação do evento.</summary>
    public bool Handled { get; set; }
}
