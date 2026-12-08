using FormigaPresentationView.APIFormiga.Components;
using FormigaPresentationView.APIFormiga.DevTools;
using FormigaPresentationView.APIFormiga.InputManager;
using FormigaPresentationView.APIFormiga.Rendering;
using SDL3;
using SkiaSharp;

namespace FormigaPresentationView.APIFormiga.WindowManager;

/// <summary>
/// Hospedeiro de janela nativa multiplataforma usando SDL3 (janela, eventos e apresentação)
/// acoplado a uma superfície SkiaSharp de alta definição (HiDPI).
/// </summary>
internal sealed class NativeWindowHost : IDisposable
{
    private IntPtr _sdlWindow;
    private IntPtr _sdlRenderer;
    private IntPtr _sdlTexture;
    private SKSurface? _skSurface;
    private int _pixelWidth;
    private int _pixelHeight;
    private bool _isDisposed;

    // Mantém referência forte ao delegate de hit-test para impedir coleta pelo GC enquanto registrado no SDL3
    private readonly SDL.HitTest _hitTestDelegate;
    private readonly Func<float> _getEmbeddedTitleBarHeight;

    // Fallback de arraste manual caso algum gerenciador de janelas não suporte SDL_SetWindowHitTest
    private bool _isManualDragging;
    private float _manualDragStartMouseX;
    private float _manualDragStartMouseY;
    private int _manualDragStartWinX;
    private int _manualDragStartWinY;

    public FormigaPage Page { get; }
    public uint SdlWindowId { get; }
    internal IntPtr SdlWindowHandle => _sdlWindow;
    public float DpiScale { get; private set; } = 1f;
    public bool IsNativeHitTestActive { get; private set; }
    public bool IsManualDragging => _isManualDragging;

    public NativeWindowHost(FormigaPage page, Func<float>? getEmbeddedTitleBarHeight = null)
    {
        Page = page ?? throw new ArgumentNullException(nameof(page));
        _getEmbeddedTitleBarHeight = getEmbeddedTitleBarHeight ?? (() => 34f);
        _hitTestDelegate = HandleWindowHitTest;

        SDL.WindowFlags flags = SDL.WindowFlags.HighPixelDensity;
        if (page.Resizable)
            flags |= SDL.WindowFlags.Resizable;

        if (page.HideStandartMenu)
            flags |= SDL.WindowFlags.Borderless;

        if (page.DisplayMode == WindowDisplayMode.Maximized)
            flags |= SDL.WindowFlags.Maximized;
        else if (page.DisplayMode == WindowDisplayMode.Minimized)
            flags |= SDL.WindowFlags.Minimized;

        _sdlWindow = SDL.CreateWindow(page.Title, page.Width, page.Height, flags);
        if (_sdlWindow == IntPtr.Zero)
            throw new InvalidOperationException($"Falha ao criar janela SDL3 '{page.Title}': {SDL.GetError()}");

        SdlWindowId = SDL.GetWindowID(_sdlWindow);

        if (page.X > 0 || page.Y > 0)
            SDL.SetWindowPosition(_sdlWindow, (int)page.X, (int)page.Y);

        _sdlRenderer = SDL.CreateRenderer(_sdlWindow, null);
        if (_sdlRenderer == IntPtr.Zero)
        {
            SDL.DestroyWindow(_sdlWindow);
            _sdlWindow = IntPtr.Zero;
            throw new InvalidOperationException($"Falha ao criar renderizador SDL3: {SDL.GetError()}");
        }

        SDL.SetRenderVSync(_sdlRenderer, 1);
        SDL.StartTextInput(_sdlWindow);
        SDL.SetWindowMinimumSize(_sdlWindow, page.MinWidth, page.MinHeight);
        ApplyWindowChromeMode();

        // Sincroniza alterações de propriedades em tempo de execução com a janela nativa
        page.TitleChanged += OnTitleChanged;
        page.SizeChanged += OnSizeChanged;
        page.ResizableChanged += OnResizableChanged;
        page.DisplayModeChanged += OnDisplayModeChanged;
        page.HideStandartMenuChanged += OnHideStandartMenuChanged;
        page.MinimizeRequested += OnMinimizeRequested;

        EnsureBackBuffer();
    }

