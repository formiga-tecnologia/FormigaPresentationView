using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.DevTools;
using FormigaPresentationView.APIFormiga.Events;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.Rendering;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;
using SDL3;

namespace FormigaPresentationView.APIFormiga.InputManager;

/// <summary>
/// Gerenciador de entrada responsável por traduzir eventos de mouse, teclado e toque
/// em interações de componentes (OnHover, OnFocus, OnClick), janelas internas e arraste no DevMode.
/// </summary>
public sealed class InputManager
{
    private const float DevDragThresholdPx = 4f;

    private readonly WindowManager.WindowManager _windowManager;
    private readonly EventManager _eventManager;
    private readonly ThemeManager.ThemeManager _themeManager;
    private readonly DevModeManager? _devModeManager;

    public InputState State { get; } = new();

    public InputManager(
        WindowManager.WindowManager windowManager,
        EventManager eventManager,
        ThemeManager.ThemeManager themeManager,
        DevModeManager? devModeManager = null)
    {
        _windowManager = windowManager;
        _eventManager = eventManager;
        _themeManager = themeManager;
        _devModeManager = devModeManager;
    }

    /// <summary>Processa movimentação do ponteiro em uma janela nativa raiz.</summary>
    public void HandlePointerMove(FormigaPage rootPage, float x, float y)
    {
        State.Sanitize();
        State.PointerPosition = new PointF(x, y);

        if (State.DraggingEmbeddedPage is not null && !State.DraggingEmbeddedPage.IsClosed)
        {
            _windowManager.MoveEmbeddedPage(
                State.DraggingEmbeddedPage,
                x - State.DragOffset.X,
                y - State.DragOffset.Y);
            return;
        }

        // Arraste de componentes exclusivo quando DevMode = true
        if (_devModeManager is { IsEnabled: true }
            && !rootPage.IsDevToolWindow
            && State.IsPrimaryButtonDown
            && State.DevDragCandidateView is not null
            && !State.DevDragCandidateView.IsDisposed)
        {
            float dx = x - State.DevDragStartPointer.X;
            float dy = y - State.DevDragStartPointer.Y;

            if (!State.IsDevDraggingView && (MathF.Abs(dx) >= DevDragThresholdPx || MathF.Abs(dy) >= DevDragThresholdPx))
            {
                State.IsDevDraggingView = true;
                _devModeManager.ActiveDragView = State.DevDragCandidateView;
                // Ao clicar e arrastar no DevMode, abre automaticamente a janela externa "DevMode"
                _devModeManager.EnsureInspectorOpen();
            }

            if (State.IsDevDraggingView)
            {
                _devModeManager.ApplyDraggedLayoutPosition(
                    State.DevDragCandidateView,
                    State.DevDragStartLayout.X + dx,
                    State.DevDragStartLayout.Y + dy);
                _devModeManager.NotifyLayoutChanged(State.DevDragCandidateView);
                return;
            }
        }

        FormigaView? hitView = HitTestView(rootPage, x, y);
        UpdateHover(hitView, State.PointerPosition);
    }

    /// <summary>Processa pressionamento do botão principal do mouse ou toque.</summary>
    public void HandlePointerDown(FormigaPage rootPage, float x, float y)
    {
        State.Sanitize();
        State.PointerPosition = new PointF(x, y);
        State.IsPrimaryButtonDown = true;

        FormigaTheme theme = _themeManager.CurrentTheme;

        // 1. Verifica primeiro janelas internas (do topo para o fundo)
        if (TryHandleEmbeddedWindowPointerDown(rootPage, x, y, theme))
            return;

        // 2. Caso contrário, testa views da janela raiz
        FormigaView? hitView = HitTestOwnViews(rootPage, x, y);
        ActivatePointerDownOnView(rootPage, hitView, State.PointerPosition);
    }

    /// <summary>Processa liberação do botão principal do mouse ou toque.</summary>
    public void HandlePointerUp(FormigaPage rootPage, float x, float y)
    {
        State.Sanitize();
        State.PointerPosition = new PointF(x, y);
        State.IsPrimaryButtonDown = false;

        if (State.DraggingEmbeddedPage is not null)
        {
            State.DraggingEmbeddedPage = null;
            return;
        }

        bool wasDevDragging = State.IsDevDraggingView;
        State.DevDragCandidateView = null;
        State.IsDevDraggingView = false;
        if (_devModeManager is not null)
            _devModeManager.ActiveDragView = null;

        FormigaView? pressed = State.PressedView;
        State.PressedView = null;

        if (pressed is not null && !pressed.IsDisposed)
        {
            pressed.IsPressed = false;

            // Se o usuário arrastou o componente no DevMode, não dispara OnClick acidentalmente
            if (!wasDevDragging)
            {
                FormigaView? releaseHit = HitTestView(rootPage, x, y);
                if (ReferenceEquals(releaseHit, pressed) && pressed.IsEnabled && pressed.IsVisible)
                {
                    DispatchViewEvent(pressed, ViewEventType.OnClick, State.PointerPosition);
                }
            }
            else
            {
                rootPage.MarkDirty();
            }
        }

        State.Sanitize();
        UpdateHover(HitTestView(rootPage, x, y), State.PointerPosition);
    }

