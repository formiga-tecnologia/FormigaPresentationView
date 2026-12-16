using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.DevTools;
using FormigaPresentationView.APIFormiga.Events;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.Platform;
using FormigaPresentationView.APIFormiga.Rendering;
using FormigaPresentationView.APIFormiga.ThemeManager;
using FormigaPresentationView.APIFormiga.WindowManager;
using SDL3;

namespace FormigaPresentationView.APIFormiga.InputManager;

/// <summary>
/// Gerenciador de entrada responsável por traduzir eventos de mouse, teclado, texto e toque
/// em interações de componentes, seleção de texto, menus suspensos, barra de ferramentas,
/// barras de rolagem arrastáveis, redimensionamento de janelas internas, menu de contexto
/// personalizado (botão direito) e arraste no DevMode.
/// </summary>
public sealed class InputManager
{
    private const float DevDragThresholdPx = 4f;
    private const float ItemDragThresholdPx = 5f;
    private const float ResizeBorderThickness = 7f;
    private const float ResizeCornerThickness = 15f;
    private static readonly TimeSpan DoubleClickThreshold = TimeSpan.FromMilliseconds(420);

    private readonly WindowManager.WindowManager _windowManager;
    private readonly EventManager _eventManager;
    private readonly ThemeManager.ThemeManager _themeManager;
    private readonly DevModeManager? _devModeManager;
    private readonly IClipboardService _clipboard;

    public InputState State { get; } = new();

    public InputManager(
        WindowManager.WindowManager windowManager,
        EventManager eventManager,
        ThemeManager.ThemeManager themeManager,
        DevModeManager? devModeManager = null,
        IClipboardService? clipboard = null)
    {
        _windowManager = windowManager;
        _eventManager = eventManager;
        _themeManager = themeManager;
        _devModeManager = devModeManager;
        _clipboard = clipboard ?? new SdlClipboardService();
    }

    /// <summary>Processa movimentação do ponteiro em uma janela nativa raiz.</summary>
    public void HandlePointerMove(FormigaPage rootPage, float x, float y)
    {
        State.Sanitize();
        State.PointerPosition = new PointF(x, y);

        // 1. Menu de contexto aberto captura hover
        if (rootPage.ActiveContextMenu is { IsOpen: true } activeContext)
        {
            int idx = activeContext.HitTestItem(x, y);
            if (activeContext.HoveredItemIndex != idx)
            {
                activeContext.HoveredItemIndex = idx;
                rootPage.MarkDirty();
            }
            return;
        }

        // 2. Redimensionamento ativo de janela interna (Resize = true)
        if (State.ResizingEmbeddedPage is not null && !State.ResizingEmbeddedPage.IsClosed)
        {
            ApplyEmbeddedWindowResize(State.ResizingEmbeddedPage, x, y);
            return;
        }

        // 3. Arraste de janela interna pela barra de título
        if (State.DraggingEmbeddedPage is not null && !State.DraggingEmbeddedPage.IsClosed)
        {
            _windowManager.MoveEmbeddedPage(
                State.DraggingEmbeddedPage,
                x - State.DragOffset.X,
                y - State.DragOffset.Y);
            return;
        }

        // 4. Arraste de barra de rolagem de painel (Overflow X/Y)
        if (State.DraggingScrollbarPanel is not null && !State.DraggingScrollbarPanel.IsDisposed)
        {
            UpdateScrollbarDrag(State.DraggingScrollbarPanel, x, y);
            return;
        }

        // 5. Arraste da barra de rolagem vertical do RichBox
        if (State.DraggingRichBoxScrollbar is not null && !State.DraggingRichBoxScrollbar.IsDisposed)
        {
            UpdateRichBoxScrollbarDrag(State.DraggingRichBoxScrollbar, y);
            return;
        }

        // 5.1. Arraste da barra lateral em modo Flutuante
        if (State.DraggingSideBar is not null && !State.DraggingSideBar.IsDisposed)
        {
            FormigaSideBar sb = State.DraggingSideBar;
            RectF container = ResolveSideBarContainerRect(sb, rootPage);
            PointF local = ScreenToContent(sb, x, y);
            sb.MoveFloating(local.X - container.X - State.SideBarDragOffset.X, local.Y - container.Y - State.SideBarDragOffset.Y, container);
            if (sb.OwnerPage is not null)
                _windowManager.RecalculateLayout(sb.OwnerPage);
            return;
        }

        // 5.2. Arraste da barra de rolagem vertical da Lista
        if (State.DraggingListScrollbar is not null && !State.DraggingListScrollbar.IsDisposed)
        {
            UpdateListScrollbarDrag(State.DraggingListScrollbar, y);
            return;
        }

        // 5.3. Arraste das barras de rolagem da Tabela
        if (State.DraggingTableScrollbar is not null && !State.DraggingTableScrollbar.IsDisposed)
        {
            UpdateTableScrollbarDrag(State.DraggingTableScrollbar, x, y);
            return;
        }

        // 5.4. Arraste da barra de rolagem do TreeView
        if (State.DraggingTreeScrollbar is not null && !State.DraggingTreeScrollbar.IsDisposed)
        {
            UpdateTreeScrollbarDrag(State.DraggingTreeScrollbar, y);
            return;
        }

        // 5.5. Arraste da barra de rolagem do WebBrowser
        if (State.DraggingWebBrowserScrollbar is not null && !State.DraggingWebBrowserScrollbar.IsDisposed)
        {
            UpdateWebBrowserScrollbarDrag(State.DraggingWebBrowserScrollbar, y);
            return;
        }

        // 6. Seleção de texto por clique e arraste em Input / TextBox / RichBox
        if (State.IsPrimaryButtonDown && State.SelectingTextView is not null && !State.SelectingTextView.IsDisposed)
        {
            PointF local = ScreenToContent(State.SelectingTextView, x, y);
            if (State.SelectingTextView is FormigaInput selectingInput)
            {
                int idx = selectingInput.GetCharIndexAtX(local.X, _themeManager.CurrentTheme);
                selectingInput.SetCaretAndSelection(idx, extendSelection: true);
                return;
            }
            if (State.SelectingTextView is FormigaRichBox selectingRich)
            {
                int idx = selectingRich.GetCharIndexAtPoint(local.X, local.Y, _themeManager.CurrentTheme);
                selectingRich.SetCaretAndSelection(idx, extendSelection: true);
                return;
            }
        }

        // 7. Arraste de controlador deslizante (Slider)
        if (State.DraggingSlider is not null && !State.DraggingSlider.IsDisposed)
        {
            PointF local = ScreenToContent(State.DraggingSlider, x, y);
            State.DraggingSlider.SetValueFromPointerX(local.X);
            return;
        }

        // 8. Arraste de componentes exclusivo quando DevMode = true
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

        // 8.5. Arraste (Drag and Drop) de cards em listas ou componentes arrastáveis
        if (State.IsPrimaryButtonDown
            && State.DragCandidateView is not null
            && !State.DragCandidateView.IsDisposed)
        {
            float dx = x - State.DragStartPointer.X;
            float dy = y - State.DragStartPointer.Y;

            if (!State.IsDraggingItem && (MathF.Abs(dx) >= ItemDragThresholdPx || MathF.Abs(dy) >= ItemDragThresholdPx))
            {
                State.IsDraggingItem = true;
                State.ActiveDragSourceView = State.DragCandidateView;
                State.ActiveDragData = State.DraggingCard ?? State.DragCandidateView.DragData;
                State.DragCurrentPointer = State.PointerPosition;

                if (State.DraggingCardSourceList is not null)
                {
                    State.DraggingCardSourceList.DraggingCardIndex = State.DraggingCardIndex;
                    State.DraggingCardSourceList.Invalidate();
                }

                DispatchDragEvent(
                    State.ActiveDragSourceView,
                    ViewEventType.OnDragStart,
                    State.PointerPosition,
                    State.ActiveDragSourceView,
                    State.ActiveDragData);
            }

            if (State.IsDraggingItem)
            {
                State.DragCurrentPointer = State.PointerPosition;
                UpdateActiveDragTarget(rootPage, x, y);
                rootPage.MarkDirty();
                return;
            }
        }

        // 9. Hover em ComboBox aberta
        if (State.ActiveComboBox is { IsOpen: true } openCombo)
        {
            int comboHover = openCombo.HitTestDropdownItem(x, y);
            if (openCombo.HoveredItemIndex != comboHover)
            {
                openCombo.HoveredItemIndex = comboHover;
                openCombo.Invalidate();
            }
            if (comboHover >= 0)
                return;
        }

        // 9.5. Hover em DateTimePicker aberto
        if (State.ActiveDateTimePicker is { IsOpen: true } openPicker)
        {
            var (action, dayIdx) = openPicker.HitTestPopup(x, y);
            if (openPicker.HoveredPopupAction != action || openPicker.HoveredDayIndex != dayIdx)
            {
                openPicker.HoveredPopupAction = action;
                openPicker.HoveredDayIndex = dayIdx;
                openPicker.Invalidate();
            }
            if (openPicker.GetPopupScreenRect().Contains(x, y))
                return;
        }

        // 10. Hover em MenuBar expandida
        if (State.ActiveMenuBar is { IsExpanded: true } openMenuBar)
        {
            FormigaPage menuPage = openMenuBar.OwnerPage ?? rootPage;
            RectF menuContainer = menuPage.GetClientRect(_themeManager.CurrentTheme.TitleBarHeight);
            PointF localPt = ScreenToContent(openMenuBar, x, y);
            int topIdx = openMenuBar.HitTestTopItem(localPt.X, localPt.Y);
            if (topIdx >= 0 && topIdx != openMenuBar.OpenMenuIndex && openMenuBar.Items[topIdx].IsEnabled)
            {
                openMenuBar.HoveredTopIndex = topIdx;
                if (openMenuBar.Items[topIdx].Options.Count > 0)
                    openMenuBar.OpenMenu(topIdx);
                return;
            }

            int optIdx = openMenuBar.HitTestDropdownOption(localPt.X, localPt.Y, menuContainer);
            if (openMenuBar.HoveredOptionIndex != optIdx)
            {
                openMenuBar.HoveredOptionIndex = optIdx;
                openMenuBar.Invalidate();
            }

            if (optIdx >= 0 || topIdx >= 0)
                return;
        }

        // Atualiza destaque de scrollbars em todos os painéis visíveis
        UpdatePanelScrollbarHover(rootPage, x, y);

        FormigaView? hitView = HitTestView(rootPage, x, y);
        UpdateHover(hitView, State.PointerPosition);

        // Atualiza sub-hover de MenuBar e ToolBar
        UpdateSubControlHover(rootPage, hitView, x, y);
    }