    private void OnTitleChanged(FormigaPage page)
    {
        if (!_isDisposed && _sdlWindow != IntPtr.Zero)
            SDL.SetWindowTitle(_sdlWindow, page.Title);
    }

    private void OnSizeChanged(FormigaPage page)
    {
        if (!_isDisposed && _sdlWindow != IntPtr.Zero)
        {
            SDL.SetWindowSize(_sdlWindow, page.Width, page.Height);
            EnsureBackBuffer();
        }
    }

    private void OnResizableChanged(FormigaPage page)
    {
        if (!_isDisposed && _sdlWindow != IntPtr.Zero)
        {
            SDL.SetWindowResizable(_sdlWindow, page.Resizable);
        }
    }

    private void OnDisplayModeChanged(FormigaPage page)
    {
        if (_isDisposed || _sdlWindow == IntPtr.Zero)
            return;

        switch (page.DisplayMode)
        {
            case WindowDisplayMode.Maximized:
                SDL.MaximizeWindow(_sdlWindow);
                break;
            case WindowDisplayMode.Minimized:
                SDL.MinimizeWindow(_sdlWindow);
                break;
            default:
                SDL.RestoreWindow(_sdlWindow);
                break;
        }
    }

    private void OnHideStandartMenuChanged(FormigaPage page)
    {
        if (!_isDisposed && _sdlWindow != IntPtr.Zero)
            ApplyWindowChromeMode();
    }

    private void OnMinimizeRequested(FormigaPage page)
    {
        if (!_isDisposed && _sdlWindow != IntPtr.Zero)
            SDL.MinimizeWindow(_sdlWindow);
    }

    private void ApplyWindowChromeMode()
    {
        if (_isDisposed || _sdlWindow == IntPtr.Zero)
            return;

        SDL.SetWindowBordered(_sdlWindow, !Page.HideStandartMenu);

        if (Page.HideStandartMenu)
        {
            IsNativeHitTestActive = SDL.SetWindowHitTest(_sdlWindow, _hitTestDelegate, IntPtr.Zero);
        }
        else
        {
            if (IsNativeHitTestActive)
                SDL.SetWindowHitTest(_sdlWindow, null, IntPtr.Zero);
            IsNativeHitTestActive = false;
            _isManualDragging = false;
        }
    }

    private SDL.HitTestResult HandleWindowHitTest(IntPtr win, in SDL.Point area, IntPtr data)
    {
        if (_isDisposed || _sdlWindow == IntPtr.Zero)
            return SDL.HitTestResult.Normal;

        bool isMaximized = Page.DisplayMode == WindowDisplayMode.Maximized
            || (SDL.GetWindowFlags(_sdlWindow) & SDL.WindowFlags.Maximized) != 0;

        return EvaluateWindowHitTest(Page, area.X, area.Y, isMaximized, _getEmbeddedTitleBarHeight());
    }

