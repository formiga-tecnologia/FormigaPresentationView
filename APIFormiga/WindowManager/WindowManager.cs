using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.Events;
using FormigaPresentationView.APIFormiga.Layout;
using FormigaPresentationView.APIFormiga.ThemeManager;

namespace FormigaPresentationView.APIFormiga.WindowManager;

/// <summary>
/// Gerenciador central de janelas (WindowManager).
/// Controla o ciclo de vida da janela principal e de todas as janelas secundárias
/// (embarcadas por padrão ou independentes com Outside = true), fechamento em cascata,
/// z-order e recálculo responsivo de layout.
/// </summary>
public sealed class WindowManager
{
    private readonly List<FormigaPage> _pages = new();
    private readonly Queue<FormigaPage> _disposedQueue = new();
    private readonly LayoutEngine _layoutEngine;
    private readonly EventManager _eventManager;
    private readonly ThemeManager.ThemeManager _themeManager;

    /// <summary>Janela principal da aplicação.</summary>
    public FormigaPage? MainPage { get; private set; }

    /// <summary>Valor padrão de <see cref="FormigaPage.HideStandartMenu"/> herdado por novas janelas nativas.</summary>
    public bool DefaultHideStandartMenu { get; set; }

    /// <summary>Todas as páginas atualmente abertas.</summary>
    public IReadOnlyList<FormigaPage> OpenPages => _pages;

    /// <summary>Disparado quando uma nova página é criada.</summary>
    public event Action<FormigaPage>? PageCreated;

    /// <summary>Disparado quando uma página é encerrada.</summary>
    public event Action<FormigaPage>? PageClosed;

    /// <summary>Disparado quando a janela principal fecha, sinalizando encerramento da aplicação.</summary>
    public event Action? MainPageClosed;

    public WindowManager(
        LayoutEngine layoutEngine,
        EventManager eventManager,
        ThemeManager.ThemeManager themeManager)
    {
        _layoutEngine = layoutEngine;
        _eventManager = eventManager;
        _themeManager = themeManager;
    }

    /// <summary>
    /// Cria e registra uma nova página.
    /// A primeira página criada torna-se automaticamente a janela principal.
    /// Páginas subsequentes abrem dentro da janela pai por padrão (a menos que <c>Outside = true</c>).
    /// </summary>
    public FormigaPage CreatePage(PageOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        bool isMain = !options.IsSplashScreen && !options.IsDevToolWindow && (MainPage is null || MainPage.IsClosed);

        if (!isMain && !options.IsSplashScreen && options.Parent is null)
            options.Parent = MainPage;

        if (!isMain && !options.IsSplashScreen && options.Parent is not null && options.Parent.IsClosed)
            throw new InvalidOperationException("Não é possível criar uma janela filha dentro de uma janela já encerrada.");

        var page = new FormigaPage(options, isMain, DefaultHideStandartMenu);

        if (isMain)
        {
            MainPage = page;
        }
        else if (page.Parent is not null)
        {
            // Se não foi informada posição X/Y explícita para uma janela interna, centraliza no pai
            if (page.IsEmbeddedChild && !options.X.HasValue && !options.Y.HasValue)
            {
                RectF parentClient = page.Parent.GetClientRect(_themeManager.CurrentTheme.TitleBarHeight);
                int childOffset = page.Parent.ChildPages.Count(c => c.IsEmbeddedChild) * 22;
                float centeredX = parentClient.X + Math.Max(16f, (parentClient.Width - page.Width) * 0.5f) + childOffset;
                float centeredY = parentClient.Y + Math.Max(16f, (parentClient.Height - page.Height) * 0.5f) + childOffset;
                RectF clamped = _layoutEngine.ClampInsideParent(
                    new RectF(centeredX, centeredY, page.Width, page.Height),
                    parentClient);
                page.X = clamped.X;
                page.Y = clamped.Y;
            }

            page.Parent.RegisterChild(page);
        }

        _pages.Add(page);
        RecalculateLayout(page);
        PageCreated?.Invoke(page);
        return page;
    }

    /// <summary>
    /// Encerra uma página específica e, recursivamente, todas as janelas filhas criadas a partir dela.
    /// Se a janela principal for encerrada, todas as janelas da aplicação são fechadas.
    /// </summary>
    public void DeletePage(FormigaPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        if (page.IsClosed)
            return;

        // Fecha primeiro todas as filhas em cascata (pós-ordem)
        foreach (FormigaPage child in page.ChildPages.ToArray())
            DeletePage(child);

        // Limpa eventos e estilos de todos os componentes da página (inclusive filhos de painéis)
        foreach (FormigaView view in page.EnumerateAllViews().ToArray())
        {
            _eventManager.UnsubscribeAllForView(view.Id);
            _themeManager.RemoveStyle(view.Id);
        }

        page.Parent?.UnregisterChild(page);
        _pages.Remove(page);
        page.Dispose();
        _disposedQueue.Enqueue(page);

        PageClosed?.Invoke(page);

        if (page.IsMainWindow)
        {
            // Garante encerramento de quaisquer páginas remanescentes
            foreach (FormigaPage remaining in _pages.ToArray())
                DeletePage(remaining);

            MainPage = null;
            MainPageClosed?.Invoke();
        }
    }

