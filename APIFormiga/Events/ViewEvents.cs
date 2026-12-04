using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.Platform;
using FormigaPresentationView.APIFormiga.WindowManager;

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
    OnClose,
    OnDragStart,
    OnDragOver,
    OnDrop,
    OnDragEnd,
    OnFileDrop,
    OnFileDragOver
}

/// <summary>Dados de contexto entregues aos handlers de eventos de componentes.</summary>
public sealed class ViewEventArgs
{
    public required ViewEventType EventType { get; init; }
    public FormigaView? TargetView { get; init; }
    public PointF PointerPosition { get; init; }
    public uint KeyCode { get; init; }
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>Componente de origem durante eventos de Drag and Drop (<c>OnDragStart</c>, <c>OnDragOver</c>, <c>OnDrop</c>, <c>OnDragEnd</c>).</summary>
    public FormigaView? DragSourceView { get; init; }

    /// <summary>Dados carregados durante uma operação de Drag and Drop (ex.: card arrastado ou objeto customizado).</summary>
    public object? DragData { get; init; }

    /// <summary>Arquivos recebidos do computador em eventos <see cref="ViewEventType.OnFileDrop"/>.</summary>
    public IReadOnlyList<FormigaFileInfo> DroppedFiles { get; init; } = Array.Empty<FormigaFileInfo>();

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

/// <summary>Dados entregues quando arquivos do computador são soltos sobre uma página ou componente.</summary>
public sealed class FileDropEventArgs
{
    public required FormigaPage TargetPage { get; init; }
    public FormigaView? TargetView { get; init; }
    public PointF DropPosition { get; init; }
    public required IReadOnlyList<FormigaFileInfo> Files { get; init; }
    public IReadOnlyList<FormigaFileInfo> RejectedFiles { get; init; } = Array.Empty<FormigaFileInfo>();
    public bool Handled { get; set; }
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
}