    /// <summary>
    /// Avalia a região de hit-test de uma janela nativa sem barra de título padrão (<c>HideStandartMenu = true</c>),
    /// distinguindo botões de controle, itens de menu, bordas redimensionáveis e a região arrastável da barra de menu.
    /// </summary>
    internal static SDL.HitTestResult EvaluateWindowHitTest(
        FormigaPage page,
        int x,
        int y,
        bool isMaximized,
        float embeddedTitleBarHeight = 34f)
    {
        if (page.IsClosed || !page.HideStandartMenu)
            return SDL.HitTestResult.Normal;

        if (page.ActiveContextMenu is { IsOpen: true })
            return SDL.HitTestResult.Normal;

        // Se alguma janela secundária interna cobre este ponto, mantém interação normal da UI
        for (int i = page.ChildPages.Count - 1; i >= 0; i--)
        {
            FormigaPage child = page.ChildPages[i];
            if (child.IsEmbeddedChild && !child.IsClosed && child.GetOuterBounds(embeddedTitleBarHeight).Contains(x, y))
                return SDL.HitTestResult.Normal;
        }

        // Localiza a barra de menu ativa sem alocações (SDL chama o hit-test frequentemente)
        FormigaMenuBar? hitMenuBar = null;
        for (int i = page.Views.Count - 1; i >= 0; i--)
        {
            if (page.Views[i] is FormigaMenuBar mb && !mb.IsDisposed && mb.IsVisible)
            {
                if (mb.IsExpanded)
                    return SDL.HitTestResult.Normal;

                if (hitMenuBar is null && mb.HasWindowControls && mb.Bounds.Contains(x, y))
                    hitMenuBar = mb;
            }
        }

        // Botões de controle (Minimizar, Maximizar, Fechar) e itens de topo (Arquivo, Controles, Tema) recebem cliques normais
        if (hitMenuBar is not null)
        {
            if (hitMenuBar.HitTestWindowButton(x, y) != MenuBarWindowButton.None)
                return SDL.HitTestResult.Normal;

            if (hitMenuBar.HitTestTopItem(x, y) >= 0)
                return SDL.HitTestResult.Normal;
        }

        // Bordas e cantos redimensionáveis quando a janela é redimensionável e não está maximizada
        if (page.Resizable && !isMaximized)
        {
            const int edge = 6;
            const int topEdge = 4;
            const int corner = 12;
            int w = page.Width;
            int h = page.Height;

            if (x < corner && y < topEdge) return SDL.HitTestResult.ResizeTopLeft;
            if (x >= w - corner && y < topEdge) return SDL.HitTestResult.ResizeTopRight;
            if (x < corner && y >= h - corner) return SDL.HitTestResult.ResizeBottomLeft;
            if (x >= w - corner && y >= h - corner) return SDL.HitTestResult.ResizeBottomRight;

            if (y < topEdge) return SDL.HitTestResult.ResizeTop;
            if (y >= h - edge) return SDL.HitTestResult.ResizeBottom;
            if (x < edge) return SDL.HitTestResult.ResizeLeft;
            if (x >= w - edge) return SDL.HitTestResult.ResizeRight;
        }

        // Área livre da barra de menu permite arrastar a janela nativamente em Windows, Linux (X11/Wayland) e macOS
        if (hitMenuBar is not null && hitMenuBar.IsDragRegion(x, y))
            return SDL.HitTestResult.Draggable;

        return SDL.HitTestResult.Normal;
    }

    /// <summary>Sincroniza o modo de exibição vindo de eventos nativos do sistema operacional.</summary>
    public void SyncNativeDisplayMode(WindowDisplayMode mode)
    {
        if (!_isDisposed)
            Page.SyncNativeDisplayMode(mode);
    }

    /// <summary>Sincroniza o estado Normal/Maximized consultando as flags atuais da janela nativa SDL3.</summary>
    public void SyncNativeWindowStateFromFlags()
    {
        if (_isDisposed || _sdlWindow == IntPtr.Zero)
            return;

        SDL.WindowFlags flags = SDL.GetWindowFlags(_sdlWindow);
        if ((flags & SDL.WindowFlags.Maximized) != 0)
            Page.SyncNativeDisplayMode(WindowDisplayMode.Maximized);
        else if ((flags & SDL.WindowFlags.Minimized) != 0)
            Page.SyncNativeDisplayMode(WindowDisplayMode.Minimized);
        else
            Page.SyncNativeDisplayMode(WindowDisplayMode.Normal);
    }

    /// <summary>Verifica se o ponto lógico (x, y) está na área arrastável da barra de menu (usado no fallback manual).</summary>
    public bool IsPointInMenuBarDragRegion(float x, float y)
    {
        if (_isDisposed || !Page.HideStandartMenu)
            return false;

        bool isMaximized = Page.DisplayMode == WindowDisplayMode.Maximized
            || (_sdlWindow != IntPtr.Zero && (SDL.GetWindowFlags(_sdlWindow) & SDL.WindowFlags.Maximized) != 0);

        return EvaluateWindowHitTest(Page, (int)x, (int)y, isMaximized, _getEmbeddedTitleBarHeight()) == SDL.HitTestResult.Draggable;
    }