    /// <summary>Processa pressionamento do botão principal do mouse ou toque.</summary>
    public void HandlePointerDown(FormigaPage rootPage, float x, float y, int clickCount = 1)
    {
        State.Sanitize();
        State.PointerPosition = new PointF(x, y);
        State.IsPrimaryButtonDown = true;

        // 0. Clique em toast de notificação ativo (botão fechar ou clique no corpo)
        for (int i = rootPage.ActiveToasts.Count - 1; i >= 0; i--)
        {
            FormigaToast toast = rootPage.ActiveToasts[i];
            if (toast.CurrentOpacity <= 0.05f || !toast.Bounds.Contains(x, y))
                continue;

            if ((toast.ShowCloseButton && toast.CloseButtonRect.Contains(x, y)) || toast.DismissOnClick)
            {
                toast.Dismiss();
                rootPage.MarkDirty();
                return;
            }
        }

        // 1. Menu de contexto aberto intercepta o clique
        if (rootPage.ActiveContextMenu is { IsOpen: true } activeContext)
        {
            int idx = activeContext.HitTestItem(x, y);
            if (idx >= 0 && idx < activeContext.Items.Count)
            {
                MenuOption opt = activeContext.Items[idx];
                activeContext.Hide();
                if (opt.IsEnabled && !opt.IsSeparator)
                    opt.OnClick?.Invoke();
                return;
            }

            activeContext.Hide();
            return;
        }

        // 2. ComboBox aberta intercepta clique no dropdown
        if (State.ActiveComboBox is { IsOpen: true } openCombo)
        {
            int itemIdx = openCombo.HitTestDropdownItem(x, y);
            if (itemIdx >= 0)
            {
                openCombo.SelectIndex(itemIdx);
                openCombo.IsOpen = false;
                State.ActiveComboBox = null;
                return;
            }

            RectF comboScreen = openCombo.GetScreenBounds();
            openCombo.IsOpen = false;
            State.ActiveComboBox = null;
            if (comboScreen.Contains(x, y))
                return;
        }

        // 2.5. DateTimePicker aberto intercepta clique no calendário/hora
        if (State.ActiveDateTimePicker is { IsOpen: true } openPicker)
        {
            if (openPicker.GetPopupScreenRect().Contains(x, y))
            {
                var (action, dayIdx) = openPicker.HitTestPopup(x, y);
                if (action != DateTimePickerPopupAction.None)
                {
                    switch (action)
                    {
                        case DateTimePickerPopupAction.PrevMonth: openPicker.NavigateMonth(-1); break;
                        case DateTimePickerPopupAction.NextMonth: openPicker.NavigateMonth(1); break;
                        case DateTimePickerPopupAction.HourDown: openPicker.AdjustHours(-1); break;
                        case DateTimePickerPopupAction.HourUp: openPicker.AdjustHours(1); break;
                        case DateTimePickerPopupAction.MinuteDown: openPicker.AdjustMinutes(-1); break;
                        case DateTimePickerPopupAction.MinuteUp: openPicker.AdjustMinutes(1); break;
                        case DateTimePickerPopupAction.Today: openPicker.SetToday(); break;
                        case DateTimePickerPopupAction.Confirm:
                            openPicker.IsOpen = false;
                            State.ActiveDateTimePicker = null;
                            break;
                    }
                    return;
                }

                if (dayIdx >= 0)
                {
                    var cells = openPicker.GetCalendarDayCells();
                    if (dayIdx < cells.Length && openPicker.IsDateAllowed(cells[dayIdx].Date))
                    {
                        openPicker.SelectDatePart(cells[dayIdx].Date);
                        if (openPicker.Mode == DateTimePickerMode.Date)
                        {
                            openPicker.IsOpen = false;
                            State.ActiveDateTimePicker = null;
                        }
                    }
                    return;
                }

                return;
            }

            RectF fieldRect = openPicker.GetScreenBounds();
            openPicker.IsOpen = false;
            State.ActiveDateTimePicker = null;
            if (fieldRect.Contains(x, y))
                return;
        }

        // 3. MenuBar expandida intercepta clique nas opções suspensas
        if (State.ActiveMenuBar is { IsExpanded: true } openMenuBar)
        {
            FormigaPage menuPage = openMenuBar.OwnerPage ?? rootPage;
            RectF menuContainer = menuPage.GetClientRect(_themeManager.CurrentTheme.TitleBarHeight);
            PointF localPt = ScreenToContent(openMenuBar, x, y);
            int optIdx = openMenuBar.HitTestDropdownOption(localPt.X, localPt.Y, menuContainer);
            if (optIdx >= 0)
            {
                MenuOption opt = openMenuBar.Items[openMenuBar.OpenMenuIndex].Options[optIdx];
                openMenuBar.CloseMenu();
                State.ActiveMenuBar = null;
                if (opt.IsEnabled && !opt.IsSeparator)
                    opt.OnClick?.Invoke();
                return;
            }

            int topIdx = openMenuBar.HitTestTopItem(localPt.X, localPt.Y);
            if (topIdx >= 0)
            {
                if (topIdx == openMenuBar.OpenMenuIndex)
                {
                    openMenuBar.CloseMenu();
                    State.ActiveMenuBar = null;
                }
                else if (openMenuBar.Items[topIdx].IsEnabled)
                {
                    if (openMenuBar.Items[topIdx].Options.Count > 0)
                        openMenuBar.OpenMenu(topIdx);
                    else
                    {
                        openMenuBar.CloseMenu();
                        State.ActiveMenuBar = null;
                        openMenuBar.Items[topIdx].OnClick?.Invoke();
                    }
                }
                return;
            }

            openMenuBar.CloseMenu();
            State.ActiveMenuBar = null;
        }

        FormigaTheme theme = _themeManager.CurrentTheme;

        // 4. Verifica primeiro janelas internas (do topo para o fundo)
        if (TryHandleEmbeddedWindowPointerDown(rootPage, x, y, theme, clickCount))
            return;

        // 5. Verifica scrollbars de painéis da janela raiz
        if (TryHandlePanelScrollbarPointerDown(rootPage, x, y))
            return;

        // 6. Caso contrário, testa views da janela raiz
        FormigaView? hitView = HitTestOwnViews(rootPage, x, y);
        ActivatePointerDownOnView(rootPage, hitView, State.PointerPosition, clickCount);
    }

    /// <summary>Processa liberação do botão principal do mouse ou toque.</summary>
    public void HandlePointerUp(FormigaPage rootPage, float x, float y)
    {
        State.Sanitize();
        State.PointerPosition = new PointF(x, y);
        State.IsPrimaryButtonDown = false;

        if (State.ResizingEmbeddedPage is not null)
        {
            State.ResizingEmbeddedPage = null;
            State.ResizeEdges = WindowResizeEdges.None;
            return;
        }

        if (State.DraggingEmbeddedPage is not null)
        {
            State.DraggingEmbeddedPage = null;
            return;
        }

        if (State.DraggingScrollbarPanel is not null)
        {
            State.DraggingScrollbarPanel = null;
            return;
        }

        if (State.DraggingRichBoxScrollbar is not null)
        {
            State.DraggingRichBoxScrollbar = null;
            return;
        }

        if (State.DraggingSideBar is not null)
        {
            State.DraggingSideBar = null;
            return;
        }

        if (State.DraggingListScrollbar is not null)
        {
            State.DraggingListScrollbar = null;
            return;
        }

        if (State.DraggingTableScrollbar is not null)
        {
            State.DraggingTableScrollbar = null;
            return;
        }

        if (State.DraggingTreeScrollbar is not null)
        {
            State.DraggingTreeScrollbar = null;
            return;
        }

        if (State.DraggingWebBrowserScrollbar is not null)
        {
            State.DraggingWebBrowserScrollbar = null;
            return;
        }

        if (State.SelectingTextView is not null)
        {
            FormigaView textView = State.SelectingTextView;
            State.SelectingTextView = null;
            textView.IsPressed = false;
            State.PressedView = null;
            if (!textView.IsDisposed && textView.IsEnabled && textView.IsVisible)
                DispatchViewEvent(textView, ViewEventType.OnClick, State.PointerPosition);
            return;
        }

        if (State.DraggingSlider is not null)
        {
            State.DraggingSlider.IsPressed = false;
            State.DraggingSlider = null;
            State.PressedView = null;
            return;
        }

        bool wasDevDragging = State.IsDevDraggingView;
        State.DevDragCandidateView = null;
        State.IsDevDraggingView = false;
        if (_devModeManager is not null)
            _devModeManager.ActiveDragView = null;

        if (State.IsDraggingItem)
        {
            CompleteActiveItemDrag(rootPage, x, y);
            State.PressedView = null;
            State.Sanitize();
            UpdateHover(HitTestView(rootPage, x, y), State.PointerPosition);
            return;
        }

        ClearDragCandidate();

        FormigaView? pressed = State.PressedView;
        State.PressedView = null;

        if (pressed is not null && !pressed.IsDisposed)
        {
            pressed.IsPressed = false;

            if (pressed is FormigaMenuBar pressedMb && pressedMb.PressedWindowButton != MenuBarWindowButton.None)
            {
                MenuBarWindowButton pressedBtn = pressedMb.PressedWindowButton;
                pressedMb.PressedWindowButton = MenuBarWindowButton.None;
                pressedMb.Invalidate();

                if (!wasDevDragging)
                {
                    PointF local = ScreenToContent(pressedMb, x, y);
                    if (pressedMb.HitTestWindowButton(local.X, local.Y) == pressedBtn)
                    {
                        FormigaPage targetPage = pressedMb.OwnerPage ?? rootPage;
                        switch (pressedBtn)
                        {
                            case MenuBarWindowButton.Minimize:
                                _windowManager.MinimizePage(targetPage);
                                break;
                            case MenuBarWindowButton.Maximize:
                                _windowManager.ToggleMaximizePage(targetPage);
                                break;
                            case MenuBarWindowButton.Close:
                                _windowManager.DeletePage(targetPage);
                                break;
                        }
                    }
                }
            }
            else if (pressed is FormigaToolBar pressedTb)
            {
                int pressedIdx = pressedTb.PressedItemIndex;
                pressedTb.PressedItemIndex = -1;
                pressedTb.Invalidate();

                if (!wasDevDragging && pressedIdx >= 0 && pressedIdx < pressedTb.Items.Count)
                {
                    PointF local = ScreenToContent(pressedTb, x, y);
                    if (pressedTb.HitTestItem(local.X, local.Y) == pressedIdx && pressedTb.Items[pressedIdx].IsEnabled)
                    {
                        pressedTb.Items[pressedIdx].OnClick?.Invoke();
                    }
                }
            }
            else if (!wasDevDragging)
            {
                FormigaView? releaseHit = HitTestView(rootPage, x, y);
                if (ReferenceEquals(releaseHit, pressed) && pressed.IsEnabled && pressed.IsVisible)
                {
                    HandleComponentClick(pressed, x, y);
                    DispatchViewEvent(pressed, ViewEventType.OnClick, State.PointerPosition);
                }
            }
            else
            {
                rootPage.MarkDirty();
            }
        }

        State.Sanitize();
        if (!rootPage.IsClosed)
            UpdateHover(HitTestView(rootPage, x, y), State.PointerPosition);
        else
            UpdateHover(null, State.PointerPosition);
    }

    /// <summary>
    /// Processa clique com o botão direito do mouse.
    /// Se o componente clicado possuir um evento <see cref="ViewEventType.OnRightClick"/> que retorne um menu personalizado
    /// (via <c>args.ShowContextMenu(...)</c>) ou um <see cref="FormigaView.ContextMenu"/> próprio, exibe exclusivamente o menu
    /// daquele componente; caso contrário, utiliza o menu da página.
    /// </summary>
    public void HandleRightClick(FormigaPage rootPage, float x, float y)
    {
        State.Sanitize();
        State.PointerPosition = new PointF(x, y);

        CloseAllTransientMenus(rootPage);

        FormigaPage targetPage = FindTargetPageAt(rootPage, x, y);
        FormigaView? hitView = HitTestOwnViews(targetPage, x, y);

        // 1. Verifica primeiro o componente clicado (evento OnRightClick personalizado e ContextMenu próprio)
        if (hitView is not null && hitView.IsEnabled && hitView.IsVisible)
        {
            ViewEventArgs args = DispatchViewEvent(hitView, ViewEventType.OnRightClick, State.PointerPosition);
            if (args.ContextMenu is not null)
            {
                args.ContextMenu.Show(rootPage, x, y, hitView);
                return;
            }

            if (args.Handled)
                return;

            if (hitView.ContextMenu is not null)
            {
                hitView.ContextMenu.Show(rootPage, x, y, hitView);
                return;
            }
        }

        // 2. Verifica painéis ancestrais do componente clicado
        FormigaPanel? parentPanel = hitView?.ParentPanel;
        while (parentPanel is not null)
        {
            if (parentPanel.IsEnabled && parentPanel.IsVisible)
            {
                ViewEventArgs panelArgs = DispatchViewEvent(parentPanel, ViewEventType.OnRightClick, State.PointerPosition);
                if (panelArgs.ContextMenu is not null)
                {
                    panelArgs.ContextMenu.Show(rootPage, x, y, parentPanel);
                    return;
                }

                if (panelArgs.Handled)
                    return;

                if (parentPanel.ContextMenu is not null)
                {
                    parentPanel.ContextMenu.Show(rootPage, x, y, parentPanel);
                    return;
                }
            }

            parentPanel = parentPanel.ParentPanel;
        }

        // 3. Fallback para o menu de contexto da página alvo ou janela principal
        FormigaContextMenu? pageMenu = targetPage.ContextMenu ?? rootPage.ContextMenu;
        pageMenu?.Show(rootPage, x, y, hitView);
    }

    /// <summary>Processa rolagem vertical da roda do mouse.</summary>
    public void HandleMouseWheel(FormigaPage rootPage, float deltaY) =>
        HandleMouseWheel(rootPage, 0f, deltaY);

