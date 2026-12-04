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

    /// <summary>
    /// Menu de contexto personalizado retornado por um evento <see cref="ViewEventType.OnRightClick"/>
    /// para ser exibido exclusivamente para o componente clicado.
    /// </summary>
    public FormigaContextMenu? ContextMenu { get; set; }

    /// <summary>
    /// Define um menu de contexto personalizado (botão direito) diretamente a partir do evento <see cref="ViewEventType.OnRightClick"/>.
    /// </summary>
    public FormigaContextMenu ShowContextMenu(ContextMenuOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var menu = new FormigaContextMenu(options);
        ContextMenu = menu;
        Handled = true;
        return menu;
    }

    /// <summary>
    /// Atalho para exibir um menu de contexto personalizado apenas passando a lista de opções.
    /// </summary>
    public FormigaContextMenu ShowContextMenu(IEnumerable<MenuOption> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        return ShowContextMenu(new ContextMenuOptions { Items = items.ToList() });
    }
}