    /// <summary>Processa rolagem da roda do mouse (ex.: lista de elementos na janela DevMode).</summary>
    public void HandleMouseWheel(FormigaPage rootPage, float deltaY)
    {
        if (rootPage.IsDevToolWindow && _devModeManager is { IsEnabled: true })
        {
            _devModeManager.HandleInspectorScroll(deltaY);
        }
    }

    /// <summary>Processa teclas de atalho de acessibilidade e navegação (Tab, Enter, Espaço, Esc).</summary>
    public void HandleKeyDown(FormigaPage rootPage, uint keyCode)
    {
        State.Sanitize();

        if (keyCode == (uint)SDL.Keycode.Escape)
        {
            FormigaPage? topEmbedded = GetTopMostEmbeddedPage(rootPage);
            if (topEmbedded is not null)
                _windowManager.DeletePage(topEmbedded);
            return;
        }

        if (keyCode == (uint)SDL.Keycode.Tab)
        {
            CycleFocus(rootPage);
            return;
        }

        if ((keyCode == (uint)SDL.Keycode.Return || keyCode == (uint)SDL.Keycode.Space)
            && State.FocusedView is not null
            && !State.FocusedView.IsDisposed)
        {
            DispatchViewEvent(State.FocusedView, ViewEventType.OnClick, State.PointerPosition, keyCode);
            return;
        }

        if (State.FocusedView is not null && !State.FocusedView.IsDisposed)
        {
            DispatchViewEvent(State.FocusedView, ViewEventType.OnKeyDown, State.PointerPosition, keyCode);
        }
    }

    /// <summary>Limpa hover quando o ponteiro sai da janela nativa.</summary>
    public void HandleWindowMouseLeave()
    {
        State.Sanitize();
        UpdateHover(null, State.PointerPosition);
    }

    /// <summary>Limpa referências obsoletas no estado de entrada (chamado pelo coletor de ciclo de vida).</summary>
    public void SanitizeState() => State.Sanitize();

    private bool TryHandleEmbeddedWindowPointerDown(FormigaPage parentPage, float x, float y, FormigaTheme theme)
    {
        float titleH = theme.TitleBarHeight;

        for (int i = parentPage.ChildPages.Count - 1; i >= 0; i--)
        {
            FormigaPage child = parentPage.ChildPages[i];
            if (!child.IsEmbeddedChild || child.IsClosed)
                continue;

            RectF outer = child.GetOuterBounds(titleH);
            if (!outer.Contains(x, y))
                continue;

            // Traz janela interna clicada para frente
            parentPage.BringChildToFront(child);

            // Verifica barra de título e botões Fechar/Minimizar/Maximizar
            RectF titleRect = child.GetTitleBarRect(titleH);
            if (titleRect.Contains(x, y))
            {
                var (closeRect, minRect, maxRect) = SkiaRenderer.GetChromeButtonRects(child, theme);
                if (ExpandHitRect(closeRect, 4f).Contains(x, y))
                {
                    _windowManager.DeletePage(child);
                    State.Sanitize();
                    return true;
                }

                if (ExpandHitRect(minRect, 4f).Contains(x, y))
                {
                    _windowManager.ToggleMinimizeEmbeddedPage(child);
                    return true;
                }

                if (ExpandHitRect(maxRect, 4f).Contains(x, y))
                {
                    _windowManager.ToggleMaximizeEmbeddedPage(child);
                    return true;
                }

                // Inicia arraste da janela interna (limitada ao interior da janela pai)
                State.DraggingEmbeddedPage = child;
                State.DragOffset = new PointF(x - child.X, y - child.Y);
                UpdateFocus(null, State.PointerPosition);
                return true;
            }

            if (child.DisplayMode == WindowDisplayMode.Minimized)
                return true;

            // Verifica filhas aninhadas dentro desta janela interna
            if (TryHandleEmbeddedWindowPointerDown(child, x, y, theme))
                return true;

            // Verifica componentes dentro desta janela interna
            FormigaView? childView = HitTestOwnViews(child, x, y);
            ActivatePointerDownOnView(child, childView, State.PointerPosition);
            return true;
        }

        return false;
    }