    /// <summary>Processa rolagem horizontal e vertical da roda do mouse.</summary>
    public void HandleMouseWheel(FormigaPage rootPage, float deltaX, float deltaY)
    {
        State.Sanitize();

        if (rootPage.IsDevToolWindow && _devModeManager is { IsEnabled: true })
        {
            _devModeManager.HandleInspectorScroll(deltaY);
            return;
        }

        if (State.ActiveComboBox is { IsOpen: true } openCombo
            && openCombo.GetDropdownScreenRect().Contains(State.PointerPosition))
        {
            openCombo.ScrollDropdown(deltaY > 0 ? -1 : 1);
            return;
        }

        FormigaView? hovered = HitTestView(rootPage, State.PointerPosition.X, State.PointerPosition.Y);
        if (hovered is FormigaRichBox richBox && richBox.HasVerticalScrollbar)
        {
            richBox.ScrollBy(-deltaY * 26f);
            return;
        }

        if (hovered is FormigaCardList cardList && cardList.HasVerticalScrollbar)
        {
            cardList.ScrollBy(-deltaY * 32f);
            return;
        }

        if (hovered is FormigaList list && list.HasVerticalScrollbar)
        {
            list.ScrollBy(-deltaY * 32f);
            return;
        }

        if (hovered is FormigaSideBar sideBar && sideBar.HasVerticalScrollbar)
        {
            sideBar.ScrollBy(-deltaY * 32f);
            return;
        }

        if (hovered is FormigaTableView tableView && (tableView.HasVerticalScrollbar || tableView.HasHorizontalScrollbar))
        {
            float sx = -deltaX * 36f;
            float sy = -deltaY * 36f;
            if (MathF.Abs(sx) < 0.01f && tableView.MaxScrollY <= 0f && tableView.MaxScrollX > 0f)
                sx = sy;
            tableView.ScrollBy(sx, sy);
            return;
        }

        if (hovered is FormigaTreeView treeView && treeView.HasVerticalScrollbar)
        {
            treeView.ScrollBy(-deltaY * 32f);
            return;
        }

        if (hovered is FormigaWebBrowser webBrowser && webBrowser.HasVerticalScrollbar)
        {
            webBrowser.ScrollBy(-deltaY * 42f);
            return;
        }

        FormigaPanel? scrollPanel = FindScrollablePanelAt(rootPage, State.PointerPosition.X, State.PointerPosition.Y);
        if (scrollPanel is not null)
        {
            float sx = -deltaX * 36f;
            float sy = -deltaY * 36f;

            if (MathF.Abs(sx) < 0.01f && scrollPanel.MaxScrollY <= 0f && scrollPanel.MaxScrollX > 0f)
                sx = sy;

            scrollPanel.ScrollBy(sx, sy);
        }
    }

    /// <summary>Processa entrada de texto UTF-8 (teclado com suporte a acentuação e Shift).</summary>
    public void HandleTextInput(FormigaPage rootPage, string? text)
    {
        State.Sanitize();
        if (string.IsNullOrEmpty(text) || State.FocusedView is null || State.FocusedView.IsDisposed)
            return;

        switch (State.FocusedView)
        {
            case FormigaInput input:
                input.InsertText(text);
                break;
            case FormigaRichBox richBox:
                richBox.InsertText(text);
                break;
            case FormigaWebBrowser browser when browser.IsAddressFocused:
                browser.InsertAddressText(text);
                break;
        }
    }