    /// <summary>Remove um componente de sua página e revoga imediatamente seus eventos e estilos.</summary>
    public bool DeleteView(FormigaView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (view.IsDisposed)
            return false;

        _eventManager.UnsubscribeAllForView(view.Id);
        _themeManager.RemoveStyle(view.Id);

        if (view is FormigaPanel panelToDelete)
            CleanupPanelDescendants(panelToDelete);
        else if (view is FormigaSideBar sideBarToDelete)
            CleanupSideBarDescendants(sideBarToDelete);
        else if (view is FormigaTabGroup tabGroupToDelete)
            CleanupTabGroupDescendants(tabGroupToDelete);

        FormigaPage? owner = view.OwnerPage;
        bool removed = view.ParentPanel is not null
            ? view.ParentPanel.RemoveChild(view)
            : (owner?.RemoveView(view) ?? false);
        view.Dispose();
        owner?.MarkDirty();
        return removed;
    }

    private void CleanupPanelDescendants(FormigaPanel panel)
    {
        foreach (FormigaView child in panel.Children)
        {
            _eventManager.UnsubscribeAllForView(child.Id);
            _themeManager.RemoveStyle(child.Id);
            if (child is FormigaPanel subPanel)
                CleanupPanelDescendants(subPanel);
            else if (child is FormigaSideBar subSideBar)
                CleanupSideBarDescendants(subSideBar);
            else if (child is FormigaTabGroup subTabGroup)
                CleanupTabGroupDescendants(subTabGroup);
        }
    }

    private void CleanupSideBarDescendants(FormigaSideBar sideBar)
    {
        foreach (FormigaView child in sideBar.Children)
        {
            _eventManager.UnsubscribeAllForView(child.Id);
            _themeManager.RemoveStyle(child.Id);
            if (child is FormigaPanel subPanel)
                CleanupPanelDescendants(subPanel);
            else if (child is FormigaSideBar subSideBar)
                CleanupSideBarDescendants(subSideBar);
            else if (child is FormigaTabGroup subTabGroup)
                CleanupTabGroupDescendants(subTabGroup);
        }
    }

    private void CleanupTabGroupDescendants(FormigaTabGroup tabGroup)
    {
        foreach (TabPageItem tab in tabGroup.Tabs)
        {
            _eventManager.UnsubscribeAllForView(tab.ContentPanel.Id);
            _themeManager.RemoveStyle(tab.ContentPanel.Id);
            CleanupPanelDescendants(tab.ContentPanel);
        }
    }

    /// <summary>Move uma janela interna mantendo-a estritamente dentro dos limites da janela pai.</summary>
    public void MoveEmbeddedPage(FormigaPage page, float targetX, float targetY)
    {
        if (!page.IsEmbeddedChild || page.Parent is null || page.DisplayMode == WindowDisplayMode.Maximized)
            return;

        float titleH = _themeManager.CurrentTheme.TitleBarHeight;
        RectF parentClient = page.Parent.GetClientRect(titleH);
        RectF currentOuter = page.GetOuterBounds(titleH);
        RectF clamped = _layoutEngine.ClampInsideParent(
            new RectF(targetX, targetY, currentOuter.Width, currentOuter.Height),
            parentClient);

        page.X = clamped.X;
        page.Y = clamped.Y;
        page.NeedsLayout = true;
        RecalculateLayout(page);
    }