    private void ActivatePointerDownOnView(FormigaPage ownerPage, FormigaView? view, PointF pointer)
    {
        if (view is not null && view.IsEnabled && view.IsVisible)
        {
            if (view.CanFocus)
                UpdateFocus(view, pointer);
            else
                UpdateFocus(null, pointer);

            State.PressedView = view;
            view.IsPressed = true;

            if (_devModeManager is { IsEnabled: true } && !ownerPage.IsDevToolWindow)
            {
                State.DevDragCandidateView = view;
                State.DevDragStartPointer = pointer;
                State.DevDragStartLayout = new PointF(view.Layout.X, view.Layout.Y);
                State.IsDevDraggingView = false;
            }
        }
        else
        {
            UpdateFocus(null, pointer);
            State.PressedView = null;
            State.DevDragCandidateView = null;
            State.IsDevDraggingView = false;
        }
    }

    private FormigaView? HitTestView(FormigaPage page, float x, float y)
    {
        float titleH = _themeManager.CurrentTheme.TitleBarHeight;

        // Janelas internas no topo consomem o hit-test antes do conteúdo do pai
        for (int i = page.ChildPages.Count - 1; i >= 0; i--)
        {
            FormigaPage child = page.ChildPages[i];
            if (!child.IsEmbeddedChild || child.IsClosed)
                continue;

            RectF outer = child.GetOuterBounds(titleH);
            if (!outer.Contains(x, y))
                continue;

            if (child.DisplayMode == WindowDisplayMode.Minimized || child.GetTitleBarRect(titleH).Contains(x, y))
                return null;

            return HitTestView(child, x, y);
        }

        return HitTestOwnViews(page, x, y);
    }

    private static FormigaView? HitTestOwnViews(FormigaPage page, float x, float y)
    {
        for (int i = page.Views.Count - 1; i >= 0; i--)
        {
            FormigaView view = page.Views[i];
            if (view.HitTest(x, y))
                return view;
        }

        return null;
    }

    private void UpdateHover(FormigaView? newHovered, PointF pointer)
    {
        if (ReferenceEquals(State.HoveredView, newHovered))
            return;

        FormigaView? previous = State.HoveredView;
        State.HoveredView = newHovered;

        if (previous is not null && !previous.IsDisposed)
        {
            previous.IsHovered = false;
            DispatchViewEvent(previous, ViewEventType.OnHoverExit, pointer);
        }

        if (newHovered is not null && !newHovered.IsDisposed)
        {
            newHovered.IsHovered = true;
            DispatchViewEvent(newHovered, ViewEventType.OnHover, pointer);
        }
    }

    private void UpdateFocus(FormigaView? newFocused, PointF pointer)
    {
        if (ReferenceEquals(State.FocusedView, newFocused))
            return;

        FormigaView? previous = State.FocusedView;
        State.FocusedView = newFocused;

        if (previous is not null && !previous.IsDisposed)
        {
            previous.IsFocused = false;
            DispatchViewEvent(previous, ViewEventType.OnBlur, pointer);
        }

        if (newFocused is not null && !newFocused.IsDisposed)
        {
            newFocused.IsFocused = true;
            DispatchViewEvent(newFocused, ViewEventType.OnFocus, pointer);
        }
    }

    private void CycleFocus(FormigaPage rootPage)
    {
        FormigaPage activePage = GetTopMostEmbeddedPage(rootPage) ?? rootPage;
        List<FormigaView> focusables = activePage.Views
            .Where(v => !v.IsDisposed && v.IsVisible && v.IsEnabled && v.CanFocus)
            .ToList();

        if (focusables.Count == 0)
            return;

        int currentIdx = State.FocusedView is null ? -1 : focusables.IndexOf(State.FocusedView);
        int nextIdx = (currentIdx + 1) % focusables.Count;
        UpdateFocus(focusables[nextIdx], State.PointerPosition);
    }

    private static FormigaPage? GetTopMostEmbeddedPage(FormigaPage page)
    {
        for (int i = page.ChildPages.Count - 1; i >= 0; i--)
        {
            FormigaPage child = page.ChildPages[i];
            if (!child.IsEmbeddedChild || child.IsClosed)
                continue;

            return GetTopMostEmbeddedPage(child) ?? child;
        }

        return null;
    }

    private void DispatchViewEvent(FormigaView view, ViewEventType type, PointF pointer, uint keyCode = 0)
    {
        var args = new ViewEventArgs
        {
            EventType = type,
            TargetView = view,
            PointerPosition = pointer,
            KeyCode = keyCode
        };

        view.RaiseDirectEvent(args);
        if (!args.Handled && !view.IsDisposed)
            _eventManager.Dispatch(view, args);
    }

    private static RectF ExpandHitRect(RectF r, float pad) =>
        new(r.X - pad, r.Y - pad, r.Width + pad * 2f, r.Height + pad * 2f);
}