    /// <summary>Processa teclas de navegação, edição/seleção de texto e atalhos (Ctrl+A/C/X/V, Shift+Setas, Tab, Enter, Esc).</summary>
    public void HandleKeyDown(FormigaPage rootPage, uint keyCode, bool ctrlHeld = false, bool shiftHeld = false)
    {
        State.Sanitize();

        if (keyCode == (uint)SDL.Keycode.Escape)
        {
            if (rootPage.ActiveContextMenu is { IsOpen: true } cm)
            {
                cm.Hide();
                return;
            }
            if (State.ActiveComboBox is { IsOpen: true } cb)
            {
                cb.IsOpen = false;
                State.ActiveComboBox = null;
                return;
            }
            if (State.ActiveDateTimePicker is { IsOpen: true } dtp)
            {
                dtp.IsOpen = false;
                State.ActiveDateTimePicker = null;
                return;
            }
            if (State.ActiveMenuBar is { IsExpanded: true } mb)
            {
                mb.CloseMenu();
                State.ActiveMenuBar = null;
                return;
            }

            FormigaPage? topEmbedded = GetTopMostEmbeddedPage(rootPage);
            if (topEmbedded is not null)
                _windowManager.DeletePage(topEmbedded);
            return;
        }

        if (keyCode == (uint)SDL.Keycode.Tab)
        {
            CloseAllTransientMenus(rootPage);
            CycleFocus(rootPage);
            return;
        }

        // Edição e seleção em FormigaInput (Texto, Numérico, Data, Senha)
        if (State.FocusedView is FormigaInput focusedInput && !focusedInput.IsDisposed)
        {
            if (HandleInputKeyDown(focusedInput, keyCode, ctrlHeld, shiftHeld))
                return;
        }

        // Edição e seleção em FormigaRichBox (campo prolongado multilinha)
        if (State.FocusedView is FormigaRichBox focusedRich && !focusedRich.IsDisposed)
        {
            if (HandleRichBoxKeyDown(focusedRich, keyCode, ctrlHeld, shiftHeld))
                return;
        }

        // Controle via teclado em FormigaSlider
        if (State.FocusedView is FormigaSlider focusedSlider && !focusedSlider.IsDisposed)
        {
            if (keyCode == (uint)SDL.Keycode.Left || keyCode == (uint)SDL.Keycode.Down)
            {
                focusedSlider.Decrement();
                return;
            }
            if (keyCode == (uint)SDL.Keycode.Right || keyCode == (uint)SDL.Keycode.Up)
            {
                focusedSlider.Increment();
                return;
            }
        }

        // Navegação via teclado em FormigaComboBox
        if (State.FocusedView is FormigaComboBox focusedCombo && !focusedCombo.IsDisposed)
        {
            if (keyCode == (uint)SDL.Keycode.Down)
            {
                focusedCombo.SelectNext();
                return;
            }
            if (keyCode == (uint)SDL.Keycode.Up)
            {
                focusedCombo.SelectPrevious();
                return;
            }
            if (keyCode == (uint)SDL.Keycode.Return || keyCode == (uint)SDL.Keycode.Space)
            {
                focusedCombo.IsOpen = !focusedCombo.IsOpen;
                State.ActiveComboBox = focusedCombo.IsOpen ? focusedCombo : null;
                return;
            }
        }

        // Navegação via teclado em FormigaList
        if (State.FocusedView is FormigaList focusedList && !focusedList.IsDisposed)
        {
            if (keyCode == (uint)SDL.Keycode.Down)
            {
                focusedList.SelectNext();
                return;
            }
            if (keyCode == (uint)SDL.Keycode.Up)
            {
                focusedList.SelectPrevious();
                return;
            }
            if (keyCode == (uint)SDL.Keycode.Home && focusedList.Items.Count > 0)
            {
                focusedList.SelectIndex(0);
                return;
            }
            if (keyCode == (uint)SDL.Keycode.End && focusedList.Items.Count > 0)
            {
                focusedList.SelectIndex(focusedList.Items.Count - 1);
                return;
            }
        }

        // Navegação via teclado em FormigaTabGroup
        if (State.FocusedView is FormigaTabGroup focusedTabs && !focusedTabs.IsDisposed)
        {
            bool nextKey = focusedTabs.Orientation == TabOrientation.Vertical
                ? keyCode == (uint)SDL.Keycode.Down
                : keyCode == (uint)SDL.Keycode.Right;
            bool prevKey = focusedTabs.Orientation == TabOrientation.Vertical
                ? keyCode == (uint)SDL.Keycode.Up
                : keyCode == (uint)SDL.Keycode.Left;

            if (nextKey)
            {
                focusedTabs.SelectNextTab();
                return;
            }
            if (prevKey)
            {
                focusedTabs.SelectPreviousTab();
                return;
            }
        }

        // Navegação via teclado em FormigaTableView
        if (State.FocusedView is FormigaTableView focusedTable && !focusedTable.IsDisposed)
        {
            if (keyCode == (uint)SDL.Keycode.Down)
            {
                focusedTable.SelectNextRow();
                return;
            }
            if (keyCode == (uint)SDL.Keycode.Up)
            {
                focusedTable.SelectPreviousRow();
                return;
            }
        }

        // Edição da barra de endereços em FormigaWebBrowser
        if (State.FocusedView is FormigaWebBrowser focusedBrowser && !focusedBrowser.IsDisposed && focusedBrowser.IsAddressFocused)
        {
            if (keyCode == (uint)SDL.Keycode.Backspace)
            {
                focusedBrowser.BackspaceAddress();
                return;
            }
            if (keyCode == (uint)SDL.Keycode.Return || keyCode == (uint)SDL.Keycode.KpEnter)
            {
                focusedBrowser.NavigateFromAddressBar();
                return;
            }
            if (keyCode == (uint)SDL.Keycode.Escape)
            {
                focusedBrowser.IsAddressFocused = false;
                return;
            }
        }

        // Navegação via teclado em FormigaDateTimePicker
        if (State.FocusedView is FormigaDateTimePicker focusedPicker && !focusedPicker.IsDisposed)
        {
            if (keyCode == (uint)SDL.Keycode.Right || keyCode == (uint)SDL.Keycode.Up)
            {
                focusedPicker.Value = focusedPicker.Mode == DateTimePickerMode.Time
                    ? focusedPicker.Value.AddMinutes(1)
                    : focusedPicker.Value.AddDays(1);
                return;
            }
            if (keyCode == (uint)SDL.Keycode.Left || keyCode == (uint)SDL.Keycode.Down)
            {
                focusedPicker.Value = focusedPicker.Mode == DateTimePickerMode.Time
                    ? focusedPicker.Value.AddMinutes(-1)
                    : focusedPicker.Value.AddDays(-1);
                return;
            }
            if (keyCode == (uint)SDL.Keycode.Return || keyCode == (uint)SDL.Keycode.Space)
            {
                focusedPicker.IsOpen = !focusedPicker.IsOpen;
                State.ActiveDateTimePicker = focusedPicker.IsOpen ? focusedPicker : null;
                return;
            }
        }

        // Navegação via teclado em FormigaTreeView (setas expandem/encolhem níveis)
        if (State.FocusedView is FormigaTreeView focusedTree && !focusedTree.IsDisposed)
        {
            if (keyCode == (uint)SDL.Keycode.Down)
            {
                focusedTree.SelectNextVisible();
                return;
            }
            if (keyCode == (uint)SDL.Keycode.Up)
            {
                focusedTree.SelectPreviousVisible();
                return;
            }
            if (keyCode == (uint)SDL.Keycode.Right && focusedTree.SelectedNode is { } rightNode)
            {
                if (rightNode.HasChildren && !rightNode.IsExpanded)
                    focusedTree.ExpandNode(rightNode);
                return;
            }
            if (keyCode == (uint)SDL.Keycode.Left && focusedTree.SelectedNode is { } leftNode)
            {
                if (leftNode.HasChildren && leftNode.IsExpanded)
                    focusedTree.CollapseNode(leftNode);
                else if (leftNode.Parent is not null)
                    focusedTree.SelectNode(leftNode.Parent);
                return;
            }
            if ((keyCode == (uint)SDL.Keycode.Return || keyCode == (uint)SDL.Keycode.Space) && focusedTree.SelectedNode is { HasChildren: true } toggleNode)
            {
                focusedTree.ToggleNode(toggleNode);
                return;
            }
        }

        if ((keyCode == (uint)SDL.Keycode.Return || keyCode == (uint)SDL.Keycode.Space)
            && State.FocusedView is not null
            && !State.FocusedView.IsDisposed)
        {
            if (State.FocusedView is FormigaCheckBox checkBox)
                checkBox.Toggle();
            else if (State.FocusedView is FormigaRadioButton radioButton)
                radioButton.Select();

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

    /// <summary>
    /// Atualiza o destaque visual enquanto o usuário arrasta arquivos do computador sobre a janela.
    /// </summary>
    public void HandleExternalFileDragOver(FormigaPage rootPage, float x, float y)
    {
        State.Sanitize();
        State.PointerPosition = new PointF(x, y);

        FormigaPage targetPage = FindTargetPageAt(rootPage, x, y);
        FormigaView? hitView = HitTestOwnViews(targetPage, x, y);
        FormigaView? dropView = FindNearestFileDropView(hitView);

        if (!ReferenceEquals(State.CurrentFileDropHoverView, dropView))
        {
            if (State.CurrentFileDropHoverView is not null && !State.CurrentFileDropHoverView.IsDisposed)
                State.CurrentFileDropHoverView.IsFileDragOver = false;

            State.CurrentFileDropHoverView = dropView;

            if (dropView is not null)
                dropView.IsFileDragOver = true;
        }

        if (!ReferenceEquals(State.CurrentFileDropHoverPage, targetPage))
        {
            if (State.CurrentFileDropHoverPage is not null && !State.CurrentFileDropHoverPage.IsClosed)
            {
                State.CurrentFileDropHoverPage.IsFileDragHovering = false;
                State.CurrentFileDropHoverPage.MarkDirty();
            }

            State.CurrentFileDropHoverPage = targetPage;
            targetPage.IsFileDragHovering = true;
            targetPage.MarkDirty();
        }

        if (dropView is not null)
        {
            DispatchViewEvent(dropView, ViewEventType.OnFileDragOver, State.PointerPosition);
        }
    }

    /// <summary>Limpa o estado visual de arraste de arquivos externos.</summary>
    public void HandleExternalFileDragLeave()
    {
        if (State.CurrentFileDropHoverView is not null && !State.CurrentFileDropHoverView.IsDisposed)
            State.CurrentFileDropHoverView.IsFileDragOver = false;
        State.CurrentFileDropHoverView = null;

        if (State.CurrentFileDropHoverPage is not null && !State.CurrentFileDropHoverPage.IsClosed)
        {
            State.CurrentFileDropHoverPage.IsFileDragHovering = false;
            State.CurrentFileDropHoverPage.MarkDirty();
        }
        State.CurrentFileDropHoverPage = null;
    }

    /// <summary>
    /// Processa arquivos soltos do computador (Drag and Drop) sobre uma página ou componente.
    /// Identifica metadados dos arquivos, entrega ao componente alvo (ex.: <see cref="FormigaFilePicker"/>
    /// ou view com <see cref="FormigaView.AcceptFileDrop"/>) e propaga para a página se não tratado.
    /// </summary>
    public FileDropEventArgs HandleExternalFilesDropped(FormigaPage rootPage, IEnumerable<string> filePaths, float x, float y)
    {
        ArgumentNullException.ThrowIfNull(rootPage);
        ArgumentNullException.ThrowIfNull(filePaths);

        State.Sanitize();
        HandleExternalFileDragLeave();

        List<FormigaFileInfo> files = filePaths
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => new FormigaFileInfo(p))
            .ToList();

        PointF dropPoint = new(x, y);
        FormigaPage targetPage = FindTargetPageAt(rootPage, x, y);
        FormigaView? hitView = HitTestOwnViews(targetPage, x, y);
        FormigaView? dropView = FindNearestFileDropView(hitView);

        List<FormigaFileInfo> acceptedFiles = files;
        List<FormigaFileInfo> rejectedFiles = new();
        bool handled = false;

        if (dropView is not null && files.Count > 0)
        {
            if (dropView is FormigaFilePicker picker)
            {
                acceptedFiles = picker.ApplyReceivedFiles(files, "Drag and Drop").ToList();
                rejectedFiles = files.Where(f => !acceptedFiles.Contains(f)).ToList();
            }
            else if (dropView.AcceptedFileExtensions is { Count: > 0 } allowedExts)
            {
                acceptedFiles = new List<FormigaFileInfo>();
                foreach (FormigaFileInfo file in files)
                {
                    if (MatchesAnyExtension(file.Extension, allowedExts))
                        acceptedFiles.Add(file);
                    else
                        rejectedFiles.Add(file);
                }
            }

            if (acceptedFiles.Count > 0)
            {
                var viewArgs = new ViewEventArgs
                {
                    EventType = ViewEventType.OnFileDrop,
                    TargetView = dropView,
                    PointerPosition = dropPoint,
                    DroppedFiles = acceptedFiles
                };

                dropView.RaiseDirectEvent(viewArgs);
                if (!viewArgs.Handled && !dropView.IsDisposed)
                    _eventManager.Dispatch(dropView, viewArgs);

                handled = viewArgs.Handled || dropView is FormigaFilePicker;
            }
        }

        var pageArgs = new FileDropEventArgs
        {
            TargetPage = targetPage,
            TargetView = dropView,
            DropPosition = dropPoint,
            Files = acceptedFiles,
            RejectedFiles = rejectedFiles,
            Handled = handled
        };

        if (!pageArgs.Handled && files.Count > 0)
        {
            targetPage.RaiseFileDrop(pageArgs);
            if (!pageArgs.Handled && !ReferenceEquals(targetPage, rootPage))
                rootPage.RaiseFileDrop(pageArgs);
        }

        rootPage.MarkDirty();
        return pageArgs;
    }

    /// <summary>Limpa referências obsoletas no estado de entrada (chamado pelo coletor de ciclo de vida).</summary>
    public void SanitizeState() => State.Sanitize();

    /// <summary>Testa se o ponto (x, y) está sobre alguma borda ou canto redimensionável da janela interna.</summary>
    public static WindowResizeEdges HitTestEmbeddedResizeEdges(FormigaPage embeddedPage, float x, float y, float titleBarHeight)
    {
        if (!embeddedPage.IsEmbeddedChild || !embeddedPage.Resizable || embeddedPage.DisplayMode != WindowDisplayMode.Normal)
            return WindowResizeEdges.None;

        RectF outer = embeddedPage.GetOuterBounds(titleBarHeight);
        // Expande levemente para facilitar pegar a borda com o mouse
        RectF hitBox = new(outer.X - 3f, outer.Y - 3f, outer.Width + 6f, outer.Height + 6f);
        if (!hitBox.Contains(x, y))
            return WindowResizeEdges.None;

        // Canto inferior direito tem área maior na alça de redimensionamento
        if (x >= outer.Right - ResizeCornerThickness && y >= outer.Bottom - ResizeCornerThickness)
            return WindowResizeEdges.Right | WindowResizeEdges.Bottom;

        WindowResizeEdges edges = WindowResizeEdges.None;
        if (x <= outer.X + ResizeBorderThickness)
            edges |= WindowResizeEdges.Left;
        else if (x >= outer.Right - ResizeBorderThickness)
            edges |= WindowResizeEdges.Right;

        if (y <= outer.Y + ResizeBorderThickness)
            edges |= WindowResizeEdges.Top;
        else if (y >= outer.Bottom - ResizeBorderThickness)
            edges |= WindowResizeEdges.Bottom;

        return edges;
    }

    private void ApplyEmbeddedWindowResize(FormigaPage page, float pointerX, float pointerY)
    {
        float dx = pointerX - State.ResizeStartPointer.X;
        float dy = pointerY - State.ResizeStartPointer.Y;

        RectF start = State.ResizeStartBounds;
        float x = start.X;
        float y = start.Y;
        float w = start.Width;
        float h = start.Height;

        if ((State.ResizeEdges & WindowResizeEdges.Right) != 0)
            w = start.Width + dx;

        if ((State.ResizeEdges & WindowResizeEdges.Bottom) != 0)
            h = start.Height + dy;

        if ((State.ResizeEdges & WindowResizeEdges.Left) != 0)
        {
            float maxLeftMove = start.Width - page.MinWidth;
            float clampedDx = Math.Min(dx, maxLeftMove);
            x = start.X + clampedDx;
            w = start.Width - clampedDx;
        }

        if ((State.ResizeEdges & WindowResizeEdges.Top) != 0)
        {
            float maxTopMove = start.Height - page.MinHeight;
            float clampedDy = Math.Min(dy, maxTopMove);
            y = start.Y + clampedDy;
            h = start.Height - clampedDy;
        }

        _windowManager.ResizeEmbeddedPage(page, x, y, w, h);
    }

    private void CloseAllTransientMenus(FormigaPage rootPage)
    {
        rootPage.ActiveContextMenu?.Hide();

        if (State.ActiveComboBox is not null)
        {
            State.ActiveComboBox.IsOpen = false;
            State.ActiveComboBox = null;
        }

        if (State.ActiveDateTimePicker is not null)
        {
            State.ActiveDateTimePicker.IsOpen = false;
            State.ActiveDateTimePicker = null;
        }

        if (State.ActiveMenuBar is not null)
        {
            State.ActiveMenuBar.CloseMenu();
            State.ActiveMenuBar = null;
        }
    }

    private bool HandleInputKeyDown(FormigaInput input, uint keyCode, bool ctrlHeld, bool shiftHeld)
    {
        if (ctrlHeld && keyCode == (uint)SDL.Keycode.A)
        {
            input.SelectAll();
            return true;
        }
        if (ctrlHeld && keyCode == (uint)SDL.Keycode.V)
        {
            input.InsertText(_clipboard.GetText());
            return true;
        }
        if (ctrlHeld && keyCode == (uint)SDL.Keycode.C && (input.InputType != InputType.Password || input.IsPasswordVisible))
        {
            _clipboard.SetText(input.HasSelection ? input.SelectedText : input.Value);
            return true;
        }
        if (ctrlHeld && keyCode == (uint)SDL.Keycode.X && (input.InputType != InputType.Password || input.IsPasswordVisible))
        {
            if (input.HasSelection)
            {
                _clipboard.SetText(input.SelectedText);
                input.DeleteSelection();
            }
            return true;
        }

        switch ((SDL.Keycode)keyCode)
        {
            case SDL.Keycode.Backspace:
                input.Backspace();
                return true;
            case SDL.Keycode.Delete:
                input.Delete();
                return true;
            case SDL.Keycode.Left:
                input.MoveCaretLeft(shiftHeld);
                return true;
            case SDL.Keycode.Right:
                input.MoveCaretRight(shiftHeld);
                return true;
            case SDL.Keycode.Home:
                input.MoveCaretHome(shiftHeld);
                return true;
            case SDL.Keycode.End:
                input.MoveCaretEnd(shiftHeld);
                return true;
            case SDL.Keycode.Up when input.InputType == InputType.Numeric:
                input.IncrementNumeric();
                return true;
            case SDL.Keycode.Down when input.InputType == InputType.Numeric:
                input.DecrementNumeric();
                return true;
            case SDL.Keycode.Space:
            case SDL.Keycode.Return:
                DispatchViewEvent(input, ViewEventType.OnKeyDown, State.PointerPosition, keyCode);
                return true;
            default:
                return false;
        }
    }

    private bool HandleRichBoxKeyDown(FormigaRichBox richBox, uint keyCode, bool ctrlHeld, bool shiftHeld)
    {
        if (ctrlHeld && keyCode == (uint)SDL.Keycode.A)
        {
            richBox.SelectAll();
            return true;
        }
        if (ctrlHeld && keyCode == (uint)SDL.Keycode.V)
        {
            richBox.InsertText(_clipboard.GetText());
            return true;
        }
        if (ctrlHeld && keyCode == (uint)SDL.Keycode.C)
        {
            _clipboard.SetText(richBox.HasSelection ? richBox.SelectedText : richBox.Text);
            return true;
        }
        if (ctrlHeld && keyCode == (uint)SDL.Keycode.X)
        {
            if (richBox.HasSelection)
            {
                _clipboard.SetText(richBox.SelectedText);
                richBox.DeleteSelection();
            }
            return true;
        }

        switch ((SDL.Keycode)keyCode)
        {
            case SDL.Keycode.Backspace:
                richBox.Backspace();
                return true;
            case SDL.Keycode.Delete:
                richBox.Delete();
                return true;
            case SDL.Keycode.Return:
            case SDL.Keycode.KpEnter:
                richBox.InsertNewLine();
                return true;
            case SDL.Keycode.Left:
                richBox.MoveCaretLeft(shiftHeld);
                return true;
            case SDL.Keycode.Right:
                richBox.MoveCaretRight(shiftHeld);
                return true;
            case SDL.Keycode.Up:
                richBox.MoveCaretUp(shiftHeld);
                return true;
            case SDL.Keycode.Down:
                richBox.MoveCaretDown(shiftHeld);
                return true;
            case SDL.Keycode.Home:
                richBox.MoveCaretHome(shiftHeld);
                return true;
            case SDL.Keycode.End:
                richBox.MoveCaretEnd(shiftHeld);
                return true;
            case SDL.Keycode.Space:
                return true;
            default:
                return false;
        }
    }

    private void HandleComponentClick(FormigaView view, float screenX, float screenY)
    {
        PointF local = ScreenToContent(view, screenX, screenY);

        switch (view)
        {
            case FormigaCheckBox checkBox:
                checkBox.Toggle();
                break;

            case FormigaRadioButton radioButton:
                radioButton.Select();
                break;

            case FormigaComboBox comboBox:
                comboBox.IsOpen = !comboBox.IsOpen;
                State.ActiveComboBox = comboBox.IsOpen ? comboBox : null;
                break;

            case FormigaDateTimePicker dateTimePicker:
                dateTimePicker.IsOpen = !dateTimePicker.IsOpen;
                State.ActiveDateTimePicker = dateTimePicker.IsOpen ? dateTimePicker : null;
                break;

            case FormigaInput input:
                if (input.InputType == InputType.Password && input.ShowPasswordToggle && input.GetPasswordToggleRect().Contains(local))
                    input.TogglePasswordVisibility();
                else if (input.InputType == InputType.Numeric && input.GetNumericUpRect().Contains(local))
                    input.IncrementNumeric();
                else if (input.InputType == InputType.Numeric && input.GetNumericDownRect().Contains(local))
                    input.DecrementNumeric();
                break;

            case FormigaFilePicker filePicker:
                filePicker.OpenDialog();
                break;
        }
    }

    private bool TryHandleEmbeddedWindowPointerDown(FormigaPage parentPage, float x, float y, FormigaTheme theme, int clickCount)
    {
        float titleH = theme.TitleBarHeight;

        for (int i = parentPage.ChildPages.Count - 1; i >= 0; i--)
        {
            FormigaPage child = parentPage.ChildPages[i];
            if (!child.IsEmbeddedChild || child.IsClosed)
                continue;

            RectF outer = child.GetOuterBounds(titleH);
            RectF expandedOuter = child.Resizable && child.DisplayMode == WindowDisplayMode.Normal
                ? new RectF(outer.X - 3f, outer.Y - 3f, outer.Width + 6f, outer.Height + 6f)
                : outer;

            if (!expandedOuter.Contains(x, y))
                continue;

            parentPage.BringChildToFront(child);

            // Verifica primeiro botões de controle da barra de título (Fechar, Minimizar, Maximizar)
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
            }

            // Verifica bordas e cantos de redimensionamento quando Resize = true
            WindowResizeEdges resizeEdges = HitTestEmbeddedResizeEdges(child, x, y, titleH);
            if (resizeEdges != WindowResizeEdges.None)
            {
                State.ResizingEmbeddedPage = child;
                State.ResizeEdges = resizeEdges;
                State.ResizeStartPointer = new PointF(x, y);
                State.ResizeStartBounds = new RectF(child.X, child.Y, child.Width, child.Height);
                UpdateFocus(null, State.PointerPosition);
                return true;
            }

            if (titleRect.Contains(x, y))
            {
                State.DraggingEmbeddedPage = child;
                State.DragOffset = new PointF(x - child.X, y - child.Y);
                UpdateFocus(null, State.PointerPosition);
                return true;
            }

            if (child.DisplayMode == WindowDisplayMode.Minimized)
                return true;

            if (TryHandleEmbeddedWindowPointerDown(child, x, y, theme, clickCount))
                return true;

            if (TryHandlePanelScrollbarPointerDown(child, x, y))
                return true;

            FormigaView? childView = HitTestOwnViews(child, x, y);
            ActivatePointerDownOnView(child, childView, State.PointerPosition, clickCount);
            return true;
        }

        return false;
    }