    /// <summary>
    /// Redimensiona uma janela interna (quando <c>Resizable/Resize == true</c>) mantendo-a
    /// respeitando <see cref="FormigaPage.MinWidth"/>, <see cref="FormigaPage.MinHeight"/> e os limites da janela pai.
    /// </summary>
    public void ResizeEmbeddedPage(FormigaPage page, float targetX, float targetY, float targetWidth, float targetHeight)
    {
        if (!page.IsEmbeddedChild || !page.Resizable || page.Parent is null || page.DisplayMode != WindowDisplayMode.Normal)
            return;

        float titleH = _themeManager.CurrentTheme.TitleBarHeight;
        RectF parentClient = page.Parent.GetClientRect(titleH);

        float maxW = Math.Max(page.MinWidth, parentClient.Width);
        float maxH = Math.Max(page.MinHeight, parentClient.Height);
        float clampedW = Math.Clamp(targetWidth, page.MinWidth, maxW);
        float clampedH = Math.Clamp(targetHeight, page.MinHeight, maxH);

        float clampedX = Math.Clamp(targetX, parentClient.X, Math.Max(parentClient.X, parentClient.Right - clampedW));
        float clampedY = Math.Clamp(targetY, parentClient.Y, Math.Max(parentClient.Y, parentClient.Bottom - clampedH));

        // Garante que a borda direita/inferior não ultrapasse o pai
        if (clampedX + clampedW > parentClient.Right)
            clampedW = Math.Max(page.MinWidth, parentClient.Right - clampedX);
        if (clampedY + clampedH > parentClient.Bottom)
            clampedH = Math.Max(page.MinHeight, parentClient.Bottom - clampedY);

        page.X = clampedX;
        page.Y = clampedY;
        page.Width = (int)MathF.Round(clampedW);
        page.Height = (int)MathF.Round(clampedH);
        page.NeedsLayout = true;
        RecalculateLayout(page);
        page.MarkDirty();
    }

    /// <summary>Alterna entre estado normal e maximizado para janelas internas.</summary>
    public void ToggleMaximizeEmbeddedPage(FormigaPage page)
    {
        if (!page.IsEmbeddedChild || page.Parent is null)
            return;

        float titleH = _themeManager.CurrentTheme.TitleBarHeight;
        if (page.DisplayMode == WindowDisplayMode.Maximized)
        {
            page.DisplayMode = WindowDisplayMode.Normal;
            if (page.RestoreBounds.HasValue)
            {
                RectF r = page.RestoreBounds.Value;
                page.X = r.X;
                page.Y = r.Y;
                page.Width = (int)r.Width;
                page.Height = (int)r.Height;
                page.RestoreBounds = null;
            }
        }
        else
        {
            page.RestoreBounds = new RectF(page.X, page.Y, page.Width, page.Height);
            RectF parentClient = page.Parent.GetClientRect(titleH);
            page.DisplayMode = WindowDisplayMode.Maximized;
            page.X = parentClient.X;
            page.Y = parentClient.Y;
            page.Width = (int)Math.Max(180f, parentClient.Width);
            page.Height = (int)Math.Max(90f, parentClient.Height);
        }

        RecalculateLayout(page);
    }

    /// <summary>Alterna entre minimizado e normal para janelas internas.</summary>
    public void ToggleMinimizeEmbeddedPage(FormigaPage page)
    {
        if (!page.IsEmbeddedChild)
            return;

        page.DisplayMode = page.DisplayMode == WindowDisplayMode.Minimized
            ? WindowDisplayMode.Normal
            : WindowDisplayMode.Minimized;

        RecalculateLayout(page);
    }

    /// <summary>Minimiza qualquer página (nativa do SO ou janela interna).</summary>
    public void MinimizePage(FormigaPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        if (page.IsClosed)
            return;

        if (page.IsEmbeddedChild)
        {
            ToggleMinimizeEmbeddedPage(page);
            return;
        }

        page.RequestNativeMinimize();
    }

    /// <summary>Alterna entre maximizado e normal para qualquer página (nativa do SO ou janela interna).</summary>
    public void ToggleMaximizePage(FormigaPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        if (page.IsClosed)
            return;

        if (page.IsEmbeddedChild)
        {
            ToggleMaximizeEmbeddedPage(page);
            return;
        }

        if (!page.Resizable)
            return;

        page.DisplayMode = page.DisplayMode == WindowDisplayMode.Maximized
            ? WindowDisplayMode.Normal
            : WindowDisplayMode.Maximized;
    }

    /// <summary>Recalcula o layout de todos os componentes da página e de suas filhas internas.</summary>
    public void RecalculateLayout(FormigaPage page)
    {
        if (page.IsClosed)
            return;

        FormigaTheme theme = _themeManager.CurrentTheme;
        float titleH = theme.TitleBarHeight;

        if (page.IsEmbeddedChild && page.Parent is not null)
        {
            RectF parentClient = page.Parent.GetClientRect(titleH);
            if (page.DisplayMode == WindowDisplayMode.Maximized)
            {
                page.X = parentClient.X;
                page.Y = parentClient.Y;
                page.SyncNativeSize((int)Math.Max(180f, parentClient.Width), (int)Math.Max(90f, parentClient.Height));
            }
            else
            {
                RectF clamped = _layoutEngine.ClampInsideParent(page.GetOuterBounds(titleH), parentClient);
                page.X = clamped.X;
                page.Y = clamped.Y;
            }
        }

        RectF clientRect = page.GetClientRect(titleH);

        foreach (FormigaView view in page.Views)
        {
            if (view.IsDisposed) continue;
            LayoutSingleView(view, clientRect, theme);
        }

        if (page.ActiveContextMenu is { IsOpen: true } cm)
        {
            cm.Bounds = cm.ComputeBounds(page.Width, page.Height);
        }

        page.NeedsLayout = false;
        page.RaiseLayoutRecalculated();

        foreach (FormigaPage child in page.ChildPages)
        {
            if (child.IsEmbeddedChild)
                RecalculateLayout(child);
        }
    }