    /// <summary>Inicia arraste manual da janela quando o WM não suporta SDL_SetWindowHitTest.</summary>
    public void BeginManualDrag()
    {
        if (_isDisposed || _sdlWindow == IntPtr.Zero || Page.DisplayMode == WindowDisplayMode.Maximized)
            return;

        if (!SDL.GetWindowPosition(_sdlWindow, out int wx, out int wy))
            return;

        SDL.GetGlobalMouseState(out float gx, out float gy);
        _manualDragStartWinX = wx;
        _manualDragStartWinY = wy;
        _manualDragStartMouseX = gx;
        _manualDragStartMouseY = gy;
        _isManualDragging = true;
    }

    /// <summary>Atualiza a posição da janela durante o arraste manual fallback.</summary>
    public void UpdateManualDrag()
    {
        if (!_isManualDragging || _isDisposed || _sdlWindow == IntPtr.Zero)
            return;

        SDL.GetGlobalMouseState(out float gx, out float gy);
        int nextX = _manualDragStartWinX + (int)MathF.Round(gx - _manualDragStartMouseX);
        int nextY = _manualDragStartWinY + (int)MathF.Round(gy - _manualDragStartMouseY);
        SDL.SetWindowPosition(_sdlWindow, nextX, nextY);
    }

    /// <summary>Encerra o arraste manual fallback.</summary>
    public void EndManualDrag() => _isManualDragging = false;

    /// <summary>Chamado quando o sistema operacional redimensiona a janela.</summary>
    public void HandleNativeResize()
    {
        if (_isDisposed || _sdlWindow == IntPtr.Zero)
            return;

        if (SDL.GetWindowSize(_sdlWindow, out int logicalW, out int logicalH))
            Page.SyncNativeSize(logicalW, logicalH);

        EnsureBackBuffer();
        Page.MarkDirty();
    }

    /// <summary>Obtém a posição atual da janela nativa na tela (se disponível).</summary>
    public (int X, int Y)? GetWindowPosition()
    {
        if (_isDisposed || _sdlWindow == IntPtr.Zero)
            return null;

        if (SDL.GetWindowPosition(_sdlWindow, out int x, out int y))
            return (x, y);

        return null;
    }

    /// <summary>Renderiza o conteúdo SkiaSharp da página e apresenta na janela SDL3.</summary>
    public void RenderFrame(
        SkiaRenderer renderer,
        ThemeManager.ThemeManager themeManager,
        DevModeManager? devModeManager = null,
        InputState? inputState = null)
    {
        if (_isDisposed || _sdlRenderer == IntPtr.Zero)
            return;

        EnsureBackBuffer();
        if (_skSurface is null || _sdlTexture == IntPtr.Zero)
            return;

        bool hasDragGhost = inputState is { IsDraggingItem: true };
        var ctx = new RenderContext
        {
            Canvas = _skSurface.Canvas,
            Theme = themeManager.CurrentTheme,
            ThemeManager = themeManager,
            DpiScale = DpiScale,
            LogicalWidth = Page.Width,
            LogicalHeight = Page.Height,
            DevModeEnabled = devModeManager is { IsEnabled: true },
            DevDraggingView = devModeManager?.ActiveDragView,
            DevSelectedView = devModeManager?.SelectedView,
            DraggingCard = hasDragGhost ? inputState!.DraggingCard : null,
            DraggingItemView = hasDragGhost ? inputState!.ActiveDragSourceView : null,
            DragPointer = hasDragGhost ? inputState!.DragCurrentPointer : default,
            DragGhostWidth = hasDragGhost && inputState!.DraggingCardSourceList is not null
                ? Math.Clamp(inputState.DraggingCardSourceList.GetContentRect().Width, 140f, 340f)
                : 200f,
            DragGhostHeight = hasDragGhost && inputState!.DraggingCardSourceList is not null
                ? inputState.DraggingCardSourceList.CardHeight
                : 48f
        };

        renderer.RenderRootPage(Page, ctx);
        _skSurface.Canvas.Flush();

        using SKPixmap pixmap = _skSurface.PeekPixels();
        if (pixmap is not null)
        {
            SDL.UpdateTexture(_sdlTexture, IntPtr.Zero, pixmap.GetPixels(), pixmap.RowBytes);
        }

        SDL.SetRenderDrawColor(_sdlRenderer, 0, 0, 0, 255);
        SDL.RenderClear(_sdlRenderer);
        SDL.RenderTexture(_sdlRenderer, _sdlTexture, IntPtr.Zero, IntPtr.Zero);
        SDL.RenderPresent(_sdlRenderer);

        Page.IsDirty = false;
    }