    private void ActivatePointerDownOnView(FormigaPage ownerPage, FormigaView? view, PointF pointer, int clickCount)
    {
        if (view is not null && view.IsEnabled && view.IsVisible)
        {
            if (view.CanFocus)
                UpdateFocus(view, pointer);
            else
                UpdateFocus(null, pointer);

            PointF local = ScreenToContent(view, pointer.X, pointer.Y);
            bool isDoubleClick = clickCount >= 2 ||
                (ReferenceEquals(State.LastClickView, view) && (DateTimeOffset.UtcNow - State.LastClickTimeUtc) <= DoubleClickThreshold);
            State.LastClickView = view;
            State.LastClickTimeUtc = DateTimeOffset.UtcNow;

            // MenuBar: botões de controle de janela (Minimizar/Maximizar/Fechar), menus suspensos e duplo clique na área arrastável
            if (view is FormigaMenuBar menuBar)
            {
                MenuBarWindowButton winBtn = menuBar.HitTestWindowButton(local.X, local.Y);
                if (winBtn != MenuBarWindowButton.None)
                {
                    menuBar.CloseMenu();
                    if (ReferenceEquals(State.ActiveMenuBar, menuBar))
                        State.ActiveMenuBar = null;

                    menuBar.PressedWindowButton = winBtn;
                    menuBar.IsPressed = true;
                    State.PressedView = menuBar;
                    menuBar.Invalidate();
                    return;
                }

                int topIdx = menuBar.HitTestTopItem(local.X, local.Y);
                if (topIdx >= 0 && menuBar.Items[topIdx].IsEnabled)
                {
                    MenuBarItem item = menuBar.Items[topIdx];
                    if (item.Options.Count > 0)
                    {
                        if (menuBar.OpenMenuIndex == topIdx)
                        {
                            menuBar.CloseMenu();
                            State.ActiveMenuBar = null;
                        }
                        else
                        {
                            menuBar.OpenMenu(topIdx);
                            State.ActiveMenuBar = menuBar;
                        }
                    }
                    else
                    {
                        menuBar.CloseMenu();
                        State.ActiveMenuBar = null;
                        item.OnClick?.Invoke();
                    }
                    return;
                }

                if (menuBar.IsDragRegion(local.X, local.Y))
                {
                    if (isDoubleClick)
                    {
                        _windowManager.ToggleMaximizePage(menuBar.OwnerPage ?? ownerPage);
                    }
                    return;
                }
            }

            // ToolBar registra item pressionado
            if (view is FormigaToolBar toolBar)
            {
                int itemIdx = toolBar.HitTestItem(local.X, local.Y);
                if (itemIdx >= 0 && toolBar.Items[itemIdx].IsEnabled)
                {
                    toolBar.PressedItemIndex = itemIdx;
                    toolBar.Invalidate();
                }
            }

            // Input / TextBox: posiciona cursor no caractere clicado, duplo clique seleciona tudo e arraste seleciona trecho
            if (view is FormigaInput input)
            {
                bool onAuxiliaryButton =
                    (input.InputType == InputType.Password && input.ShowPasswordToggle && input.GetPasswordToggleRect().Contains(local)) ||
                    (input.InputType == InputType.Numeric && (input.GetNumericUpRect().Contains(local) || input.GetNumericDownRect().Contains(local)));

                if (!onAuxiliaryButton)
                {
                    if (isDoubleClick)
                    {
                        input.SelectAll();
                    }
                    else
                    {
                        int charIdx = input.GetCharIndexAtX(local.X, _themeManager.CurrentTheme);
                        input.SetCaretAndSelection(charIdx, extendSelection: false);
                        State.SelectingTextView = input;
                    }

                    State.PressedView = input;
                    input.IsPressed = true;
                    return;
                }
            }

            // RichBox: scrollbar vertical arrastável OU seleção de texto por clique e arraste / duplo clique
            if (view is FormigaRichBox richBox)
            {
                if (richBox.HasVerticalScrollbar && richBox.GetVerticalScrollbarTrackRect().Contains(local))
                {
                    StartRichBoxScrollbarDrag(richBox, pointer.Y, local.Y);
                    return;
                }

                if (isDoubleClick)
                {
                    richBox.SelectAll();
                }
                else
                {
                    int charIdx = richBox.GetCharIndexAtPoint(local.X, local.Y, _themeManager.CurrentTheme);
                    richBox.SetCaretAndSelection(charIdx, extendSelection: false);
                    State.SelectingTextView = richBox;
                }

                State.PressedView = richBox;
                richBox.IsPressed = true;
                return;
            }

            // Slider responde imediatamente a clique na trilha, nos botões -/+ e inicia arraste
            if (view is FormigaSlider slider && !(_devModeManager is { IsEnabled: true } && !ownerPage.IsDevToolWindow))
            {
                if (slider.ShowStepButtons && slider.GetDecrementButtonRect().Contains(local))
                {
                    slider.Decrement();
                    return;
                }
                if (slider.ShowStepButtons && slider.GetIncrementButtonRect().Contains(local))
                {
                    slider.Increment();
                    return;
                }

                slider.SetValueFromPointerX(local.X);
                slider.IsPressed = true;
                State.DraggingSlider = slider;
                State.PressedView = slider;
                return;
            }

            // Lista: barra de rolagem vertical ou seleção de item (com suporte a duplo clique e multi-seleção)
            if (view is FormigaList list && !(_devModeManager is { IsEnabled: true } && !ownerPage.IsDevToolWindow))
            {
                if (list.HasVerticalScrollbar && list.GetVerticalScrollbarTrackRect().Contains(local))
                {
                    StartListScrollbarDrag(list, pointer.Y, local.Y);
                    return;
                }

                int itemIdx = list.HitTestItem(local.X, local.Y);
                if (itemIdx >= 0)
                {
                    list.SelectIndex(itemIdx, toggleInMultiMode: list.SelectionMode == ListSelectionMode.Multiple);
                    if (isDoubleClick)
                        list.RaiseItemDoubleClick(itemIdx);
                }
            }

            // Barra Lateral: botões de fixação/recolher no cabeçalho, arraste em modo Flutuante ou clique em item
            if (view is FormigaSideBar sideBar && !(_devModeManager is { IsEnabled: true } && !ownerPage.IsDevToolWindow))
            {
                SideBarHeaderAction action = sideBar.HitTestHeaderAction(local.X, local.Y);
                if (action != SideBarHeaderAction.None)
                {
                    sideBar.ExecuteHeaderAction(action);
                    if (sideBar.OwnerPage is not null)
                        _windowManager.RecalculateLayout(sideBar.OwnerPage);
                    return;
                }

                if (sideBar.IsPointInFloatingDragHeader(local.X, local.Y))
                {
                    State.DraggingSideBar = sideBar;
                    State.SideBarDragOffset = new PointF(local.X - sideBar.Bounds.X, local.Y - sideBar.Bounds.Y);
                    return;
                }

                int sbItemIdx = sideBar.HitTestItem(local.X, local.Y);
                if (sbItemIdx >= 0)
                {
                    sideBar.SelectItem(sbItemIdx);
                    return;
                }
            }

            // Agrupamento de Guias: fechar guia ou alternar guia ativa (Horizontal/Vertical)
            if (view is FormigaTabGroup tabGroup && !(_devModeManager is { IsEnabled: true } && !ownerPage.IsDevToolWindow))
            {
                int closeIdx = tabGroup.HitTestTabCloseButton(local.X, local.Y);
                if (closeIdx >= 0)
                {
                    tabGroup.CloseTab(closeIdx);
                    if (tabGroup.OwnerPage is not null)
                        _windowManager.RecalculateLayout(tabGroup.OwnerPage);
                    return;
                }

                int tabIdx = tabGroup.HitTestTabHeader(local.X, local.Y);
                if (tabIdx >= 0)
                {
                    tabGroup.SelectTab(tabIdx);
                    if (tabGroup.OwnerPage is not null)
                        _windowManager.RecalculateLayout(tabGroup.OwnerPage);
                    return;
                }
            }

            // Visão de Tabela: barras de rolagem X/Y, ordenação por cabeçalho ou seleção de linha/célula
            if (view is FormigaTableView tableView && !(_devModeManager is { IsEnabled: true } && !ownerPage.IsDevToolWindow))
            {
                if (tableView.HasVerticalScrollbar && tableView.GetVerticalScrollbarTrackRect().Contains(local))
                {
                    StartTableScrollbarDrag(tableView, horizontal: false, pointer.Y, local.Y);
                    return;
                }

                if (tableView.HasHorizontalScrollbar && tableView.GetHorizontalScrollbarTrackRect().Contains(local))
                {
                    StartTableScrollbarDrag(tableView, horizontal: true, pointer.X, local.X);
                    return;
                }

                int headerCol = tableView.HitTestHeaderColumn(local.X, local.Y);
                if (headerCol >= 0)
                {
                    tableView.HandleHeaderClick(headerCol);
                    return;
                }

                var (rowIdx, colIdx) = tableView.HitTestCell(local.X, local.Y);
                if (rowIdx >= 0)
                {
                    tableView.SelectRow(rowIdx, colIdx);
                }
            }

            // TreeView: barra de rolagem ou clique no nível para encolher/revelar
            if (view is FormigaTreeView treeView && !(_devModeManager is { IsEnabled: true } && !ownerPage.IsDevToolWindow))
            {
                if (treeView.HasVerticalScrollbar && treeView.GetVerticalScrollbarTrackRect().Contains(local))
                {
                    StartTreeScrollbarDrag(treeView, pointer.Y, local.Y);
                    return;
                }

                int rowIdx = treeView.HitTestVisibleRow(local.X, local.Y);
                if (rowIdx >= 0)
                {
                    treeView.HandleRowClick(rowIdx, local.X, local.Y, isDoubleClick);
                    return;
                }
            }

            // WebBrowser: barra de rolagem, controles de navegação, caixa de URL ou clique em link renderizado
            if (view is FormigaWebBrowser webBrowser && !(_devModeManager is { IsEnabled: true } && !ownerPage.IsDevToolWindow))
            {
                if (webBrowser.HasVerticalScrollbar && webBrowser.GetVerticalScrollbarTrackRect().Contains(local))
                {
                    StartWebBrowserScrollbarDrag(webBrowser, pointer.Y, local.Y);
                    return;
                }

                WebBrowserAction navAction = webBrowser.HitTestNavigationAction(local.X, local.Y);
                if (navAction != WebBrowserAction.None)
                {
                    webBrowser.IsAddressFocused = false;
                    switch (navAction)
                    {
                        case WebBrowserAction.Back: webBrowser.GoBack(); break;
                        case WebBrowserAction.Forward: webBrowser.GoForward(); break;
                        case WebBrowserAction.Reload: webBrowser.Reload(); break;
                        case WebBrowserAction.Go: webBrowser.NavigateFromAddressBar(); break;
                        case WebBrowserAction.OpenExternal: webBrowser.OpenInExternalBrowser(); break;
                    }
                    return;
                }

                if (webBrowser.IsPointInAddressBar(local.X, local.Y))
                {
                    webBrowser.IsAddressFocused = true;
                    return;
                }

                webBrowser.IsAddressFocused = false;
                string? linkHref = webBrowser.HitTestLink(local.X, local.Y);
                if (!string.IsNullOrWhiteSpace(linkHref))
                {
                    webBrowser.HandleLinkClick(linkHref);
                    return;
                }
            }

            // Gráfico interativo: clique seleciona barra, fatia de pizza ou ponto (linha/dispersão)
            if (view is FormigaChart chart && !(_devModeManager is { IsEnabled: true } && !ownerPage.IsDevToolWindow))
            {
                chart.HandleElementClickAt(local.X, local.Y, pointer);
                return;
            }

            // Filtro de gráficos: clique em chips de categoria, faixa mínima ou botão limpar
            if (view is FormigaChartFilter chartFilter && !(_devModeManager is { IsEnabled: true } && !ownerPage.IsDevToolWindow))
            {
                if (chartFilter.HandleClickAt(local.X, local.Y))
                    return;
            }

            State.PressedView = view;
            view.IsPressed = true;

            bool isDevDragMode = _devModeManager is { IsEnabled: true } && !ownerPage.IsDevToolWindow;
            if (isDevDragMode)
            {
                State.DevDragCandidateView = view;
                State.DevDragStartPointer = pointer;
                State.DevDragStartLayout = new PointF(view.Layout.X, view.Layout.Y);
                State.IsDevDraggingView = false;
            }
            else if (view is FormigaCardList cardList)
            {
                int cardIdx = cardList.HitTestCard(local.X, local.Y);
                if (cardIdx >= 0 && cardIdx < cardList.Cards.Count)
                {
                    cardList.SelectedIndex = cardIdx;
                    if (cardList.AllowDragOut)
                    {
                        State.DragCandidateView = cardList;
                        State.DraggingCardSourceList = cardList;
                        State.DraggingCard = cardList.Cards[cardIdx];
                        State.DraggingCardIndex = cardIdx;
                        State.DragStartPointer = pointer;
                        State.DragCurrentPointer = pointer;
                        State.IsDraggingItem = false;
                    }
                }
            }
            else if (view.IsDraggable)
            {
                State.DragCandidateView = view;
                State.DraggingCardSourceList = null;
                State.DraggingCard = null;
                State.DraggingCardIndex = -1;
                State.DragStartPointer = pointer;
                State.DragCurrentPointer = pointer;
                State.IsDraggingItem = false;
            }
        }
        else
        {
            UpdateFocus(null, pointer);
            State.PressedView = null;
            State.DevDragCandidateView = null;
            State.IsDevDraggingView = false;
            ClearDragCandidate();
        }
    }