    private void LayoutSingleView(FormigaView view, RectF containerRect, FormigaTheme theme)
    {
        if (view is FormigaSideBar sideBar)
        {
            sideBar.Bounds = sideBar.ComputeDockedBounds(containerRect);
            sideBar.UpdateScrollBounds();

            RectF childContainer = sideBar.GetChildrenContainerRect();
            foreach (FormigaView child in sideBar.Children)
            {
                if (child.IsDisposed) continue;
                child.OwnerPage = sideBar.OwnerPage;
                LayoutSingleView(child, childContainer, theme);
            }
            return;
        }

        SizeF? measured = view.Layout.AutoSize ? view.MeasureContent(theme) : null;
        view.Bounds = _layoutEngine.CalculateBounds(containerRect, view.Layout, measured);

        switch (view)
        {
            case FormigaPanel panel:
                LayoutPanelChildren(panel, theme);
                break;
            case FormigaTabGroup tabGroup:
                LayoutTabGroupChildren(tabGroup, theme);
                break;
            case FormigaList list:
                list.UpdateScrollBounds();
                break;
            case FormigaTableView table:
                table.UpdateScrollBounds();
                break;
            case FormigaCardList cardList:
                cardList.UpdateScrollBounds();
                break;
            case FormigaTreeView treeView:
                treeView.UpdateScrollBounds();
                break;
            case FormigaWebBrowser webBrowser:
                webBrowser.UpdateScrollBounds();
                break;
        }
    }

    private void LayoutTabGroupChildren(FormigaTabGroup tabGroup, FormigaTheme theme)
    {
        tabGroup.SyncTabVisibility();
        RectF contentRect = tabGroup.GetContentRect();

        foreach (TabPageItem tab in tabGroup.Tabs)
        {
            if (tab.ContentPanel.IsDisposed) continue;
            tab.ContentPanel.SyncOwnerPage(tabGroup.OwnerPage);
            tab.ContentPanel.Bounds = contentRect;
            LayoutPanelChildren(tab.ContentPanel, theme);
        }
    }

    private void LayoutPanelChildren(FormigaPanel panel, FormigaTheme theme)
    {
        float innerW = Math.Max(0f, panel.Bounds.Width - panel.Layout.Padding.Horizontal);
        float innerH = Math.Max(0f, panel.Bounds.Height - panel.Layout.Padding.Vertical);
        float layoutW = panel.MinContentWidth.HasValue ? Math.Max(innerW, panel.MinContentWidth.Value) : innerW;
        float layoutH = panel.MinContentHeight.HasValue ? Math.Max(innerH, panel.MinContentHeight.Value) : innerH;

        RectF innerRect = new(
            panel.Bounds.X + panel.Layout.Padding.Left,
            panel.Bounds.Y + panel.Layout.Padding.Top,
            layoutW,
            layoutH);

        foreach (FormigaView child in panel.Children)
        {
            if (child.IsDisposed) continue;
            child.OwnerPage = panel.OwnerPage;
            LayoutSingleView(child, innerRect, theme);
        }

        panel.UpdateScrollMetrics();
    }

    /// <summary>Força recálculo de layout e marca todas as janelas abertas para redesenho imediato.</summary>
    public void InvalidateAllPages()
    {
        foreach (FormigaPage page in _pages)
        {
            page.NeedsLayout = true;
            RecalculateLayout(page);
            page.MarkDirty();
        }
    }

    /// <summary>Drena a fila de páginas já encerradas (usado pelo serviço de limpeza em segundo plano).</summary>
    public int DrainDisposedPages()
    {
        int count = 0;
        while (_disposedQueue.Count > 0)
        {
            _disposedQueue.Dequeue();
            count++;
        }

        return count;
    }

    /// <summary>Fecha todas as janelas abertas de forma ordenada.</summary>
    public void CloseAllPages()
    {
        if (MainPage is not null && !MainPage.IsClosed)
        {
            DeletePage(MainPage);
        }

        foreach (FormigaPage page in _pages.ToArray())
        {
            if (!page.IsClosed)
                DeletePage(page);
        }
    }
}