    private void EnsureBackBuffer()
    {
        if (_isDisposed || _sdlWindow == IntPtr.Zero || _sdlRenderer == IntPtr.Zero)
            return;

        SDL.GetWindowSize(_sdlWindow, out int logicalW, out int logicalH);
        SDL.GetWindowSizeInPixels(_sdlWindow, out int pixelW, out int pixelH);

        logicalW = Math.Max(1, logicalW);
        logicalH = Math.Max(1, logicalH);
        pixelW = Math.Max(1, pixelW);
        pixelH = Math.Max(1, pixelH);

        DpiScale = (float)pixelW / logicalW;

        if (pixelW == _pixelWidth && pixelH == _pixelHeight && _skSurface is not null && _sdlTexture != IntPtr.Zero)
            return;

        _pixelWidth = pixelW;
        _pixelHeight = pixelH;

        _skSurface?.Dispose();
        if (_sdlTexture != IntPtr.Zero)
        {
            SDL.DestroyTexture(_sdlTexture);
            _sdlTexture = IntPtr.Zero;
        }

        // BGRA8888 em memória (little-endian) corresponde diretamente ao SDL_PIXELFORMAT_ARGB8888
        var imageInfo = new SKImageInfo(_pixelWidth, _pixelHeight, SKColorType.Bgra8888, SKAlphaType.Premul);
        _skSurface = SKSurface.Create(imageInfo);

        SDL.PixelFormat sdlFormat = BitConverter.IsLittleEndian
            ? SDL.PixelFormat.ARGB8888
            : SDL.PixelFormat.BGRA8888;

        _sdlTexture = SDL.CreateTexture(
            _sdlRenderer,
            sdlFormat,
            SDL.TextureAccess.Streaming,
            _pixelWidth,
            _pixelHeight);
    }

    public void Dispose()
    {
        if (_isDisposed)
            return;

        _isDisposed = true;

        Page.TitleChanged -= OnTitleChanged;
        Page.SizeChanged -= OnSizeChanged;
        Page.ResizableChanged -= OnResizableChanged;
        Page.DisplayModeChanged -= OnDisplayModeChanged;
        Page.HideStandartMenuChanged -= OnHideStandartMenuChanged;
        Page.MinimizeRequested -= OnMinimizeRequested;

        _isManualDragging = false;

        if (_sdlWindow != IntPtr.Zero && IsNativeHitTestActive)
        {
            SDL.SetWindowHitTest(_sdlWindow, null, IntPtr.Zero);
            IsNativeHitTestActive = false;
        }

        _skSurface?.Dispose();
        _skSurface = null;

        if (_sdlTexture != IntPtr.Zero)
        {
            SDL.DestroyTexture(_sdlTexture);
            _sdlTexture = IntPtr.Zero;
        }

        if (_sdlRenderer != IntPtr.Zero)
        {
            SDL.DestroyRenderer(_sdlRenderer);
            _sdlRenderer = IntPtr.Zero;
        }

        if (_sdlWindow != IntPtr.Zero)
        {
            SDL.DestroyWindow(_sdlWindow);
            _sdlWindow = IntPtr.Zero;
        }
    }
}