    private bool TryHandlePanelScrollbarPointerDown(FormigaPage page, float screenX, float screenY)
    {
        for (int i = page.Views.Count - 1; i >= 0; i--)
        {
            FormigaView view = page.Views[i];
            if (view is FormigaPanel panel && TryHandleScrollbarInPanel(panel, screenX, screenY, screenX, screenY))
                return true;
            if (view is FormigaTabGroup tabGroup
                && tabGroup.SelectedTab is { ContentPanel: { IsDisposed: false, IsVisible: true } tabPanel }
                && TryHandleScrollbarInPanel(tabPanel, screenX, screenY, screenX, screenY))
                return true;
        }

        return false;
    }

    private bool TryHandleScrollbarInPanel(FormigaPanel panel, float screenX, float screenY, float localX, float localY)
    {
        if (panel.IsDisposed || !panel.IsVisible || !panel.Bounds.Contains(localX, localY))
            return false;

        // Testa primeiro painéis filhos aninhados e painéis de guias ativas
        if (panel.GetViewportRect().Contains(localX, localY))
        {
            float cx = localX + panel.ScrollX;
            float cy = localY + panel.ScrollY;
            for (int i = panel.Children.Count - 1; i >= 0; i--)
            {
                FormigaView child = panel.Children[i];
                if (child is FormigaPanel childPanel && TryHandleScrollbarInPanel(childPanel, screenX, screenY, cx, cy))
                    return true;
                if (child is FormigaTabGroup childTabs
                    && childTabs.SelectedTab is { ContentPanel: { IsDisposed: false, IsVisible: true } tabPanel }
                    && TryHandleScrollbarInPanel(tabPanel, screenX, screenY, cx, cy))
                    return true;
            }
        }

        // Barra de rolagem vertical: clicar no thumb OU clicar e segurar em qualquer ponto da trilha inicia arraste contínuo
        if (panel.HasVerticalScrollbar && panel.GetVerticalScrollbarTrackRect().Contains(localX, localY))
        {
            RectF track = panel.GetVerticalScrollbarTrackRect();
            RectF thumb = panel.GetVerticalScrollbarThumbRect();

            if (!thumb.Contains(localX, localY))
            {
                float travel = Math.Max(1f, track.Height - 4f - thumb.Height);
                float targetThumbTop = Math.Clamp(localY - (thumb.Height * 0.5f) - (track.Y + 2f), 0f, travel);
                panel.ScrollY = (targetThumbTop / travel) * panel.MaxScrollY;
            }

            State.DraggingScrollbarPanel = panel;
            State.DraggingHorizontalScrollbar = false;
            State.ScrollbarDragStartPointer = screenY;
            State.ScrollbarDragStartScroll = panel.ScrollY;
            return true;
        }

        // Barra de rolagem horizontal: clicar no thumb OU clicar e segurar em qualquer ponto da trilha inicia arraste contínuo
        if (panel.HasHorizontalScrollbar && panel.GetHorizontalScrollbarTrackRect().Contains(localX, localY))
        {
            RectF track = panel.GetHorizontalScrollbarTrackRect();
            RectF thumb = panel.GetHorizontalScrollbarThumbRect();

            if (!thumb.Contains(localX, localY))
            {
                float travel = Math.Max(1f, track.Width - 4f - thumb.Width);
                float targetThumbLeft = Math.Clamp(localX - (thumb.Width * 0.5f) - (track.X + 2f), 0f, travel);
                panel.ScrollX = (targetThumbLeft / travel) * panel.MaxScrollX;
            }

            State.DraggingScrollbarPanel = panel;
            State.DraggingHorizontalScrollbar = true;
            State.ScrollbarDragStartPointer = screenX;
            State.ScrollbarDragStartScroll = panel.ScrollX;
            return true;
        }

        return false;
    }

    private void StartRichBoxScrollbarDrag(FormigaRichBox richBox, float screenY, float localY)
    {
        RectF track = richBox.GetVerticalScrollbarTrackRect();
        RectF thumb = richBox.GetVerticalScrollbarThumbRect();

        if (!thumb.Contains(thumb.CenterX, localY))
        {
            float travel = Math.Max(1f, track.Height - thumb.Height);
            float targetTop = Math.Clamp(localY - (thumb.Height * 0.5f) - track.Y, 0f, travel);
            richBox.ScrollY = (targetTop / travel) * richBox.MaxScrollY;
        }

        State.DraggingRichBoxScrollbar = richBox;
        State.ScrollbarDragStartPointer = screenY;
        State.ScrollbarDragStartScroll = richBox.ScrollY;
    }

    private void UpdateRichBoxScrollbarDrag(FormigaRichBox richBox, float screenY)
    {
        RectF track = richBox.GetVerticalScrollbarTrackRect();
        RectF thumb = richBox.GetVerticalScrollbarThumbRect();
        float travel = Math.Max(1f, track.Height - thumb.Height);
        float delta = screenY - State.ScrollbarDragStartPointer;
        richBox.ScrollY = State.ScrollbarDragStartScroll + (delta / travel) * richBox.MaxScrollY;
    }

    private void StartListScrollbarDrag(FormigaList list, float screenY, float localY)
    {
        RectF track = list.GetVerticalScrollbarTrackRect();
        RectF thumb = list.GetVerticalScrollbarThumbRect();

        if (!thumb.Contains(thumb.CenterX, localY))
        {
            float travel = Math.Max(1f, track.Height - 4f - thumb.Height);
            float targetTop = Math.Clamp(localY - (thumb.Height * 0.5f) - (track.Y + 2f), 0f, travel);
            list.ScrollY = (targetTop / travel) * list.MaxScrollY;
        }

        State.DraggingListScrollbar = list;
        State.ScrollbarDragStartPointer = screenY;
        State.ScrollbarDragStartScroll = list.ScrollY;
    }

    private void UpdateListScrollbarDrag(FormigaList list, float screenY)
    {
        RectF track = list.GetVerticalScrollbarTrackRect();
        RectF thumb = list.GetVerticalScrollbarThumbRect();
        float travel = Math.Max(1f, track.Height - 4f - thumb.Height);
        float delta = screenY - State.ScrollbarDragStartPointer;
        list.ScrollY = State.ScrollbarDragStartScroll + (delta / travel) * list.MaxScrollY;
    }

    private void StartTableScrollbarDrag(FormigaTableView table, bool horizontal, float screenCoord, float localCoord)
    {
        if (horizontal)
        {
            RectF track = table.GetHorizontalScrollbarTrackRect();
            RectF thumb = table.GetHorizontalScrollbarThumbRect();
            if (!thumb.Contains(localCoord, thumb.CenterY))
            {
                float travel = Math.Max(1f, track.Width - 4f - thumb.Width);
                float targetLeft = Math.Clamp(localCoord - (thumb.Width * 0.5f) - (track.X + 2f), 0f, travel);
                table.ScrollX = (targetLeft / travel) * table.MaxScrollX;
            }
            State.ScrollbarDragStartScroll = table.ScrollX;
        }
        else
        {
            RectF track = table.GetVerticalScrollbarTrackRect();
            RectF thumb = table.GetVerticalScrollbarThumbRect();
            if (!thumb.Contains(thumb.CenterX, localCoord))
            {
                float travel = Math.Max(1f, track.Height - 4f - thumb.Height);
                float targetTop = Math.Clamp(localCoord - (thumb.Height * 0.5f) - (track.Y + 2f), 0f, travel);
                table.ScrollY = (targetTop / travel) * table.MaxScrollY;
            }
            State.ScrollbarDragStartScroll = table.ScrollY;
        }

        State.DraggingTableScrollbar = table;
        State.DraggingHorizontalScrollbar = horizontal;
        State.ScrollbarDragStartPointer = screenCoord;
    }

    private void StartTreeScrollbarDrag(FormigaTreeView tree, float screenY, float localY)
    {
        RectF track = tree.GetVerticalScrollbarTrackRect();
        RectF thumb = tree.GetVerticalScrollbarThumbRect();

        if (!thumb.Contains(thumb.CenterX, localY))
        {
            float travel = Math.Max(1f, track.Height - 4f - thumb.Height);
            float targetTop = Math.Clamp(localY - (thumb.Height * 0.5f) - (track.Y + 2f), 0f, travel);
            tree.ScrollY = (targetTop / travel) * tree.MaxScrollY;
        }

        State.DraggingTreeScrollbar = tree;
        State.ScrollbarDragStartPointer = screenY;
        State.ScrollbarDragStartScroll = tree.ScrollY;
    }

    private void UpdateTreeScrollbarDrag(FormigaTreeView tree, float screenY)
    {
        RectF track = tree.GetVerticalScrollbarTrackRect();
        RectF thumb = tree.GetVerticalScrollbarThumbRect();
        float travel = Math.Max(1f, track.Height - 4f - thumb.Height);
        float delta = screenY - State.ScrollbarDragStartPointer;
        tree.ScrollY = State.ScrollbarDragStartScroll + (delta / travel) * tree.MaxScrollY;
    }

    private void StartWebBrowserScrollbarDrag(FormigaWebBrowser browser, float screenY, float localY)
    {
        RectF track = browser.GetVerticalScrollbarTrackRect();
        RectF thumb = browser.GetVerticalScrollbarThumbRect();

        if (!thumb.Contains(thumb.CenterX, localY))
        {
            float travel = Math.Max(1f, track.Height - 4f - thumb.Height);
            float targetTop = Math.Clamp(localY - (thumb.Height * 0.5f) - (track.Y + 2f), 0f, travel);
            browser.ScrollY = (targetTop / travel) * browser.MaxScrollY;
        }

        State.DraggingWebBrowserScrollbar = browser;
        State.ScrollbarDragStartPointer = screenY;
        State.ScrollbarDragStartScroll = browser.ScrollY;
    }

    private void UpdateWebBrowserScrollbarDrag(FormigaWebBrowser browser, float screenY)
    {
        RectF track = browser.GetVerticalScrollbarTrackRect();
        RectF thumb = browser.GetVerticalScrollbarThumbRect();
        float travel = Math.Max(1f, track.Height - 4f - thumb.Height);
        float delta = screenY - State.ScrollbarDragStartPointer;
        browser.ScrollY = State.ScrollbarDragStartScroll + (delta / travel) * browser.MaxScrollY;
    }

    private void UpdateTableScrollbarDrag(FormigaTableView table, float screenX, float screenY)
    {
        if (State.DraggingHorizontalScrollbar)
        {
            RectF track = table.GetHorizontalScrollbarTrackRect();
            RectF thumb = table.GetHorizontalScrollbarThumbRect();
            float travel = Math.Max(1f, track.Width - 4f - thumb.Width);
            float delta = screenX - State.ScrollbarDragStartPointer;
            table.ScrollX = State.ScrollbarDragStartScroll + (delta / travel) * table.MaxScrollX;
        }
        else
        {
            RectF track = table.GetVerticalScrollbarTrackRect();
            RectF thumb = table.GetVerticalScrollbarThumbRect();
            float travel = Math.Max(1f, track.Height - 4f - thumb.Height);
            float delta = screenY - State.ScrollbarDragStartPointer;
            table.ScrollY = State.ScrollbarDragStartScroll + (delta / travel) * table.MaxScrollY;
        }
    }

    private RectF ResolveSideBarContainerRect(FormigaSideBar sideBar, FormigaPage fallbackPage)
    {
        if (sideBar.ParentPanel is not null)
        {
            FormigaPanel p = sideBar.ParentPanel;
            return new RectF(
                p.Bounds.X + p.Layout.Padding.Left,
                p.Bounds.Y + p.Layout.Padding.Top,
                Math.Max(40f, p.Bounds.Width - p.Layout.Padding.Horizontal),
                Math.Max(40f, p.Bounds.Height - p.Layout.Padding.Vertical));
        }

        FormigaPage owner = sideBar.OwnerPage ?? fallbackPage;
        return owner.GetClientRect(_themeManager.CurrentTheme.TitleBarHeight);
    }

    private void UpdateScrollbarDrag(FormigaPanel panel, float screenX, float screenY)
    {
        if (State.DraggingHorizontalScrollbar)
        {
            RectF track = panel.GetHorizontalScrollbarTrackRect();
            RectF thumb = panel.GetHorizontalScrollbarThumbRect();
            float travel = Math.Max(1f, track.Width - 4f - thumb.Width);
            float delta = screenX - State.ScrollbarDragStartPointer;
            panel.ScrollX = State.ScrollbarDragStartScroll + (delta / travel) * panel.MaxScrollX;
        }
        else
        {
            RectF track = panel.GetVerticalScrollbarTrackRect();
            RectF thumb = panel.GetVerticalScrollbarThumbRect();
            float travel = Math.Max(1f, track.Height - 4f - thumb.Height);
            float delta = screenY - State.ScrollbarDragStartPointer;
            panel.ScrollY = State.ScrollbarDragStartScroll + (delta / travel) * panel.MaxScrollY;
        }
    }

    private static void UpdatePanelScrollbarHover(FormigaPage page, float x, float y)
    {
        foreach (FormigaView view in page.EnumerateAllViews())
        {
            if (view is FormigaPanel panel)
            {
                PointF local = ScreenToContent(panel, x, y);
                bool vHover = panel.HasVerticalScrollbar && panel.GetVerticalScrollbarTrackRect().Contains(local);
                bool hHover = panel.HasHorizontalScrollbar && panel.GetHorizontalScrollbarTrackRect().Contains(local);
                if (panel.IsVerticalScrollbarHovered != vHover || panel.IsHorizontalScrollbarHovered != hHover)
                {
                    panel.IsVerticalScrollbarHovered = vHover;
                    panel.IsHorizontalScrollbarHovered = hHover;
                    panel.Invalidate();
                }
            }
        }

        foreach (FormigaPage child in page.ChildPages)
        {
            if (child.IsEmbeddedChild && !child.IsClosed)
                UpdatePanelScrollbarHover(child, x, y);
        }
    }

    private static void UpdateSubControlHover(FormigaPage rootPage, FormigaView? hitView, float x, float y)
    {
        foreach (FormigaPage page in EnumerateVisiblePages(rootPage))
        {
            foreach (FormigaView view in page.EnumerateAllViews())
            {
                if (view is FormigaMenuBar mb)
                {
                    PointF mbLocal = ReferenceEquals(hitView, mb) ? ScreenToContent(mb, x, y) : default;
                    int nextTop = ReferenceEquals(hitView, mb)
                        ? mb.HitTestTopItem(mbLocal.X, mbLocal.Y)
                        : -1;
                    MenuBarWindowButton nextWinBtn = ReferenceEquals(hitView, mb)
                        ? mb.HitTestWindowButton(mbLocal.X, mbLocal.Y)
                        : MenuBarWindowButton.None;

                    if (mb.HoveredTopIndex != nextTop || mb.HoveredWindowButton != nextWinBtn)
                    {
                        mb.HoveredTopIndex = nextTop;
                        mb.HoveredWindowButton = nextWinBtn;
                        mb.Invalidate();
                    }
                }
                else if (view is FormigaToolBar tb)
                {
                    int nextItem = ReferenceEquals(hitView, tb)
                        ? tb.HitTestItem(ScreenToContent(tb, x, y).X, ScreenToContent(tb, x, y).Y)
                        : -1;
                    if (tb.HoveredItemIndex != nextItem)
                    {
                        tb.HoveredItemIndex = nextItem;
                        tb.Invalidate();
                    }
                }
                else if (view is FormigaCardList cardList)
                {
                    int nextCard = ReferenceEquals(hitView, cardList)
                        ? cardList.HitTestCard(ScreenToContent(cardList, x, y).X, ScreenToContent(cardList, x, y).Y)
                        : -1;
                    if (cardList.HoveredCardIndex != nextCard)
                    {
                        cardList.HoveredCardIndex = nextCard;
                        cardList.Invalidate();
                    }
                }
                else if (view is FormigaList list)
                {
                    PointF listLocal = ReferenceEquals(hitView, list) ? ScreenToContent(list, x, y) : default;
                    int nextItem = ReferenceEquals(hitView, list) ? list.HitTestItem(listLocal.X, listLocal.Y) : -1;
                    bool nextSb = ReferenceEquals(hitView, list) && list.HasVerticalScrollbar && list.GetVerticalScrollbarTrackRect().Contains(listLocal);
                    if (list.HoveredItemIndex != nextItem || list.IsVerticalScrollbarHovered != nextSb)
                    {
                        list.HoveredItemIndex = nextItem;
                        list.IsVerticalScrollbarHovered = nextSb;
                        list.Invalidate();
                    }
                }
                else if (view is FormigaSideBar sideBar)
                {
                    PointF sbLocal = ReferenceEquals(hitView, sideBar) ? ScreenToContent(sideBar, x, y) : default;
                    int nextItem = ReferenceEquals(hitView, sideBar) ? sideBar.HitTestItem(sbLocal.X, sbLocal.Y) : -1;
                    SideBarHeaderAction nextAction = ReferenceEquals(hitView, sideBar)
                        ? sideBar.HitTestHeaderAction(sbLocal.X, sbLocal.Y)
                        : SideBarHeaderAction.None;
                    if (sideBar.HoveredItemIndex != nextItem || sideBar.HoveredHeaderAction != nextAction)
                    {
                        sideBar.HoveredItemIndex = nextItem;
                        sideBar.HoveredHeaderAction = nextAction;
                        sideBar.Invalidate();
                    }
                }
                else if (view is FormigaTabGroup tabGroup)
                {
                    PointF tgLocal = ReferenceEquals(hitView, tabGroup) ? ScreenToContent(tabGroup, x, y) : default;
                    int nextTab = ReferenceEquals(hitView, tabGroup) ? tabGroup.HitTestTabHeader(tgLocal.X, tgLocal.Y) : -1;
                    int nextClose = ReferenceEquals(hitView, tabGroup) ? tabGroup.HitTestTabCloseButton(tgLocal.X, tgLocal.Y) : -1;
                    if (tabGroup.HoveredTabIndex != nextTab || tabGroup.HoveredCloseTabIndex != nextClose)
                    {
                        tabGroup.HoveredTabIndex = nextTab;
                        tabGroup.HoveredCloseTabIndex = nextClose;
                        tabGroup.Invalidate();
                    }
                }
                else if (view is FormigaTableView tableView)
                {
                    PointF tblLocal = ReferenceEquals(hitView, tableView) ? ScreenToContent(tableView, x, y) : default;
                    int nextHeader = ReferenceEquals(hitView, tableView) ? tableView.HitTestHeaderColumn(tblLocal.X, tblLocal.Y) : -1;
                    int nextRow = ReferenceEquals(hitView, tableView) ? tableView.HitTestCell(tblLocal.X, tblLocal.Y).RowIndex : -1;
                    bool nextV = ReferenceEquals(hitView, tableView) && tableView.HasVerticalScrollbar && tableView.GetVerticalScrollbarTrackRect().Contains(tblLocal);
                    bool nextH = ReferenceEquals(hitView, tableView) && tableView.HasHorizontalScrollbar && tableView.GetHorizontalScrollbarTrackRect().Contains(tblLocal);
                    if (tableView.HoveredHeaderIndex != nextHeader
                        || tableView.HoveredRowIndex != nextRow
                        || tableView.IsVerticalScrollbarHovered != nextV
                        || tableView.IsHorizontalScrollbarHovered != nextH)
                    {
                        tableView.HoveredHeaderIndex = nextHeader;
                        tableView.HoveredRowIndex = nextRow;
                        tableView.IsVerticalScrollbarHovered = nextV;
                        tableView.IsHorizontalScrollbarHovered = nextH;
                        tableView.Invalidate();
                    }
                }
                else if (view is FormigaTreeView treeView)
                {
                    PointF treeLocal = ReferenceEquals(hitView, treeView) ? ScreenToContent(treeView, x, y) : default;
                    int nextRow = ReferenceEquals(hitView, treeView) ? treeView.HitTestVisibleRow(treeLocal.X, treeLocal.Y) : -1;
                    bool nextSb = ReferenceEquals(hitView, treeView) && treeView.HasVerticalScrollbar && treeView.GetVerticalScrollbarTrackRect().Contains(treeLocal);
                    if (treeView.HoveredVisibleIndex != nextRow || treeView.IsVerticalScrollbarHovered != nextSb)
                    {
                        treeView.HoveredVisibleIndex = nextRow;
                        treeView.IsVerticalScrollbarHovered = nextSb;
                        treeView.Invalidate();
                    }
                }
                else if (view is FormigaWebBrowser webBrowser)
                {
                    PointF wbLocal = ReferenceEquals(hitView, webBrowser) ? ScreenToContent(webBrowser, x, y) : default;
                    WebBrowserAction nextAction = ReferenceEquals(hitView, webBrowser) ? webBrowser.HitTestNavigationAction(wbLocal.X, wbLocal.Y) : WebBrowserAction.None;
                    string? nextLink = ReferenceEquals(hitView, webBrowser) ? webBrowser.HitTestLink(wbLocal.X, wbLocal.Y) : null;
                    bool nextSb = ReferenceEquals(hitView, webBrowser) && webBrowser.HasVerticalScrollbar && webBrowser.GetVerticalScrollbarTrackRect().Contains(wbLocal);
                    if (webBrowser.HoveredAction != nextAction
                        || !string.Equals(webBrowser.HoveredLinkHref, nextLink, StringComparison.OrdinalIgnoreCase)
                        || webBrowser.IsVerticalScrollbarHovered != nextSb)
                    {
                        webBrowser.HoveredAction = nextAction;
                        webBrowser.HoveredLinkHref = nextLink;
                        webBrowser.IsVerticalScrollbarHovered = nextSb;
                        webBrowser.Invalidate();
                    }
                }
                else if (view is FormigaChart chart)
                {
                    int nextElem = ReferenceEquals(hitView, chart)
                        ? chart.HitTestElement(ScreenToContent(chart, x, y).X, ScreenToContent(chart, x, y).Y)
                        : -1;
                    if (chart.HoveredElementIndex != nextElem)
                    {
                        chart.HoveredElementIndex = nextElem;
                        chart.Invalidate();
                    }
                }
                else if (view is FormigaChartFilter chartFilter)
                {
                    string? nextKey = ReferenceEquals(hitView, chartFilter)
                        ? chartFilter.HitTestChipKey(ScreenToContent(chartFilter, x, y).X, ScreenToContent(chartFilter, x, y).Y)
                        : null;
                    if (!string.Equals(chartFilter.HoveredChipKey, nextKey, StringComparison.Ordinal))
                    {
                        chartFilter.HoveredChipKey = nextKey;
                        chartFilter.Invalidate();
                    }
                }
            }
        }
    }

    private static IEnumerable<FormigaPage> EnumerateVisiblePages(FormigaPage root)
    {
        yield return root;
        foreach (FormigaPage child in root.ChildPages)
        {
            if (child.IsEmbeddedChild && !child.IsClosed)
            {
                foreach (FormigaPage sub in EnumerateVisiblePages(child))
                    yield return sub;
            }
        }
    }

    private FormigaView? HitTestView(FormigaPage page, float x, float y)
    {
        float titleH = _themeManager.CurrentTheme.TitleBarHeight;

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
            FormigaView? hit = HitTestViewRecursive(view, x, y);
            if (hit is not null)
                return hit;
        }

        return null;
    }

    private static FormigaView? HitTestViewRecursive(FormigaView view, float x, float y)
    {
        if (view.IsDisposed || !view.IsVisible)
            return null;

        if (view is FormigaPanel panel)
        {
            if (!panel.Bounds.Contains(x, y) && panel.ClipsContent)
                return null;

            bool insideViewport = !panel.ClipsContent || panel.GetViewportRect().Contains(x, y);
            if (insideViewport && panel.Children.Count > 0)
            {
                float cx = x + panel.ScrollX;
                float cy = y + panel.ScrollY;
                for (int i = panel.Children.Count - 1; i >= 0; i--)
                {
                    FormigaView? childHit = HitTestViewRecursive(panel.Children[i], cx, cy);
                    if (childHit is not null)
                        return childHit;
                }
            }

            return panel.Bounds.Contains(x, y) ? panel : null;
        }

        if (view is FormigaSideBar sideBar)
        {
            if (!sideBar.Bounds.Contains(x, y))
                return null;

            if (!sideBar.IsCollapsed && sideBar.Children.Count > 0)
            {
                for (int i = sideBar.Children.Count - 1; i >= 0; i--)
                {
                    FormigaView? childHit = HitTestViewRecursive(sideBar.Children[i], x, y);
                    if (childHit is not null)
                        return childHit;
                }
            }

            return sideBar;
        }

        if (view is FormigaTabGroup tabGroup)
        {
            if (!tabGroup.Bounds.Contains(x, y))
                return null;

            if (tabGroup.GetTabStripRect().Contains(x, y))
                return tabGroup;

            if (tabGroup.SelectedTab is { ContentPanel: { IsDisposed: false, IsVisible: true } activePanel })
            {
                FormigaView? contentHit = HitTestViewRecursive(activePanel, x, y);
                if (contentHit is not null)
                    return contentHit;
            }

            return tabGroup;
        }

        return view.HitTest(x, y) ? view : null;
    }

    private FormigaPanel? FindScrollablePanelAt(FormigaPage page, float x, float y)
    {
        FormigaPage targetPage = FindTargetPageAt(page, x, y);
        for (int i = targetPage.Views.Count - 1; i >= 0; i--)
        {
            FormigaView view = targetPage.Views[i];
            if (view is FormigaPanel panel)
            {
                FormigaPanel? found = FindScrollablePanelRecursive(panel, x, y);
                if (found is not null)
                    return found;
            }
            else if (view is FormigaTabGroup tabGroup
                && tabGroup.SelectedTab is { ContentPanel: { IsDisposed: false, IsVisible: true } tabPanel })
            {
                FormigaPanel? found = FindScrollablePanelRecursive(tabPanel, x, y);
                if (found is not null)
                    return found;
            }
        }

        return null;
    }

    private static FormigaPanel? FindScrollablePanelRecursive(FormigaPanel panel, float x, float y)
    {
        if (panel.IsDisposed || !panel.IsVisible || !panel.Bounds.Contains(x, y))
            return null;

        float cx = x + panel.ScrollX;
        float cy = y + panel.ScrollY;
        for (int i = panel.Children.Count - 1; i >= 0; i--)
        {
            FormigaView child = panel.Children[i];
            if (child is FormigaPanel childPanel)
            {
                FormigaPanel? found = FindScrollablePanelRecursive(childPanel, cx, cy);
                if (found is not null)
                    return found;
            }
            else if (child is FormigaTabGroup childTabs
                && childTabs.SelectedTab is { ContentPanel: { IsDisposed: false, IsVisible: true } tabPanel })
            {
                FormigaPanel? found = FindScrollablePanelRecursive(tabPanel, cx, cy);
                if (found is not null)
                    return found;
            }
        }

        return (panel.MaxScrollX > 0f || panel.MaxScrollY > 0f) ? panel : null;
    }

    private FormigaPage FindTargetPageAt(FormigaPage page, float x, float y)
    {
        float titleH = _themeManager.CurrentTheme.TitleBarHeight;
        for (int i = page.ChildPages.Count - 1; i >= 0; i--)
        {
            FormigaPage child = page.ChildPages[i];
            if (!child.IsEmbeddedChild || child.IsClosed)
                continue;

            if (child.GetOuterBounds(titleH).Contains(x, y))
                return FindTargetPageAt(child, x, y);
        }

        return page;
    }

    private static PointF ScreenToContent(FormigaView view, float screenX, float screenY)
    {
        float cx = screenX;
        float cy = screenY;
        FormigaPanel? panel = view.ParentPanel;
        while (panel is not null)
        {
            cx += panel.ScrollX;
            cy += panel.ScrollY;
            panel = panel.ParentPanel;
        }

        return new PointF(cx, cy);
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
            if (previous is FormigaMenuBar prevMb && (prevMb.HoveredTopIndex != -1 || prevMb.HoveredWindowButton != MenuBarWindowButton.None))
            {
                prevMb.HoveredTopIndex = -1;
                prevMb.HoveredWindowButton = MenuBarWindowButton.None;
                prevMb.Invalidate();
            }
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
            if (previous is FormigaInput prevInput) prevInput.ClearSelection();
            else if (previous is FormigaRichBox prevRich) prevRich.ClearSelection();
            else if (previous is FormigaWebBrowser prevBrowser) prevBrowser.IsAddressFocused = false;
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
        List<FormigaView> focusables = activePage.EnumerateAllViews()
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

    private ViewEventArgs DispatchViewEvent(FormigaView view, ViewEventType type, PointF pointer, uint keyCode = 0)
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

        return args;
    }

    private ViewEventArgs DispatchDragEvent(
        FormigaView target,
        ViewEventType type,
        PointF pointer,
        FormigaView? sourceView,
        object? dragData)
    {
        var args = new ViewEventArgs
        {
            EventType = type,
            TargetView = target,
            PointerPosition = pointer,
            DragSourceView = sourceView,
            DragData = dragData
        };

        target.RaiseDirectEvent(args);
        if (!args.Handled && !target.IsDisposed)
            _eventManager.Dispatch(target, args);

        return args;
    }

    private void UpdateActiveDragTarget(FormigaPage rootPage, float screenX, float screenY)
    {
        FormigaView? hitView = HitTestView(rootPage, screenX, screenY);
        FormigaView? dropTarget = FindNearestDropTarget(hitView);

        if (!ReferenceEquals(State.CurrentDropTarget, dropTarget))
        {
            if (State.CurrentDropTarget is not null && !State.CurrentDropTarget.IsDisposed)
                State.CurrentDropTarget.IsDragOver = false;

            if (State.CurrentCardDropTarget is not null && !State.CurrentCardDropTarget.IsDisposed)
            {
                State.CurrentCardDropTarget.DropPreviewIndex = -1;
                State.CurrentCardDropTarget.Invalidate();
            }

            State.CurrentDropTarget = dropTarget;
            State.CurrentCardDropTarget = dropTarget as FormigaCardList;

            if (dropTarget is not null)
                dropTarget.IsDragOver = true;
        }

        if (dropTarget is FormigaCardList targetList)
        {
            bool canAccept = State.DraggingCardSourceList is not null
                ? targetList.CanAcceptCardFrom(State.DraggingCardSourceList)
                : targetList.AllowDropIn && targetList.AcceptExternalViews;

            if (canAccept)
            {
                PointF local = ScreenToContent(targetList, screenX, screenY);
                int previewIdx = targetList.GetDropInsertionIndex(local.Y);
                if (targetList.DropPreviewIndex != previewIdx)
                {
                    targetList.DropPreviewIndex = previewIdx;
                    targetList.Invalidate();
                }
            }
            else if (targetList.DropPreviewIndex != -1)
            {
                targetList.DropPreviewIndex = -1;
                targetList.Invalidate();
            }
        }

        if (dropTarget is not null && !dropTarget.IsDisposed)
        {
            DispatchDragEvent(
                dropTarget,
                ViewEventType.OnDragOver,
                State.PointerPosition,
                State.ActiveDragSourceView,
                State.ActiveDragData);
        }
    }

    private void CompleteActiveItemDrag(FormigaPage rootPage, float screenX, float screenY)
    {
        FormigaView? sourceView = State.ActiveDragSourceView;
        object? dragData = State.ActiveDragData;
        FormigaCardList? sourceCardList = State.DraggingCardSourceList;
        CardItem? draggingCard = State.DraggingCard;

        UpdateActiveDragTarget(rootPage, screenX, screenY);
        FormigaView? dropTarget = State.CurrentDropTarget;

        // Limpa indicadores visuais antes de disparar os handlers finais
        if (sourceCardList is not null && !sourceCardList.IsDisposed)
        {
            sourceCardList.DraggingCardIndex = -1;
            sourceCardList.Invalidate();
        }

        if (State.CurrentCardDropTarget is not null && !State.CurrentCardDropTarget.IsDisposed)
        {
            State.CurrentCardDropTarget.DropPreviewIndex = -1;
            State.CurrentCardDropTarget.Invalidate();
        }

        if (dropTarget is not null && !dropTarget.IsDisposed)
            dropTarget.IsDragOver = false;

        if (sourceView is not null && !sourceView.IsDisposed)
            sourceView.IsPressed = false;

        ClearDragCandidate();

        if (dropTarget is not null && !dropTarget.IsDisposed && dropTarget.IsEnabled && dropTarget.IsVisible)
        {
            if (dropTarget is FormigaCardList targetList)
            {
                PointF local = ScreenToContent(targetList, screenX, screenY);
                int insertIdx = targetList.GetDropInsertionIndex(local.Y);

                if (draggingCard is not null && sourceCardList is not null)
                {
                    targetList.AcceptCardDrop(sourceCardList, draggingCard, insertIdx, State.PointerPosition);
                }
                else if (sourceView is not null && !ReferenceEquals(sourceView, targetList))
                {
                    targetList.AcceptExternalViewDrop(sourceView, dragData, insertIdx, State.PointerPosition);
                }
            }

            DispatchDragEvent(dropTarget, ViewEventType.OnDrop, State.PointerPosition, sourceView, dragData);
        }

        if (sourceView is not null && !sourceView.IsDisposed)
        {
            DispatchDragEvent(sourceView, ViewEventType.OnDragEnd, State.PointerPosition, sourceView, dragData);
        }

        rootPage.MarkDirty();
    }

    private void ClearDragCandidate()
    {
        State.DragCandidateView = null;
        State.DraggingCardSourceList = null;
        State.DraggingCard = null;
        State.DraggingCardIndex = -1;
        State.ActiveDragSourceView = null;
        State.ActiveDragData = null;
        State.IsDraggingItem = false;
        State.CurrentDropTarget = null;
        State.CurrentCardDropTarget = null;
    }

    private static FormigaView? FindNearestDropTarget(FormigaView? hitView)
    {
        FormigaView? current = hitView;
        while (current is not null)
        {
            if (!current.IsDisposed && current.IsVisible && current.IsEnabled && (current is FormigaCardList || current.AllowDrop))
                return current;
            current = current.ParentPanel;
        }
        return null;
    }

    private static FormigaView? FindNearestFileDropView(FormigaView? hitView)
    {
        FormigaView? current = hitView;
        while (current is not null)
        {
            if (!current.IsDisposed && current.IsVisible && current.IsEnabled && current.AcceptFileDrop)
                return current;
            current = current.ParentPanel;
        }
        return null;
    }

    private static bool MatchesAnyExtension(string extension, IReadOnlyList<string> allowed)
    {
        string normalized = string.IsNullOrEmpty(extension) ? string.Empty : extension.ToLowerInvariant();
        foreach (string item in allowed)
        {
            string trimmed = item.Trim().ToLowerInvariant();
            if (trimmed is "*" or ".*")
                return true;
            if (!trimmed.StartsWith('.'))
                trimmed = "." + trimmed;
            if (string.Equals(trimmed, normalized, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    private static RectF ExpandHitRect(RectF r, float pad) =>
        new(r.X - pad, r.Y - pad, r.Width + pad * 2f, r.Height + pad * 2f);
}
